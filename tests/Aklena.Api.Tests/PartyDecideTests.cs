using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Common;
using Aklena.Application.Taste.Dtos;
using Aklena.Infrastructure.Identity;
using Aklena.Domain.Taste;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PartyDecideTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    [Fact]
    public async Task Decide_NotHost_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (_, guestToken) = await JoinGuestAsync(factory, code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.Forbidden,
            (await user.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await ClientWithToken(factory, guestToken).PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        Assert.Equal("Open", (await GetPartyAsync(host, code)).Status);
    }

    [Fact]
    public async Task Decide_MissingDish_Returns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.BadRequest, (await host.PostAsJsonAsync(DecideUrl(code), new { })).StatusCode);
        Assert.Equal("Open", (await GetPartyAsync(host, code)).Status);
    }

    [Fact]
    public async Task Decide_DishNotInPartyCart_Returns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var inCart = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, inCart), null);
        var publishedButNotInCart = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId = publishedButNotInCart })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId = Guid.NewGuid() })).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.Equal("Open", party.Status);
        Assert.Null(party.DecidedDish);
    }

    [Fact]
    public async Task Decide_AnyDishNotOnlyTop()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (_, guestToken) = await JoinGuestAsync(factory, code);
        var dishA = await factory.AddDishAsync("طبق أ");
        var dishB = await factory.AddDishAsync("طبق ب");

        // A is added by three people, B by one: the host still picks B.
        await host.PutAsync(CartUrl(code, dishA), null);
        await user.PutAsync(CartUrl(code, dishA), null);
        await ClientWithToken(factory, guestToken).PutAsync(CartUrl(code, dishA), null);
        await host.PutAsync(CartUrl(code, dishB), null);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId = dishB })).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.NotNull(party.DecidedDish);
        Assert.Equal(dishB, party.DecidedDish.DishId);
    }

    [Fact]
    public async Task Decide_LogsEveryRegisteredParticipant()
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (idleId, idle) = await factory.CreateUserClientAsync();
        await JoinUserAsync(idle, code); // joins and adds nothing
        var (activeId, active) = await factory.CreateUserClientAsync();
        await JoinUserAsync(active, code);
        await JoinGuestAsync(factory, code);
        var dishId = await factory.AddDishAsync();
        var other = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        await active.PutAsync(CartUrl(code, other), null);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        var meals = await factory.QueryAsync(db => db.MealLogs
            .Where(m => m.DishId == dishId)
            .Select(m => new { m.UserId, m.Source, m.ClearedCart })
            .ToListAsync());
        Assert.Equal(3, meals.Count);
        var userIds = meals.Select(m => m.UserId).ToHashSet();
        Assert.Contains(hostId, userIds);
        Assert.Contains(idleId, userIds);
        Assert.Contains(activeId, userIds);
        Assert.All(meals, m =>
        {
            Assert.Equal(MealLogSource.Party, m.Source);
            Assert.Empty(m.ClearedCart);
        });
    }

    [Fact]
    public async Task Decide_GuestsGetNothing()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, guestToken) = await JoinGuestAsync(factory, code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        await ClientWithToken(factory, guestToken).PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        // Only the host is a registered participant here, so only one meal log.
        Assert.Equal(1, await factory.QueryAsync(db => db.MealLogs.CountAsync(m => m.DishId == dishId)));
    }

    [Fact]
    public async Task Decide_ShowsInHistoryAsParty()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync("طبق التاريخ");
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        var history = (await user.GetFromJsonAsync<PagedResult<MealLogDto>>("/api/meals"))!;
        var meal = Assert.Single(history.Items, m => m.DishId == dishId);
        Assert.Equal("Party", meal.Source);
        Assert.Equal("طبق التاريخ", meal.DishNameAr);
    }

    [Fact]
    public async Task Decide_PersonalCartsUntouched()
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var decided = await factory.AddDishAsync();
        var other = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, decided), null);
        await host.PutAsync($"/api/cart/{decided}", null); // host's personal cart
        await user.PutAsync($"/api/cart/{other}", null);     // joined user's personal cart

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId = decided })).StatusCode);

        var hostLines = await factory.QueryAsync(db => db.CartItems
            .Where(c => c.UserId == hostId)
            .Select(c => c.DishId)
            .ToListAsync());
        var userLines = await factory.QueryAsync(db => db.CartItems
            .Where(c => c.UserId == userId)
            .Select(c => c.DishId)
            .ToListAsync());
        Assert.Equal([decided], hostLines);
        Assert.Equal([other], userLines);
    }

    [Fact]
    public async Task Decide_ClosesParty()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var nameAr = "طبق القرار";
        var dishId = await factory.AddDishAsync(nameAr);
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.Equal("Decided", party.Status);
        Assert.NotNull(party.DecidedDish);
        Assert.Equal(dishId, party.DecidedDish.DishId);
        Assert.Equal(nameAr, party.DecidedDish.NameAr);
    }

    [Fact]
    public async Task Decide_PartyMeal_CannotBeUndone()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        await host.PostAsJsonAsync(DecideUrl(code), new { dishId });

        var mealId = await factory.QueryAsync(db => db.MealLogs
            .Where(m => m.UserId == userId && m.Source == MealLogSource.Party)
            .Select(m => m.Id)
            .SingleAsync());

        Assert.Equal(HttpStatusCode.BadRequest, (await user.PostAsync($"/api/meals/{mealId}/undo", null)).StatusCode);
        Assert.True(await factory.QueryAsync(db => db.MealLogs.AnyAsync(m => m.Id == mealId)));
    }

    [Fact]
    public async Task ClosedParty_Write_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync();
        var other = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict,
            (await host.PostAsJsonAsync(DecideUrl(code), new { dishId = other })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.PostAsync(EndUrl(code), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.PutAsync(CartUrl(code, other), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.DeleteAsync(CartUrl(code, dishId))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Late {Tag()}" }))
            .StatusCode);
    }

    [Fact]
    public async Task ClosedParty_MembersCanStillRead()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (_, guestToken) = await JoinGuestAsync(factory, code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        await host.PostAsJsonAsync(DecideUrl(code), new { dishId });

        Assert.Equal("Decided", (await GetPartyAsync(host, code)).Status);
        Assert.Equal("Decided", (await GetPartyAsync(user, code)).Status);
        Assert.Equal("Decided", (await GetPartyAsync(ClientWithToken(factory, guestToken), code)).Status);
    }

    [Fact]
    public async Task End_ByHost_ClosesWithoutMeal()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsync(EndUrl(code), null)).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.Equal("Ended", party.Status);
        Assert.Null(party.DecidedDish);
        Assert.Equal(0, await factory.QueryAsync(db => db.MealLogs.CountAsync(m => m.DishId == dishId)));
    }

    [Fact]
    public async Task End_NotHost_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (_, guestToken) = await JoinGuestAsync(factory, code);

        Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsync(EndUrl(code), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await ClientWithToken(factory, guestToken).PostAsync(EndUrl(code), null)).StatusCode);
        Assert.Equal("Open", (await GetPartyAsync(host, code)).Status);
    }

    [Fact]
    public async Task Party_InactiveThreeHours_Closes()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await api.AddDishAsync();

        clock.Advance(TimeSpan.FromHours(3));

        Assert.Equal("Ended", (await GetPartyAsync(host, code)).Status);
        Assert.Equal(HttpStatusCode.Conflict, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
    }

    [Fact]
    public async Task Party_ActivityKeepsItOpen()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var first = await api.AddDishAsync();
        var second = await api.AddDishAsync();

        clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, first), null)).StatusCode);

        clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal("Open", (await GetPartyAsync(host, code)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, second), null)).StatusCode);
    }

    [Fact]
    public async Task Party_ViewingIsNotActivity()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, host) = await api.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        clock.Advance(TimeSpan.FromHours(2));
        Assert.Equal("Open", (await GetPartyAsync(host, code)).Status);

        clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal("Ended", (await GetPartyAsync(host, code)).Status);
    }

    [Fact]
    public async Task Party_StartAfterInactive_CreatesNew()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, host) = await api.CreateUserClientAsync();
        var first = await StartPartyAsync(host);

        clock.Advance(TimeSpan.FromHours(3));

        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var second = (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
        Assert.NotEqual(first, second);
    }

    [Fact] // A dish rejected after the decision is hidden, like the cart lines next to it (D-95).
    public async Task Decide_DishRejectedAfterwards_IsHiddenFromTheDecidedParty()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync("طبق هيترفض");
        await host.PutAsync(CartUrl(code, dishId), null);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsJsonAsync(DecideUrl(code), new { dishId })).StatusCode);
        Assert.NotNull((await GetPartyAsync(host, code)).DecidedDish); // shows while published

        var admin = factory.CreateClientAs(Roles.Admin);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/admin/dishes/{dishId}/reject", null)).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.Equal("Decided", party.Status);
        Assert.Null(party.DecidedDish); // hidden once rejected
    }

    private static string DecideUrl(string code) => $"{PartiesUrl}/{code}/decide";

    private static string EndUrl(string code) => $"{PartiesUrl}/{code}/end";

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string CartUrl(string code, Guid dishId) => $"{PartiesUrl}/{code}/cart/{dishId}";

    private static string Tag() => Guid.NewGuid().ToString("N")[..6];

    private static async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    private static async Task<Guid> JoinUserAsync(HttpClient user, string code)
    {
        var response = await user.PostAsync(JoinUrl(code), null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JoinedParty>())!.ParticipantId;
    }

    private static async Task<(Guid ParticipantId, string GuestToken)> JoinGuestAsync(
        WebApplicationFactory<Program> api, string code)
    {
        var response = await api.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Guest {Tag()}" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = (await response.Content.ReadFromJsonAsync<JoinedParty>())!;
        return (joined.ParticipantId, joined.GuestToken!);
    }

    private static async Task<PartyView> GetPartyAsync(HttpClient client, string code)
    {
        var response = await client.GetAsync($"{PartiesUrl}/{code}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PartyView>())!;
    }

    private static HttpClient ClientWithToken(WebApplicationFactory<Program> api, string token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record StartedParty(string Code);

    private record JoinedParty(Guid ParticipantId, string? GuestToken, DateTime? GuestTokenExpiresAtUtc);

    private record PartyView(
        string Code,
        string Status,
        bool IsHost,
        Guid MyParticipantId,
        List<ParticipantView> Participants,
        List<CartLineView> Cart,
        DishView? DecidedDish);

    private record ParticipantView(Guid Id, string Name, bool IsGuest, bool IsHost);

    private record CartLineView(Guid DishId, string NameAr, string? ImageUrl, int Count, List<Guid> AddedBy, bool AddedByMe);

    private record DishView(Guid DishId, string NameAr, string? ImageUrl);
}
