using Aklena.Api.Auth;
using Aklena.Api.Limits;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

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
        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName.Trim()
        };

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

        var token = tokens.Create(user!.Id, await users.GetRolesAsync(user));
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

        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem();
    }
}
