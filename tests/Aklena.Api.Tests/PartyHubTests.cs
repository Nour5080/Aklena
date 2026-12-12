using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PartyHubTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";
    private const string UnknownCode = "ZZZZZZZZZZZZZZZZZZZZZZ";

    [Fact]
    public async Task Hub_Member_GetsPartyChangedOnAdd()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();

        await using var connection = Connect(BearerOf(host));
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

        await using var connection = Connect(BearerOf(host));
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

        await using var connection = Connect(BearerOf(host));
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

        await using var connection = Connect(guestToken);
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

        await using var connection = Connect(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsync(EndUrl(code), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_OtherPartyChange_NotReceived()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var codeA = await StartPartyAsync(hostA);

        await using var connection = Connect(BearerOf(hostA));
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

        await using var connection = Connect(guestTokenA);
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

        await using var connection = Connect(BearerOf(stranger));
        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", code));
        Assert.Contains("Join the party first", error.Message);
    }

    [Fact]
    public async Task Hub_UnknownCode_Fails()
    {
        var (_, user) = await factory.CreateUserClientAsync();

        await using var connection = Connect(BearerOf(user));
        await connection.StartAsync();
        var error = await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("Watch", UnknownCode));
        Assert.Contains("Party not found", error.Message);
    }

    [Fact]
    public async Task Hub_NoToken_Fails()
    {
        await using var connection = Connect(null);
        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    [Fact]
    public async Task Hub_GuestToken_Works()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guestToken = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();

        await using var connection = Connect(guestToken);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task Hub_TokenInQueryString_Works()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();

        await using var connection = Connect(BearerOf(host), tokenInQuery: true);
        var changed = ListenForChange(connection);
        await connection.StartAsync();
        await connection.InvokeAsync("Watch", code);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        await changed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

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

    private HubConnection Connect(string? token, bool tokenInQuery = false)
    {
        var url = new Uri(factory.Server.BaseAddress, "hubs/party" + (tokenInQuery && token is not null ? $"?access_token={Uri.EscapeDataString(token)}" : ""));
        return new HubConnectionBuilder()
            .WithUrl(url, options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling; // the test server has no real sockets
                if (token is not null && !tokenInQuery)
                    options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
    }

    private static TaskCompletionSource ListenForChange(HubConnection connection)
    {
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On("PartyChanged", () => { changed.TrySetResult(); });
        return changed;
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

    private record JoinedParty(Guid ParticipantId, string? GuestToken, DateTime? GuestTokenExpiresAtUtc);
}
