using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>
/// Two requests at the same instant: both read the party before either saves. The one that saves second must
/// get the same answer as if it had come later, never a 500.
/// </summary>
[Collection(ApiCollection.Name)]
public class PartyRaceTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    [Fact]
    public async Task Join_SameGuestNameAtOnce_SecondReturns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var body = new { guestName = "Mona" };
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ =>
            first = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), body));

        var second = await api.CreateClient().PostAsJsonAsync(JoinUrl(code), body);

        Assert.Equal(HttpStatusCode.OK, first!.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(2, await ParticipantCountAsync(code)); // the host and one Mona
    }

    [Fact]
    public async Task Join_SameUserAtOnce_BothGetTheSameParticipant()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ => first = await user.PostAsync(JoinUrl(code), null));

        var second = await SameCaller(api, user).PostAsync(JoinUrl(code), null);

        Assert.Equal(HttpStatusCode.OK, first!.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(await ParticipantIdAsync(first), await ParticipantIdAsync(second));
        Assert.Equal(2, await ParticipantCountAsync(code));
    }

    [Fact]
    public async Task Add_SameDishAtOnce_IsOneLine()
    {
        var (userId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ => first = await host.PutAsync(CartUrl(code, dishId), null));

        var second = await SameCaller(api, host).PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent, first!.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, await factory.QueryAsync(db => db.PartyCartItems.CountAsync(c => c.DishId == dishId)));
        Assert.Equal(1, await factory.QueryAsync(db => db.DishInterests
            .Where(i => i.UserId == userId && i.DishId == dishId).Select(i => i.Count).SingleAsync()));
    }

    [Fact]
    public async Task Remove_SameLineAtOnce_SecondReturns404()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ => first = await host.DeleteAsync(CartUrl(code, dishId)));

        var second = await SameCaller(api, host).DeleteAsync(CartUrl(code, dishId));

        Assert.Equal(HttpStatusCode.NoContent, first!.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string CartUrl(string code, Guid dishId) => $"{PartiesUrl}/{code}/cart/{dishId}";

    private static async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    /// <summary>A client of the racing API with the same token as <paramref name="client"/>.</summary>
    private static HttpClient SameCaller(WebApplicationFactory<Program> api, HttpClient client)
    {
        var same = api.CreateClient();
        same.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        return same;
    }

    private static async Task<Guid> ParticipantIdAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JoinedParty>())!.ParticipantId;

    private Task<int> ParticipantCountAsync(string code) => factory.QueryAsync(db => db.Parties
        .Where(p => p.Code == code).Select(p => p.Participants.Count).SingleAsync());

    private record StartedParty(string Code);

    private record JoinedParty(Guid ParticipantId);
}
