using Aklena.Api.Auth;
using Aklena.Api.Limits;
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
    AppDbContext db) : ControllerBase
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
        var user = await users.FindByEmailAsync(request.Email);
        var passwordOk = user is not null && await CheckPasswordAsync(user, request.Password, ct);

        // One answer for unknown email, wrong password, blocked address and locked account, so it gives no hints.
        if (!passwordOk)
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
        if (!await CheckPasswordAsync(user, request.CurrentPassword, ct))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The current password is wrong.");

        var changed = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword); // and the stamp
        if (changed.Succeeded)
            return await StartSessionAsync(user);

        if (changed.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
            return Problem(statusCode: StatusCodes.Status409Conflict, detail: "The account changed at the same time. Try again.");
        return Invalid(changed);
    }

    /// <summary>Cancels every token of the caller, this one too (D-75).</summary>
    [HttpPost("logout-everywhere")]
    [Authorize]
    public async Task<IActionResult> LogoutEverywhere(CancellationToken ct)
    {
        var userId = User.Id();
        var (security, concurrency) = (Guid.NewGuid().ToString(), Guid.NewGuid().ToString());

        // The second stamp makes a login that has read the account already fail to save the old one back.
        await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(set => set
            .SetProperty(u => u.SecurityStamp, security)
            .SetProperty(u => u.ConcurrencyStamp, concurrency), ct);
        return NoContent();
    }

    private async Task<LoginResponse> StartSessionAsync(AppUser user)
    {
        var token = tokens.Create(user, await users.GetRolesAsync(user));
        return new LoginResponse(token.Value, token.ExpiresAtUtc);
    }

    private async Task<bool> CheckPasswordAsync(AppUser user, string password, CancellationToken ct)
    {
        using var turn = await gate.EnterAsync(user.Id, ct);
        var address = ClientAddress.Of(HttpContext);
        if (!turn.IsAcquired || gate.IsBlocked(user.Id, address))
            return false;

        // Read again: the check before this one may have counted a wrong password or locked the account.
        await db.Entry(user).ReloadAsync(ct);
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.Succeeded)
            gate.Forget(user.Id, address);
        else
            gate.CountWrong(user.Id, address);
        return result.Succeeded;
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
