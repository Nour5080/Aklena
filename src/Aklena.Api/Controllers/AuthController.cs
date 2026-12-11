using Aklena.Api.Auth;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Aklena.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    JwtTokenService tokens,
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
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        var passwordOk = user is not null
            && (await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded;

        // One answer for unknown email, wrong password and locked account, so it gives no hints.
        if (!passwordOk)
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Wrong email or password.");

        var token = tokens.Create(user!.Id, await users.GetRolesAsync(user));
        return new LoginResponse(token.Value, token.ExpiresAtUtc);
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
