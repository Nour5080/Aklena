using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Api.Tests;

/// <summary>A user's token stops working before it expires when their stamp changes or they are gone (D-75).</summary>
[Collection(ApiCollection.Name)]
public class TokenCancelTests(ApiFactory factory)
{
    private const string Password = "a-good-password";
    private const string ForUsers = "/api/cart";
    private const string LogoutEverywhere = "/api/auth/logout-everywhere";

    [Fact]
    public async Task LogoutEverywhere_StopsEveryToken_UntilTheNextLogin()
    {
        var email = await RegisterAsync();
        var phone = await LoggedInAsync(email);
        var laptop = await LoggedInAsync(email);
        Assert.Equal(HttpStatusCode.OK, (await laptop.GetAsync(ForUsers)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await phone.PostAsync(LogoutEverywhere, null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await laptop.GetAsync(ForUsers)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await phone.GetAsync(ForUsers)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await LoggedInAsync(email)).GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task LogoutEverywhere_LeavesOtherUsersAlone()
    {
        var other = await LoggedInAsync(await RegisterAsync());
        var mine = await LoggedInAsync(await RegisterAsync());

        Assert.Equal(HttpStatusCode.NoContent, (await mine.PostAsync(LogoutEverywhere, null)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task LogoutEverywhere_Visitor_Returns401() => Assert.Equal(
        HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsync(LogoutEverywhere, null)).StatusCode);

    /// <summary>The login reads the account, then saves the wrong try: it must not save the old stamp back.</summary>
    [Fact]
    public async Task LogoutEverywhere_WhileAWrongPasswordIsCounted_StaysDone()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);
        using var api = factory.WithBeforeSave(async _ =>
            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync(LogoutEverywhere, null)).StatusCode));

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(api, email, "wrong-password")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task Token_OfADeletedAccount_IsRejected()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(ForUsers)).StatusCode);

        await factory.QueryAsync(db => db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task Token_WithoutAStamp_IsRejected()
    {
        var (userId, _) = await factory.CreateUserClientAsync();
        var jwt = factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var old = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor // as they were before D-75
        {
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            Subject = new ClaimsIdentity([new Claim("sub", userId.ToString()), new Claim(JwtOptions.RoleClaim, "User")]),
            Expires = DateTime.UtcNow.AddDays(1),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(jwt.KeyBytes), SecurityAlgorithms.HmacSha256)
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await ClientWith(old).GetAsync(ForUsers)).StatusCode);
    }

    /// <summary>Like an expired token: pages that need no login still open.</summary>
    [Fact]
    public async Task Token_Cancelled_OnAPublicPage_IsAVisitor()
    {
        var client = await LoggedInAsync(await RegisterAsync());
        await client.PostAsync(LogoutEverywhere, null);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/dishes")).StatusCode);
    }

    /// <summary>Otherwise anyone who knows an email could log its owner out.</summary>
    [Fact]
    public async Task Token_AfterAWrongPassword_StillWorks()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);

        await LoginAsync(factory, email, "wrong-password");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task Login_Admin_LastsTwoHours()
    {
        var response = await LoginAsync(factory, ApiFactory.AdminEmail, ApiFactory.AdminPassword);
        var login = (await response.Content.ReadFromJsonAsync<LoginResult>())!;

        Assert.InRange(login.ExpiresAtUtc, DateTime.UtcNow.AddHours(2).AddMinutes(-1), DateTime.UtcNow.AddHours(2));
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { email, password = Password, displayName = "Test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return email;
    }

    private static Task<HttpResponseMessage> LoginAsync(WebApplicationFactory<Program> api, string email, string password) =>
        api.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password });

    private async Task<HttpClient> LoggedInAsync(string email)
    {
        var response = await LoginAsync(factory, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return ClientWith((await response.Content.ReadFromJsonAsync<LoginResult>())!.AccessToken);
    }

    private HttpClient ClientWith(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record LoginResult(string AccessToken, DateTime ExpiresAtUtc);
}
