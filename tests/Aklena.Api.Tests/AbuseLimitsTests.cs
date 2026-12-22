using System.Data.Common;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static Aklena.Api.Tests.Infrastructure.TestAddress;

namespace Aklena.Api.Tests;

/// <summary>Limits against abuse (D-72). ApiFactory turns the limits off in practice; each test here sets a small one.</summary>
[Collection(ApiCollection.Name)]
public class AbuseLimitsTests(ApiFactory factory)
{
    private const string Password = "a-good-password";

    private record StartedParty(string Code);
    private record JoinedParty(string GuestToken);
    private record HubToken(string Token);

    [Fact]
    public async Task Auth_OverTheLimit_Returns429WithRetryAfter()
    {
        using var api = WithLimit("AuthPerMinute", 3);
        var client = From(api, "10.0.0.1");

        // Register and login share one count.
        Assert.Equal(HttpStatusCode.Created, (await RegisterAsync(client, NewEmail())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, NewEmail(), Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, NewEmail(), Password)).StatusCode);

        var blocked = await LoginAsync(client, NewEmail(), Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.InRange(blocked.Headers.RetryAfter!.Delta!.Value.TotalSeconds, 1, 60);
        Assert.Equal(429, (await blocked.Content.ReadFromJsonAsync<ProblemDetails>())!.Status);
    }

    [Fact]
    public async Task Auth_AnotherAddress_HasItsOwnCount()
    {
        using var api = WithLimit("AuthPerMinute", 1);
        var first = From(api, "10.0.0.1");
        await LoginAsync(first, NewEmail(), Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await LoginAsync(first, NewEmail(), Password)).StatusCode);

        var other = await LoginAsync(From(api, "10.0.0.2"), NewEmail(), Password);

        Assert.Equal(HttpStatusCode.Unauthorized, other.StatusCode);
    }

    [Fact] // One home or server gets a whole /64, so changing the last half must not give a new count.
    public async Task Auth_SameIpv6Network_SharesTheCount()
    {
        using var api = WithLimit("AuthPerMinute", 1);
        await LoginAsync(From(api, "2001:db8:1:1::1"), NewEmail(), Password);

        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await LoginAsync(From(api, "2001:db8:1:1::2"), NewEmail(), Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await LoginAsync(From(api, "2001:db8:1:2::1"), NewEmail(), Password)).StatusCode);
    }

    [Fact]
    public async Task Join_OverTheLimit_Returns429()
    {
        using var api = WithLimit("JoinPerMinute", 2);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var visitor = From(api, "10.0.0.1");
        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(visitor, code, "منى")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await JoinAsync(visitor, code, "علي")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await JoinAsync(visitor, code, "سارة")).StatusCode);
    }

    [Fact]
    public async Task Api_Visitor_OverTheLimit_Returns429_ThatTheWebClientCanRead()
    {
        using var api = WithLimit("PerMinute", 2);
        var visitor = From(api, "10.0.0.1");
        visitor.DefaultRequestHeaders.Add("Origin", "http://localhost:5173");
        await visitor.GetAsync("/api/cuisines");
        await visitor.GetAsync("/api/cuisines");

        var blocked = await visitor.GetAsync("/api/cuisines");

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.True(blocked.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact] // A family on one address: one person's clicks must not block the others.
    public async Task Api_PeopleOnOneAddress_AreCountedSeparately()
    {
        using var api = WithLimit("PerMinute", 3);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var joined = await (await JoinAsync(From(api, "10.0.0.9"), code, "منى")).Content.ReadFromJsonAsync<JoinedParty>();
        for (var i = 0; i < 3; i++)
            await host.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await host.GetAsync("/api/cart")).StatusCode);

        var (_, otherUser) = await api.CreateUserClientAsync();
        var guest = api.CreateClient();
        guest.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", joined!.GuestToken);

        Assert.Equal(HttpStatusCode.OK, (await otherUser.GetAsync("/api/cart")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync($"/api/parties/{code}")).StatusCode);
    }

    [Fact] // D-101: the limit protects the database too.
    public async Task Api_User_OverTheLimit_DoesNotReachTheDatabase()
    {
        var commands = new CommandCounter();
        using var limited = WithLimit("PerMinute", 2);
        using var api = limited.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(commands))));
        var (_, user) = await api.CreateUserClientAsync();
        await user.GetAsync("/api/cart");
        await user.GetAsync("/api/cart");
        var before = commands.Count;
        Assert.NotEqual(0, before);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await user.GetAsync("/api/cart")).StatusCode);

        Assert.Equal(before, commands.Count);
    }

    [Fact]
    public async Task Api_CancelledToken_IsLimited_WithoutUsingUpTheOwnersCount()
    {
        using var api = WithLimit("PerMinute", 2);
        var (userId, stolen) = await api.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await stolen.PostAsync("/api/auth/logout-everywhere", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await stolen.GetAsync("/api/cart")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await stolen.GetAsync("/api/cart")).StatusCode);

        var owner = await api.QueryAsync(db => db.Users.SingleAsync(u => u.Id == userId));
        var newLogin = WithToken(api, api.Services.GetRequiredService<JwtTokenService>().Create(owner, [Roles.User]).Value);
        Assert.Equal(HttpStatusCode.OK, (await newLogin.GetAsync("/api/cart")).StatusCode);
    }

    [Fact] // Anyone can write a token with any user in it, so it says nothing about who sent it.
    public async Task Api_ForgedTokens_AreCountedByAddress()
    {
        using var api = WithLimit("PerMinute", 2);
        var forger = new JwtTokenService(
            Options.Create(new JwtOptions { Key = "not-the-key-of-the-api-but-long-enough" }), TimeProvider.System);
        var answers = new List<HttpStatusCode>();

        for (var i = 0; i < 3; i++)
        {
            var client = WithToken(api, forger.Create(TestData.NewUser(), [Roles.User]).Value);
            client.DefaultRequestHeaders.Add(Header, "10.0.0.1");
            answers.Add((await client.GetAsync("/api/cart")).StatusCode);
        }

        Assert.Equal(
            [HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], answers);
    }

    [Theory] // The limiter reads the token before the login check does, so it must not break on one either.
    [InlineData("/api/cart", "Bearer")]
    [InlineData("/api/cart", "Bearer ")]
    [InlineData("/api/cart", "Bearer not-a-token")]
    [InlineData("/api/cart", "Bearer a.b.c")]
    [InlineData("/api/cart", "Basic YTpi")]
    [InlineData("/hubs/party?access_token=", null)]
    [InlineData("/hubs/party?access_token=a.b.c&access_token=d", null)]
    public async Task Api_BrokenToken_Returns401(string url, string? authorization)
    {
        var client = factory.CreateClient();
        if (authorization is not null)
            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", authorization);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Api_GuestsOnOneAddress_AreCountedSeparately()
    {
        using var api = WithLimit("PerMinute", 2);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var mona = await JoinGuestAsync(api, code, "10.0.0.1", "منى");
        var ali = await JoinGuestAsync(api, code, "10.0.0.2", "علي");
        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.OK, (await mona.GetAsync($"/api/parties/{code}")).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await mona.GetAsync($"/api/parties/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ali.GetAsync($"/api/parties/{code}")).StatusCode);
    }

    [Theory] // The hub's token comes in the header, or in the address of a WebSocket. It counts with the user's own.
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hub_PeopleOnOneAddress_AreCountedSeparately(bool inHeader)
    {
        using var api = WithLimit("PerMinute", 3);
        var (_, first) = await api.CreateUserClientAsync();
        var (_, second) = await api.CreateUserClientAsync();
        var (firstToken, secondToken) = (await HubTokenAsync(first), await HubTokenAsync(second));
        await first.GetAsync("/api/cart");
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(firstToken)).StatusCode);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await ConnectAsync(firstToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ConnectAsync(secondToken)).StatusCode);

        Task<HttpResponseMessage> ConnectAsync(string token) => inHeader
            ? WithToken(api, token).PostAsync("/hubs/party/negotiate?negotiateVersion=1", null)
            : api.CreateClient().PostAsync($"/hubs/party/negotiate?negotiateVersion=1&access_token={token}", null);
    }

    [Fact] // The host checks it all the time, always from the same address.
    public async Task Health_IsNotLimited()
    {
        using var api = WithLimit("PerMinute", 1);
        var client = From(api, "10.0.0.1");
        await client.GetAsync("/api/cuisines");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("/api/cuisines")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public async Task Login_FiveWrongPasswordsAtOnce_AreAllCounted()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(i => LoginAsync(client, email, $"wrong-password-{i}")));

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Password)).StatusCode);
    }

    [Fact] // D-73: otherwise anyone who knows an email could keep its owner out.
    public async Task Login_WrongPasswordsFromOneAddress_BlockThatAddressOnly()
    {
        using var api = WithLimit("AuthPerMinute", 1_000_000);
        var email = NewEmail();
        await RegisterAsync(From(api, "10.0.0.1"), email);
        var attacker = From(api, "10.0.0.66");
        await WrongPasswordsAsync(attacker, email, 5);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(attacker, email, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(From(api, "10.0.0.1"), email, Password)).StatusCode);
    }

    [Fact]
    public async Task Login_FiftyWrongPasswordsFromManyAddresses_LockTheAccount()
    {
        using var api = WithLimit("AuthPerMinute", 1_000_000);
        var email = NewEmail();
        await RegisterAsync(From(api, "10.0.0.1"), email);
        for (var i = 0; i < 9; i++)
            await WrongPasswordsAsync(From(api, $"10.0.1.{i}"), email, 5);
        await WrongPasswordsAsync(From(api, "10.0.2.1"), email, 4);
        Assert.False(await IsLockedAsync(email)); // 49

        await WrongPasswordsAsync(From(api, "10.0.2.1"), email, 1);

        Assert.True(await IsLockedAsync(email));
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(From(api, "10.0.0.1"), email, Password)).StatusCode);
    }

    [Fact]
    public async Task Login_BlockedAddress_CanTryAgainAfterFiveMinutes()
    {
        var clock = new TestClock();
        using var api = factory.WithClock(clock);
        var client = api.CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);
        await WrongPasswordsAsync(client, email, 5);

        clock.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Password)).StatusCode);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, Password)).StatusCode);
    }

    [Fact]
    public async Task Login_RightPassword_ForgetsTheWrongOnes()
    {
        var client = factory.CreateClient();
        var email = NewEmail();
        await RegisterAsync(client, email);
        await WrongPasswordsAsync(client, email, 4);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, Password)).StatusCode);
        await WrongPasswordsAsync(client, email, 4);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, Password)).StatusCode);
    }

    [Fact] // IIS does not read Kestrel's limit, and its own is about 30 MB.
    public void Body_LimitOnIis_IsTheSame()
    {
        var kestrel = factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;
        var iis = factory.Services.GetRequiredService<IOptions<IISServerOptions>>().Value;

        Assert.Equal(256 * 1024, iis.MaxRequestBodySize);
        Assert.Equal(kestrel.Limits.MaxRequestBodySize, iis.MaxRequestBodySize);
    }

    [Theory] // The in-memory test server has no body limit, so this one runs on the real server (Kestrel).
    [InlineData(200, HttpStatusCode.BadRequest)] // read, then refused by the validation
    [InlineData(300, HttpStatusCode.RequestEntityTooLarge)]
    public async Task Body_OverTheLimit_Returns413(int kilobytes, HttpStatusCode expected)
    {
        using var api = factory.WithWebHostBuilder(_ => { });
        api.UseKestrel(0);
        var json = $$"""{"email":"a@test.local","password":"{{Password}}","displayName":"{{new string('a', kilobytes * 1024)}}"}""";

        var response = await api.CreateClient().PostAsync(
            "/api/auth/register", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Equal(expected, response.StatusCode);
    }

    private WebApplicationFactory<Program> WithLimit(string name, int perMinute) => factory.WithWebHostBuilder(builder =>
    {
        builder.UseSetting($"RateLimits:{name}", perMinute.ToString());
        builder.ConfigureTestServices(services => services.AddSingleton<IStartupFilter, AddressFromHeader>());
    });

    private static HttpClient WithToken(WebApplicationFactory<Program> api, string token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HttpClient> JoinGuestAsync(
        WebApplicationFactory<Program> api, string code, string address, string name)
    {
        var joined = await (await JoinAsync(From(api, address), code, name)).Content.ReadFromJsonAsync<JoinedParty>();
        return WithToken(api, joined!.GuestToken);
    }

    private static async Task<string> HubTokenAsync(HttpClient client) =>
        (await (await client.PostAsync("/api/parties/hub-token", null)).Content.ReadFromJsonAsync<HubToken>())!.Token;

    private sealed class CommandCounter : DbCommandInterceptor
    {
        private int _count;
        public int Count => _count;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _count);
            return ValueTask.FromResult(result);
        }
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/register", new { email, password = Password, displayName = "Test" });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private static async Task WrongPasswordsAsync(HttpClient client, string email, int times)
    {
        for (var i = 0; i < times; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, "wrong-password")).StatusCode);
    }

    private Task<bool> IsLockedAsync(string email) =>
        factory.QueryAsync(db => db.Users.AnyAsync(u => u.Email == email && u.LockoutEnd > DateTimeOffset.UtcNow));

    private static Task<HttpResponseMessage> JoinAsync(HttpClient client, string code, string guestName) =>
        client.PostAsJsonAsync($"/api/parties/{code}/join", new { guestName });

    private static async Task<string> StartPartyAsync(HttpClient host) =>
        (await (await host.PostAsync("/api/parties", null)).Content.ReadFromJsonAsync<StartedParty>())!.Code;
}
