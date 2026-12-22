using Aklena.Api.Auth;
using Aklena.Api.Hubs;
using Aklena.Api.Limits;
using Aklena.Application.Parties;
using Aklena.Domain.Common;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitSetup.AuthPolicy)]
public class AuthController(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    JwtTokenService tokens,
    LoginGate gate,
    AppDbContext db,
    PartyConnections connections,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request)
    {
        var displayName = request.DisplayName.Trim();
        if (!PersonName.IsReadable(displayName))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: PersonName.NotReadable);

        var user = new AppUser { UserName = request.Email, Email = request.Email, DisplayName = displayName };

        // Two saves in one transaction: no user is left without a role if the second one fails.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return RegisterFailed(created);

        var inRole = await users.AddToRoleAsync(user, Roles.User);
        if (!inRole.Succeeded)
            throw new InvalidOperationException("The new user could not be added to the User role.");

        await transaction.CommitAsync();
        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(user.Id));
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var email = users.NormalizeEmail(request.Email.Trim());
        var user = await users.FindByEmailAsync(email);
        if (user?.NormalizedEmail != email)
            user = null; // SQL Server takes some other characters as equal, and the gate would count each spelling alone

        // One answer for unknown email, wrong password, blocked address and locked account, so it gives no hints.
        // It also takes about the same time with and without an account (D-79).
        if (!await CheckPasswordAsync(email, user, request.Password, ct))
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Wrong email or password.");

        return await StartSessionAsync(user!);
    }

    /// <summary>Also cancels every older token, so whoever knew the old password is out (D-78).</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<LoginResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        if (request.NewPassword == request.CurrentPassword)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The new password must be different.");

        var user = await users.FindByIdAsync(User.Id().ToString());
        if (user is null)
            return Unauthorized(); // deleted after the token was checked

        // Counted like a wrong login (D-73), or a stolen token could guess here. A 400, because the token is fine.
        if (!await CheckPasswordAsync(user.NormalizedEmail!, user, request.CurrentPassword, ct))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The current password is wrong.");

        var changed = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword); // and the stamp
        if (changed.Succeeded)
        {
            await connections.CloseAsync(PartyCaller.User(user.Id));
            return await StartSessionAsync(user);
        }

        if (changed.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            return Problem(statusCode: StatusCodes.Status409Conflict, detail: "The account changed at the same time. Try again.");
        return Invalid(changed);
    }

    /// <summary>
    /// A new token for one that still works, so people who use the app stay logged in (D-103). The old one is not
    /// cancelled: another request may be using it. Admins log in again after their 2 hours.
    /// </summary>
    [HttpPost("renew")]
    [Authorize]
    public async Task<ActionResult<LoginResponse>> Renew()
    {
        // The stamp again: "log out of all devices" may have come after the token was checked, and a token made
        // from the new stamp would survive it.
        var user = await users.FindByIdAsync(User.Id().ToString());
        if (user?.SecurityStamp is null ||
            JwtTokenService.HashOf(user.SecurityStamp) != User.FindFirst(JwtTokenService.StampClaim)?.Value)
            return Unauthorized();

        // From the account, not from the token: the role may have changed since.
        if (await users.IsInRoleAsync(user, Roles.Admin))
            return Forbid();

        return await StartSessionAsync(user);
    }

    /// <summary>Cancels every token of the caller, this one too (D-75).</summary>
    [HttpPost("logout-everywhere")]
    [Authorize]
    public async Task<IActionResult> LogoutEverywhere()
    {
        var userId = User.Id();
        var (security, concurrency) = (Guid.NewGuid().ToString(), Guid.NewGuid().ToString());

        // No CancellationToken: a browser that leaves halfway must not skip closing the connections (D-99).
        // The second stamp makes a login that has read the account already fail to save the old one back.
        await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(set => set
            .SetProperty(u => u.SecurityStamp, security)
            .SetProperty(u => u.ConcurrencyStamp, concurrency));
        await connections.CloseAsync(PartyCaller.User(userId));
        return NoContent();
    }

    private async Task<LoginResponse> StartSessionAsync(AppUser user)
    {
        var token = tokens.Create(user, await users.GetRolesAsync(user));
        return new LoginResponse(token.Value, token.ExpiresAtUtc);
    }

    /// <param name="user">Null when no account has exactly this email.</param>
    private async Task<bool> CheckPasswordAsync(string email, AppUser? user, string password, CancellationToken ct)
    {
        var address = ClientAddress.Of(HttpContext);
        var refusal = await WhyRefusedAsync(email, user, password, address, ct);
        if (refusal is null)
            return true;

        // Not the typed email: people sometimes type their password there.
        logger.LogWarning("Password refused: {Reason}. Address {Address}, account {UserId}.",
            refusal, address, user?.Id.ToString() ?? "none");
        return false;
    }

    /// <summary>Null when the password is right. The reason is for the log: the caller must not see it.</summary>
    private async Task<string?> WhyRefusedAsync(
        string email, AppUser? user, string password, string address, CancellationToken ct)
    {
        using var turn = await gate.EnterAsync(email, ct);
        if (!turn.IsAcquired)
            return "too many tries at once";
        if (gate.IsBlocked(email, address))
            return "the address is blocked";

        // Read again: the check before this one may have counted a wrong password or locked the account.
        if (user is not null)
            await db.Entry(user).ReloadAsync(ct);

        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Nothing to compare with, but hashing is what takes the time, so a fast answer would tell (D-79).
            users.PasswordHasher.HashPassword(user ?? new AppUser { DisplayName = "" }, password);
            gate.CountWrong(email, address);
            return user is null ? "no account has this email" : "the account is locked";
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            gate.Forget(email, address);
            return null;
        }

        gate.CountWrong(email, address);
        return result.IsLockedOut ? "wrong password, the account is locked now" : "wrong password";
    }

    private ActionResult RegisterFailed(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName)))
            return Problem(statusCode: StatusCodes.Status409Conflict, detail: "This email is already registered.");
        return Invalid(result);
    }

    private ActionResult Invalid(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem();
    }
}
