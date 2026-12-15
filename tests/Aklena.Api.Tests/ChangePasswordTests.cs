using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Aklena.Api.Tests;

/// <summary>The owner changes their password, and whoever knew the old one is out (D-78).</summary>
[Collection(ApiCollection.Name)]
public class ChangePasswordTests(ApiFactory factory)
{
    private const string Old = "the-old-password";
    private const string New = "the-new-password";
    private const string ForUsers = "/api/cart";
    private const string Url = "/api/auth/change-password";

    [Fact]
    public async Task Change_TheNewOneLogsIn_TheOldOneDoesNot()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);

        Assert.Equal(HttpStatusCode.OK, (await ChangeAsync(client, Old, New)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Old)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, New)).StatusCode);
    }

    [Fact]
    public async Task Change_LogsOutEveryDevice_AndGivesThisOneANewToken()
    {
        var email = await RegisterAsync();
        var mine = await LoggedInAsync(email);
        var stolen = await LoggedInAsync(email);

        var response = await ChangeAsync(mine, Old, New);

        Assert.Equal(HttpStatusCode.Unauthorized, (await stolen.GetAsync(ForUsers)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await mine.GetAsync(ForUsers)).StatusCode); // the old token
        Assert.Equal(HttpStatusCode.OK, (await ClientWith(await TokenAsync(response)).GetAsync(ForUsers)).StatusCode);
    }

    [Fact]
    public async Task Change_Admin_StaysAdminForTwoHours()
    {
        var email = await RegisterAsync();
        await factory.QueryAsync(async db =>
        {
            db.UserRoles.Add(new IdentityUserRole<Guid>
            {
                UserId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync(),
                RoleId = await db.Roles.Where(r => r.Name == Roles.Admin).Select(r => r.Id).SingleAsync()
            });
            return await db.SaveChangesAsync();
        });

        var response = await ChangeAsync(await LoggedInAsync(email), Old, New);
        await factory.QueryAsync(db => db.Users.Where(u => u.Email == email).ExecuteDeleteAsync()); // AuthTests counts the admins

        var jwt = new JsonWebToken(await TokenAsync(response));
        Assert.Contains(jwt.Claims, c => c.Type == JwtOptions.RoleClaim && c.Value == Roles.Admin);
        Assert.InRange(jwt.ValidTo, DateTime.UtcNow.AddHours(2).AddMinutes(-1), DateTime.UtcNow.AddHours(2));
    }

    /// <summary>Not a 401: the web client would take it for a dead token and log out.</summary>
    [Fact]
    public async Task Change_WrongCurrentPassword_Returns400_AndChangesNothing()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);

        var response = await ChangeAsync(client, "wrong-password", New);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("current password", await response.Content.ReadAsStringAsync()); // the settings page looks for this
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(ForUsers)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Old)).StatusCode);
    }

    /// <summary>Otherwise someone with a stolen token could try passwords here without a limit.</summary>
    [Fact]
    public async Task Change_WrongCurrentPasswords_CountAsWrongLogins()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await ChangeAsync(client, "wrong-password", New)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await ChangeAsync(client, Old, New)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Old)).StatusCode);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(129)]
    public async Task Change_NewPasswordOfAWrongLength_Returns400(int length)
    {
        var email = await RegisterAsync();

        var response = await ChangeAsync(await LoggedInAsync(email), Old, new string('a', length));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Old)).StatusCode);
    }

    [Fact]
    public async Task Change_ToTheSamePassword_Returns400()
    {
        var response = await ChangeAsync(await LoggedInAsync(await RegisterAsync()), Old, Old);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("different", await response.Content.ReadAsStringAsync()); // the settings page looks for this word
    }

    [Fact]
    public async Task Change_Visitor_Returns401() => Assert.Equal(
        HttpStatusCode.Unauthorized, (await ChangeAsync(factory.CreateClient(), Old, New)).StatusCode);

    /// <summary>Both write the account's stamp. The later save must not bring the old one back.</summary>
    [Fact]
    public async Task Change_WhileLoggingOutEverywhere_Returns409_AndCanBeRepeated()
    {
        var email = await RegisterAsync();
        var client = await LoggedInAsync(email);
        using var api = factory.WithBeforeSave(async _ => Assert.Equal(
            HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout-everywhere", null)).StatusCode));

        Assert.Equal(HttpStatusCode.Conflict, (await ChangeAsync(api.SameCaller(client), Old, New)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(ForUsers)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ChangeAsync(await LoggedInAsync(email), Old, New)).StatusCode);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { email, password = Old, displayName = "Test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return email;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password });

    private async Task<HttpClient> LoggedInAsync(string email) => ClientWith(await TokenAsync(await LoginAsync(email, Old)));

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient client, string currentPassword, string newPassword) =>
        client.PostAsJsonAsync(Url, new { currentPassword, newPassword });

    private static async Task<string> TokenAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResult>())!.AccessToken;
    }

    private HttpClient ClientWith(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record LoginResult(string AccessToken);
}
