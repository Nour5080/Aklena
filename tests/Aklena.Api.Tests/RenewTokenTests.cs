using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

/// <summary>The app swaps a user's token for a new one, so they stay logged in (D-103).</summary>
[Collection(ApiCollection.Name)]
public class RenewTokenTests(ApiFactory factory)
{
    private const string Password = "a-good-password";
    private const string ForUsers = "/api/cart";
    private const string RenewUrl = "/api/auth/renew";

    [Fact]
    public async Task Renew_User_ReturnsAWorkingTokenFor7Days()
    {
        var old = await LoginAsync(factory, await RegisterAsync());

        var response = await RenewAsync(factory, old);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renewed = (await response.Content.ReadFromJsonAsync<LoginResult>())!;
        Assert.InRange(renewed.ExpiresAtUtc, DateTime.UtcNow.AddDays(7).AddMinutes(-1), DateTime.UtcNow.AddDays(7));
        Assert.Equal(HttpStatusCode.OK, await StatusWithAsync(renewed.AccessToken));
    }

    /// <summary>Two renewals at once, or a request on its way, must not log anyone out.</summary>
    [Fact]
    public async Task Renew_OldTokenStillWorks()
    {
        var old = await LoginAsync(factory, await RegisterAsync());

        Assert.Equal(HttpStatusCode.OK, (await RenewAsync(factory, old)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await RenewAsync(factory, old)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, await StatusWithAsync(old));
    }

    [Fact]
    public async Task Renew_Visitor_Returns401() => Assert.Equal(
        HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsync(RenewUrl, null)).StatusCode);

    [Fact]
    public async Task Renew_ExpiredToken_Returns401()
    {
        var email = await RegisterAsync();
        var lastWeek = new TestClock();
        lastWeek.Advance(TimeSpan.FromDays(-8));
        using var api = factory.WithClock(lastWeek);
        var expired = await LoginAsync(api, email);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RenewAsync(factory, expired)).StatusCode);
    }

    [Fact]
    public async Task Renew_AfterLogoutEverywhere_Returns401()
    {
        var token = await LoginAsync(factory, await RegisterAsync());
        var logout = await ClientWith(factory, token).PostAsync("/api/auth/logout-everywhere", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RenewAsync(factory, token)).StatusCode);
    }

    /// <summary>An admin logs in every 2 hours on purpose (D-75).</summary>
    [Fact]
    public async Task Renew_Admin_Returns403()
    {
        var admin = await LoginAsync(factory, ApiFactory.AdminEmail, ApiFactory.AdminPassword);

        Assert.Equal(HttpStatusCode.Forbidden, (await RenewAsync(factory, admin)).StatusCode);
    }

    /// <summary>The token still says "User", but a new one would open the admin pages for 7 days.</summary>
    [Fact]
    public async Task Renew_AccountBecameAdmin_Returns403()
    {
        var email = await RegisterAsync();
        var token = await LoginAsync(factory, email);
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var added = await users.AddToRoleAsync((await users.FindByEmailAsync(email))!, Roles.Admin);
            Assert.True(added.Succeeded);
        }

        var renewed = await RenewAsync(factory, token);
        await factory.QueryAsync(db => db.Users.Where(u => u.Email == email).ExecuteDeleteAsync()); // tests share one admin

        Assert.Equal(HttpStatusCode.Forbidden, renewed.StatusCode);
    }

    /// <summary>"Log out of all devices" between the token check and the new token must win.</summary>
    [Fact]
    public async Task Renew_StampChangesAfterTheTokenCheck_Returns401()
    {
        var email = await RegisterAsync();
        var token = await LoginAsync(factory, email);
        using var api = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, bearer =>
            {
                var check = bearer.Events.OnTokenValidated;
                bearer.Events.OnTokenValidated = async context =>
                {
                    await check(context);
                    Assert.Null(context.Result); // the token was still fine here
                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                    await db.Users.Where(u => u.Email == email).ExecuteUpdateAsync(set => set
                        .SetProperty(u => u.SecurityStamp, Guid.NewGuid().ToString()));
                };
            })));

        Assert.Equal(HttpStatusCode.Unauthorized, (await RenewAsync(api, token)).StatusCode);
    }

    private async Task<string> RegisterAsync()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var response = await factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { email, password = Password, displayName = "Test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return email;
    }

    private static async Task<string> LoginAsync(
        WebApplicationFactory<Program> api, string email, string password = Password)
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<LoginResult>())!.AccessToken;
    }

    private static Task<HttpResponseMessage> RenewAsync(WebApplicationFactory<Program> api, string token) =>
        ClientWith(api, token).PostAsync(RenewUrl, null);

    private async Task<HttpStatusCode> StatusWithAsync(string token) =>
        (await ClientWith(factory, token).GetAsync(ForUsers)).StatusCode;

    private static HttpClient ClientWith(WebApplicationFactory<Program> api, string token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record LoginResult(string AccessToken, DateTime ExpiresAtUtc);
}
