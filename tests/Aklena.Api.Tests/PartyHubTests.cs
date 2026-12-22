using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Parties;
using Aklena.Domain.Parties;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PartyHubTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";
    private const string HubTokenUrl = $"{PartiesUrl}/hub-token";
    private const string UnknownCode = "ZZZZZZZZZZZZZZZZZZZZZZ";

    [Fact]
    public async Task Hub_Member_GetsPartyChangedOnAdd()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();

        await using var connection = ConnectAsMember(BearerOf(host));
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent,
            (await ClientWithToken(guestToken).PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_GetsPartyChangedOnJoin()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();

        await using var connection = ConnectAsMember(BearerOf(host));
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.OK, (await user.PostAsync(JoinUrl(code), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_GetsPartyChangedOnRemove()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var guest = ClientWithToken(guestToken);
        var dishId = await factory.AddDishAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await guest.PutAsync(CartUrl(code, dishId), null)).StatusCode);

        await using var connection = ConnectAsMember(BearerOf(host));
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await guest.DeleteAsync(CartUrl(code, dishId))).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_GetsPartyChangedOnDecide()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);

        await using var connection = ConnectAsMember(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_GetsPartyChangedOnEnd()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);

        await using var connection = ConnectAsMember(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsync(EndUrl(code), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>The message makes their page reload the party, and the 404 takes them back to the join page (D-77).</summary>
    [Fact]
    public async Task Hub_RemovedGuest_IsToldAndCannotWatchAgain()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var guestId = await factory.QueryAsync(db => db.Parties.Where(p => p.Code == code)
            .SelectMany(p => p.Participants).Where(p => p.GuestName != null).Select(p => p.Id).SingleAsync());

        await using var connection = ConnectAsMember(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.DeleteAsync($"{PartiesUrl}/{code}/participants/{guestId}")).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // A new connection: a second Watch on the old one is refused for everyone (D-94).
        await using var again = ConnectAsMember(guestToken);
        await again.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => again.InvokeAsync("Watch", code));
        Assert.Contains("Party not found", error.Message);
    }

    /// <summary>The rate limiter does not see messages on an open connection, so the hub itself says no (D-94).</summary>
    [Fact]
    public async Task Hub_SecondWatch_IsRefused_AndTheFirstStillWorks()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();

        await using var connection = ConnectAsMember(BearerOf(host));
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", code));
        Assert.Contains("only once", error.Message);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact] // Otherwise wrong codes would still be free to send.
    public async Task Hub_WatchAfterAFailedOne_IsRefused()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        await using var connection = ConnectAsMember(BearerOf(host));
        await connection.StartAsync();
        await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", UnknownCode));

        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", code));
        Assert.Contains("only once", error.Message);
    }

    [Fact] // D-99. Told first: without the message their page would not know.
    public async Task Hub_RemovedGuest_IsToldThenDisconnected()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        await using var guest = ConnectAsMember(guestToken);
        await using var hostPage = ConnectAsMember(BearerOf(host));
        var (told, closed) = (ListenForChange(guest), ListenForClose(guest));
        await WatchAsync(guest, code);
        await WatchAsync(hostPage, code);

        await RemoveAsync(host, code, p => p.GuestName != null);

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(told.Task.IsCompleted);
        Assert.Equal(HubConnectionState.Connected, hostPage.State);
    }

    [Fact]
    public async Task Hub_RemovedUser_KeepsTheirOtherParty()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var (_, hostB) = await factory.CreateUserClientAsync();
        var (userId, user) = await factory.CreateUserClientAsync();
        var (codeA, codeB) = (await StartPartyAsync(hostA), await StartPartyAsync(hostB));
        await using var pageA = ConnectAsMember(BearerOf(user));
        await using var pageB = ConnectAsMember(BearerOf(user));
        foreach (var (page, code) in new[] { (pageA, codeA), (pageB, codeB) })
        {
            Assert.Equal(HttpStatusCode.OK, (await user.PostAsync(JoinUrl(code), null)).StatusCode);
            await WatchAsync(page, code);
        }
        var closedA = ListenForClose(pageA);
        var changedB = ListenForChange(pageB);

        await RemoveAsync(hostA, codeA, p => p.UserId == userId);
        await closedA.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(changedB.Task.IsCompleted);
        Assert.Equal(HttpStatusCode.NoContent,
            (await hostB.PutAsync(CartUrl(codeB, await factory.AddDishAsync()), null)).StatusCode);
        await changedB.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Theory] // Both cancel every token of the account (D-75, D-78), so its connections go too.
    [InlineData("logout-everywhere")]
    [InlineData("change-password")]
    public async Task Hub_CancelledAccount_IsDisconnected_OthersAreNot(string action)
    {
        const string password = "a-good-password";
        var email = $"{Guid.NewGuid():N}@test.local";
        var user = factory.CreateClient();
        await user.PostAsJsonAsync("/api/auth/register", new { email, password, displayName = "Test" });
        var login = await user.PostAsJsonAsync("/api/auth/login", new { email, password });
        user.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<LoggedIn>())!.AccessToken);
        var code = await StartPartyAsync(user);
        await using var page = ConnectAsMember(BearerOf(user));
        await using var guest = ConnectAsMember(await JoinGuestAsync(code));
        var closed = ListenForClose(page);
        await WatchAsync(page, code);
        await WatchAsync(guest, code);

        var response = await user.PostAsJsonAsync(
            $"/api/auth/{action}", new { currentPassword = password, newPassword = "another-password" });

        Assert.True(response.IsSuccessStatusCode);
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HubConnectionState.Connected, guest.State);
    }

    [Fact] // It still has up to a minute to live, and a connection opened with it would stay.
    public async Task HubToken_FromBeforeLogoutEverywhere_CannotWatch()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        await using var connection = Connect(await HubTokenAsync(BearerOf(host)));

        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsync("/api/auth/logout-everywhere", null)).StatusCode);

        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", code));
        Assert.Contains("cancelled", error.Message);
    }

    [Fact]
    public async Task Hub_OtherPartyChange_NotReceived()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var codeA = await StartPartyAsync(hostA);

        await using var connection = ConnectAsMember(BearerOf(hostA));
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", codeA);

        var (_, hostB) = await factory.CreateUserClientAsync();
        var codeB = await StartPartyAsync(hostB);
        var (_, userB) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        Assert.Equal(HttpStatusCode.OK, (await userB.PostAsync(JoinUrl(codeB), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await hostB.PutAsync(CartUrl(codeB, dishId), null)).StatusCode);

        await Task.Delay(TimeSpan.FromMilliseconds(700));
        Assert.False(changed.Task.IsCompleted);
    }

    [Fact]
    public async Task Hub_WatchOtherParty_Fails()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var codeA = await StartPartyAsync(hostA);
        var guestTokenA = await JoinGuestAsync(codeA);

        var (_, hostB) = await factory.CreateUserClientAsync();
        var codeB = await StartPartyAsync(hostB);

        await using var connection = ConnectAsMember(guestTokenA);
        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", codeB));
        Assert.Contains("Party not found", error.Message); // our message, not a hidden server error
    }

    [Fact]
    public async Task Hub_NotMemberUser_Fails()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, stranger) = await factory.CreateUserClientAsync();

        await using var connection = ConnectAsMember(BearerOf(stranger));
        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", code));
        Assert.Contains("Join the party first", error.Message);
    }

    [Fact]
    public async Task Hub_UnknownCode_Fails()
    {
        var (_, user) = await factory.CreateUserClientAsync();

        await using var connection = ConnectAsMember(BearerOf(user));
        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", UnknownCode));
        Assert.Contains("Party not found", error.Message);
    }

    [Fact]
    public async Task Hub_NoToken_Fails()
    {
        await using var connection = Connect((string?)null);
        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    [Fact]
    public async Task Hub_GuestToken_Works()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();

        await using var connection = ConnectAsMember(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>What a browser does with a WebSocket.</summary>
    [Fact]
    public async Task Hub_HubTokenInQueryString_Works()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();

        await using var connection = Connect(await HubTokenAsync(BearerOf(host)), tokenInQuery: true);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>Those live for hours or days and open more than the hub, so they must never be in a URL (D-75).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Hub_UserOrGuestToken_IsRefused(bool tokenInQuery)
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        foreach (var token in new[] { BearerOf(host), await JoinGuestAsync(code) })
        {
            await using var connection = Connect(token, tokenInQuery);
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
            Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        }
    }

    [Fact]
    public async Task HubToken_OnApi_Returns401()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var client = ClientWithToken(await HubTokenAsync(BearerOf(host)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{PartiesUrl}/{code}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/cart")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(HubTokenUrl, null)).StatusCode); // no renewing itself
    }

    [Fact]
    public async Task HubToken_AfterAMinute_IsRefused()
    {
        var (userId, _) = await factory.CreateUserClientAsync();
        var past = new TestClock();
        past.Advance(TimeSpan.FromSeconds(-65));
        var old = new HubTokenService(factory.Services.GetRequiredService<IOptions<JwtOptions>>(), past)
            .Create(PartyCaller.User(userId)).Value;

        await using var connection = Connect(old);
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Fact]
    public async Task HubToken_Visitor_Returns401() => Assert.Equal(
        HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsync(HubTokenUrl, null)).StatusCode);

    [Fact]
    public async Task QueryStringToken_OnApi_Returns401()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);

        var response = await factory.CreateClient()
            .GetAsync($"{PartiesUrl}/{code}?access_token={Uri.EscapeDataString(guestToken)}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>Like the web client: a new hub token whenever the connection asks for one.</summary>
    private HubConnection ConnectAsMember(string token) => Connect(() => HubTokenAsync(token));

    private HubConnection Connect(string? token, bool tokenInQuery = false) =>
        tokenInQuery || token is null ? Connect(null, token) : Connect(() => Task.FromResult(token));

    private HubConnection Connect(Func<Task<string>>? getToken, string? queryToken = null)
    {
        var url = new Uri(factory.Server.BaseAddress, "hubs/party" + (queryToken is not null ? $"?access_token={Uri.EscapeDataString(queryToken)}" : ""));
        return new HubConnectionBuilder()
            .WithUrl(url, options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling; // the test server has no real sockets
                if (getToken is not null)
                    options.AccessTokenProvider = async () => await getToken();
            })
            .Build();
    }

    private async Task<string> HubTokenAsync(string token)
    {
        var response = await ClientWithToken(token).PostAsync(HubTokenUrl, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<HubToken>())!.Token;
    }

    private static TaskCompletionSource ListenForChange(HubConnection connection)
    {
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On("PartyChanged", () => { changed.TrySetResult(); });
        return changed;
    }

    private static TaskCompletionSource ListenForClose(HubConnection connection)
    {
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        return closed;
    }

    private static async Task WatchAsync(HubConnection connection, string code)
    {
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);
    }

    private async Task RemoveAsync(HttpClient host, string code, Expression<Func<PartyParticipant, bool>> who)
    {
        var id = await factory.QueryAsync(db => db.Parties.Where(p => p.Code == code)
            .SelectMany(p => p.Participants).Where(who).Select(p => p.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await host.DeleteAsync($"{PartiesUrl}/{code}/participants/{id}")).StatusCode);
    }

    private static string BearerOf(HttpClient client) => client.DefaultRequestHeaders.Authorization!.Parameter!;

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string CartUrl(string code, Guid dishId) => $"{PartiesUrl}/{code}/cart/{dishId}";

    private static string DecideUrl(string code) => $"{PartiesUrl}/{code}/decide";

    private static string EndUrl(string code) => $"{PartiesUrl}/{code}/end";

    private static string Tag() => Guid.NewGuid().ToString("N")[..6];

    private async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    private async Task<string> JoinGuestAsync(string code)
    {
        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Guest {Tag()}" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = (await response.Content.ReadFromJsonAsync<JoinedParty>())!;
        return joined.GuestToken!;
    }

    private HttpClient ClientWithToken(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record StartedParty(string Code);

    private record HubToken(string Token);

    private record LoggedIn(string AccessToken);

    private record JoinedParty(Guid ParticipantId, string? GuestToken, DateTime? GuestTokenExpiresAtUtc);
}
