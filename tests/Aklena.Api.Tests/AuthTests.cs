using System.Net;
using System.Net.Http.Json;
using System.Text;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory factory)
{
    private const string Password = "a-good-password";

    private readonly HttpClient _client = factory.CreateClient();

    private record RegisterResult(Guid UserId);
    private record LoginResult(string AccessToken, DateTime ExpiresAtUtc);

    [Fact]
    public async Task Register_Returns201()
    {
        var response = await RegisterAsync(NewEmail());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotEqual(Guid.Empty, (await response.Content.ReadFromJsonAsync<RegisterResult>())!.UserId);
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_WhenRoleCannotBeAdded_SavesNoUser()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var role = await db.Roles.AsNoTracking().SingleAsync(r => r.Name == "User");
        var email = NewEmail();

        await db.Roles.Where(r => r.Id == role.Id).ExecuteDeleteAsync();
        try
        {
            var response = await RegisterAsync(email);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.False(await db.Users.AnyAsync(u => u.Email == email));
        }
        finally
        {
            db.Roles.Add(role);
            await db.SaveChangesAsync();
        }
    }

    [Theory]
    [InlineData("not-an-email", Password, "Nour")]
    [InlineData("", Password, "Nour")]
    [InlineData("short@test.local", "1234567", "Nour")]
    [InlineData("noname@test.local", Password, "   ")]
    public async Task Register_InvalidInput_Returns400(string email, string password, string displayName)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new { email, password, displayName });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await LoginAsync(email, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnknownEmail_LooksLikeWrongPassword()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var wrongPassword = await ProblemAsync(await LoginAsync(email, "wrong-password"));
        var unknownEmail = await ProblemAsync(await LoginAsync(NewEmail(), Password));

        Assert.Equal(401, unknownEmail.Status);
        Assert.Equal(wrongPassword, unknownEmail);
    }

    [Fact]
    public async Task Login_ReturnsTokenWithRole()
    {
        var email = NewEmail();
        var registered = await (await RegisterAsync(email)).Content.ReadFromJsonAsync<RegisterResult>();

        var login = await LoginOkAsync(email, Password);

        var token = new JsonWebTokenHandler().ReadJsonWebToken(login.AccessToken);
        Assert.Equal(registered!.UserId.ToString(), token.GetClaim("sub").Value);
        Assert.Equal("User", token.GetClaim("role").Value);
        Assert.Equal(token.ValidTo, login.ExpiresAtUtc);
        Assert.InRange(login.ExpiresAtUtc, DateTime.UtcNow.AddDays(7).AddMinutes(-1), DateTime.UtcNow.AddDays(7));
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_RefusesTheRightOne()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        for (var i = 0; i < 5; i++)
            await LoginAsync(email, "wrong-password");

        var response = await LoginAsync(email, Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_IsAcceptedByApi_WithRole()
    {
        var login = await LoginOkAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        var result = await AuthenticateAsync(login.AccessToken);

        Assert.True(result.Succeeded);
        Assert.True(result.Principal.IsInRole("Admin"));
        Assert.False(result.Principal.IsInRole("User"));
    }

    [Fact]
    public async Task Token_SignedWithOtherKey_IsRejected()
    {
        var login = await LoginOkAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var real = new JsonWebTokenHandler().ReadJsonWebToken(login.AccessToken);
        var forged = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = real.Issuer,
            Audience = real.Audiences.Single(),
            Expires = real.ValidTo,
            Claims = new Dictionary<string, object> { ["sub"] = real.Subject, ["role"] = "Admin" },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes("an-attacker-key-that-is-long-enough-to-sign")),
                SecurityAlgorithms.HmacSha256)
        });

        var result = await AuthenticateAsync(forged);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AdminSeeder_RunAgain_KeepsOneAdmin()
    {
        await SeedAdminAsync(ApiFactory.AdminEmail, "another-password");

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.Single(await users.GetUsersInRoleAsync("Admin"));
        await LoginOkAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);
    }

    [Fact]
    public async Task AdminSeeder_ExistingNormalUser_IsNotPromoted()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        await SeedAdminAsync(email, "admin-password");

        var login = await LoginOkAsync(email, Password);
        Assert.Equal("User", new JsonWebTokenHandler().ReadJsonWebToken(login.AccessToken).GetClaim("role").Value);
    }

    [Fact]
    public async Task AdminSeeder_WithoutRolesInDatabase_CreatesNothing()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var email = NewEmail();

        // Same state as a database without the SeedRoles migration; rolled back when the test ends.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Roles.ExecuteDeleteAsync();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Seeder(scope, email, "admin-password").SeedAsync());

        Assert.Contains("dotnet ef database update", error.Message);
        Assert.False(await db.Users.AnyAsync(u => u.Email == email));
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void Startup_WithWeakJwtKey_Fails(string key)
    {
        using var broken = factory.WithWebHostBuilder(builder => builder.UseSetting("Jwt:Key", key));

        var error = Assert.Throws<OptionsValidationException>(() => broken.CreateClient());

        Assert.Contains("Jwt:Key", error.Message);
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    private Task<HttpResponseMessage> RegisterAsync(string email) =>
        _client.PostAsJsonAsync("/api/auth/register", new { email, password = Password, displayName = "Nour" });

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private async Task<LoginResult> LoginOkAsync(string email, string password)
    {
        var response = await LoginAsync(email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResult>())!;
    }

    private record Problem(int Status, string Title, string? Detail);

    private static async Task<Problem> ProblemAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>())!;

    /// <summary>Runs the API's own token check, without needing a protected endpoint.</summary>
    private async Task<AuthenticateResult> AuthenticateAsync(string token)
    {
        using var scope = factory.Services.CreateScope();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        context.Request.Headers.Authorization = $"Bearer {token}";
        return await context.AuthenticateAsync();
    }

    private async Task SeedAdminAsync(string email, string password)
    {
        using var scope = factory.Services.CreateScope();
        await Seeder(scope, email, password).SeedAsync();
    }

    private static AdminSeeder Seeder(IServiceScope scope, string email, string password) =>
        ActivatorUtilities.CreateInstance<AdminSeeder>(
            scope.ServiceProvider,
            Options.Create(new AdminOptions { Email = email, Password = password }));
}
