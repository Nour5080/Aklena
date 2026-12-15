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

    // ---- rules no unique index can keep (D-65) ----

    [Fact]
    public async Task Join_LastPlaceAtOnce_SecondReturns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        for (var i = 1; i <= 18; i++) // with the host: 19 of 20
            await JoinGuestAsync(code, $"Guest {i}");
        using var api = factory.WithBeforeSave(_ => JoinGuestAsync(code, "Twentieth"));

        var second = await api.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = "Twenty-first" });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(20, await ParticipantCountAsync(code));
    }

    [Fact]
    public async Task Add_LastDishAtOnce_SecondReturns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        for (var i = 1; i <= 29; i++)
            await AddAsync(host, code, await factory.AddDishAsync());
        var (thirtieth, thirtyFirst) = (await factory.AddDishAsync(), await factory.AddDishAsync());
        using var api = factory.WithBeforeSave(_ => AddAsync(host, code, thirtieth));

        var second = await SameCaller(api, user).PutAsync(CartUrl(code, thirtyFirst), null);

        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Decide_TwiceAtOnce_LogsTheFirstOnly()
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (dishA, dishB) = (await factory.AddDishAsync(), await factory.AddDishAsync());
        await AddAsync(host, code, dishA);
        await AddAsync(host, code, dishB);
        using var api = factory.WithBeforeSave(_ => DecideAsync(host, code, dishA));

        var second = await SameCaller(api, host).PostAsJsonAsync(DecideUrl(code), new { dishId = dishB });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal([dishA], await MealsAsync(hostId));
        Assert.Equal(dishA, await factory.QueryAsync(db =>
            db.Parties.Where(p => p.Code == code).Select(p => p.DecidedDishId).SingleAsync()));
    }

    [Fact]
    public async Task Join_WhileTheHostDecides_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        await AddAsync(host, code, dishId);
        var (_, user) = await factory.CreateUserClientAsync();
        using var api = factory.WithBeforeSave(_ => DecideAsync(host, code, dishId));

        var join = await SameCaller(api, user).PostAsync(JoinUrl(code), null);

        Assert.Equal(HttpStatusCode.Conflict, join.StatusCode);
        Assert.Equal(1, await ParticipantCountAsync(code));
    }

    [Fact]
    public async Task Decide_WhileSomeoneJoins_LogsTheirMealToo()
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        await AddAsync(host, code, dishId);
        var (userId, user) = await factory.CreateUserClientAsync();
        using var api = factory.WithBeforeSave(_ => JoinUserAsync(user, code));

        await DecideAsync(SameCaller(api, host), code, dishId);

        Assert.Equal([dishId], await MealsAsync(hostId));
        Assert.Equal([dishId], await MealsAsync(userId));
    }

    [Fact]
    public async Task Add_WhileTheHostDecides_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (decided, late) = (await factory.AddDishAsync(), await factory.AddDishAsync());
        await AddAsync(host, code, decided);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        using var api = factory.WithBeforeSave(_ => DecideAsync(host, code, decided));

        var add = await SameCaller(api, user).PutAsync(CartUrl(code, late), null);

        Assert.Equal(HttpStatusCode.Conflict, add.StatusCode);
        Assert.Equal(0, await factory.QueryAsync(db => db.PartyCartItems.CountAsync(c => c.DishId == late)));
    }

    // ---- and the normal case stays normal: changes that do not clash are all saved ----

    [Fact]
    public async Task Add_DifferentDishesAtOnce_SavesBoth()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (dishA, dishB) = (await factory.AddDishAsync(), await factory.AddDishAsync());
        using var api = factory.WithBeforeSave(_ => AddAsync(host, code, dishA));

        await AddAsync(SameCaller(api, user), code, dishB);

        Assert.Equal(2, await factory.QueryAsync(db =>
            db.PartyCartItems.CountAsync(c => c.DishId == dishA || c.DishId == dishB)));
    }

    /// <summary>Really in parallel, unlike the other tests: the worst case, a whole party joining at once.</summary>
    [Fact]
    public async Task Join_NineteenGuestsAtOnce_AllGetIn()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        await Task.WhenAll(Enumerable.Range(1, 19).Select(i => Task.Run(() => JoinGuestAsync(code, $"Guest {i}"))));

        Assert.Equal(20, await ParticipantCountAsync(code));
    }

    [Fact]
    public async Task View_InactivePartyAtOnce_BothSeeItEnded()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        await LeaveForThreeHoursAsync(code);
        using var api = factory.WithBeforeSave(async _ => Assert.Equal("Ended", await StatusAsync(host, code)));

        Assert.Equal("Ended", await StatusAsync(SameCaller(api, host), code));
    }

    [Fact]
    public async Task Start_WhileTheInactivePartyIsClosed_CreatesANewOne()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        await LeaveForThreeHoursAsync(code);
        using var api = factory.WithBeforeSave(async _ => Assert.Equal("Ended", await StatusAsync(host, code)));

        Assert.NotEqual(code, await StartPartyAsync(SameCaller(api, host)));
    }

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string CartUrl(string code, Guid dishId) => $"{PartiesUrl}/{code}/cart/{dishId}";

    private static string DecideUrl(string code) => $"{PartiesUrl}/{code}/decide";

    private static async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    private async Task JoinGuestAsync(string code, string guestName) => Assert.Equal(HttpStatusCode.OK,
        (await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName })).StatusCode);

    private static async Task JoinUserAsync(HttpClient user, string code) =>
        Assert.Equal(HttpStatusCode.OK, (await user.PostAsync(JoinUrl(code), null)).StatusCode);

    private static async Task AddAsync(HttpClient client, string code, Guid dishId) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(CartUrl(code, dishId), null)).StatusCode);

    private static async Task DecideAsync(HttpClient host, string code, Guid dishId) => Assert.Equal(
        HttpStatusCode.NoContent, (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

    private static async Task<string> StatusAsync(HttpClient client, string code)
    {
        var response = await client.GetAsync($"{PartiesUrl}/{code}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PartyView>())!.Status;
    }

    private Task<int> LeaveForThreeHoursAsync(string code) => factory.QueryAsync(db => db.Parties
        .Where(p => p.Code == code)
        .ExecuteUpdateAsync(set => set.SetProperty(p => p.LastActivityUtc, DateTime.UtcNow.AddHours(-4))));

    private Task<List<Guid>> MealsAsync(Guid userId) => factory.QueryAsync(db => db.MealLogs
        .Where(m => m.UserId == userId).Select(m => m.DishId).ToListAsync());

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

    private record PartyView(string Status);
}
