using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PartyCartTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    [Fact]
    public async Task PartyCart_Add_CountsPeople()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        var userParticipantId = await JoinUserAsync(user, code);
        var (guestParticipantId, guestToken) = await JoinGuestAsync(code);
        var hostParticipantId = (await GetPartyAsync(host, code)).MyParticipantId;

        var dishA = await factory.AddDishAsync("طبق أ");
        var dishB = await factory.AddDishAsync("طبق ب");

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishA), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.PutAsync(CartUrl(code, dishA), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await ClientWithToken(guestToken).PutAsync(CartUrl(code, dishA), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishB), null)).StatusCode);

        var party = await GetPartyAsync(host, code);
        Assert.Equal(2, party.Cart.Count);

        var first = party.Cart[0];
        Assert.Equal(dishA, first.DishId);
        Assert.Equal(3, first.Count);
        Assert.Equal(3, first.AddedBy.Distinct().Count());
        Assert.Contains(hostParticipantId, first.AddedBy);
        Assert.Contains(userParticipantId, first.AddedBy);
        Assert.Contains(guestParticipantId, first.AddedBy);
        Assert.True(first.AddedByMe);

        var second = party.Cart[1];
        Assert.Equal(dishB, second.DishId);
        Assert.Equal(1, second.Count);
    }

    [Fact]
    public async Task PartyCart_AddTwice_IsOne()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var hostParticipantId = (await GetPartyAsync(host, code)).MyParticipantId;
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);

        var line = Assert.Single((await GetPartyAsync(host, code)).Cart);
        Assert.Equal(dishId, line.DishId);
        Assert.Equal(1, line.Count);
        Assert.Equal([hostParticipantId], line.AddedBy);
    }

    [Fact]
    public async Task PartyCart_UnpublishedDish_Returns404()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var pendingDish = await factory.AddDishAsync(status: DishStatus.PendingReview);
        var unknownDish = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await host.PutAsync(CartUrl(code, pendingDish), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await host.PutAsync(CartUrl(code, unknownDish), null)).StatusCode);
        Assert.Empty((await GetPartyAsync(host, code)).Cart);
    }

    [Fact]
    public async Task PartyCart_ThirtyFirstDish_Returns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);

        var dishes = new List<Guid>();
        for (var i = 0; i < 31; i++)
            dishes.Add(await factory.AddDishAsync());

        foreach (var dishId in dishes.Take(30))
            Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await host.PutAsync(CartUrl(code, dishes[30]), null)).StatusCode);

        // A dish already in a full cart is not an error, even when another person added it.
        Assert.Equal(HttpStatusCode.NoContent, (await user.PutAsync(CartUrl(code, dishes[0]), null)).StatusCode);
        Assert.Equal(30, (await GetPartyAsync(host, code)).Cart.Count);
    }

    [Fact]
    public async Task PartyCart_RemoveOwn()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NoContent, (await host.DeleteAsync(CartUrl(code, dishId))).StatusCode);
        Assert.Empty((await GetPartyAsync(host, code)).Cart);
    }

    [Fact]
    public async Task PartyCart_RemoveOthersLine_Returns404()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var hostParticipantId = (await GetPartyAsync(host, code)).MyParticipantId;
        var (guestParticipantId, guestToken) = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ClientWithToken(guestToken).DeleteAsync(CartUrl(code, dishId))).StatusCode);

        var line = Assert.Single((await GetPartyAsync(host, code)).Cart);
        Assert.Equal(1, line.Count);
        Assert.Equal([hostParticipantId], line.AddedBy);
        Assert.DoesNotContain(guestParticipantId, line.AddedBy);
    }

    [Fact]
    public async Task PartyCart_UserAdd_CountsInterestOncePerDay()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, user) = await factory.CreateUserClientAsync();
        var participantId = await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync();

        // Add, remove and add again on the same day: counted once.
        await user.PutAsync(CartUrl(code, dishId), null);
        await user.DeleteAsync(CartUrl(code, dishId));
        await user.PutAsync(CartUrl(code, dishId), null);
        Assert.Equal(1, await InterestAsync(userId, dishId));

        // Last counted yesterday, and the party line removed: the next add counts again.
        await factory.QueryAsync(async db =>
        {
            var interest = await db.DishInterests.SingleAsync(i => i.UserId == userId && i.DishId == dishId);
            interest.LastCountedAtUtc = DateTime.UtcNow.AddDays(-1);
            db.PartyCartItems.Remove(await db.PartyCartItems
                .SingleAsync(c => c.DishId == dishId && c.ParticipantId == participantId));
            return await db.SaveChangesAsync();
        });
        await user.PutAsync(CartUrl(code, dishId), null);
        Assert.Equal(2, await InterestAsync(userId, dishId));
    }

    [Fact]
    public async Task PartyCart_GuestAdd_NoSignal()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, guestToken) = await JoinGuestAsync(code);
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.NoContent,
            (await ClientWithToken(guestToken).PutAsync(CartUrl(code, dishId), null)).StatusCode);

        Assert.Single((await GetPartyAsync(host, code)).Cart);
        Assert.Equal(0, await factory.QueryAsync(db => db.DishInterests.CountAsync(i => i.DishId == dishId)));
    }

    [Fact]
    public async Task PartyCart_ClosedParty_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();
        await host.PutAsync(CartUrl(code, dishId), null);
        await ClosePartyAsync(code);

        Assert.Equal(HttpStatusCode.Conflict, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.DeleteAsync(CartUrl(code, dishId))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await host.GetAsync($"{PartiesUrl}/{code}")).StatusCode);
    }

    [Fact]
    public async Task PartyCart_Add_IsActivity()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(CartUrl(code, dishId), null)).StatusCode);

        var times = await factory.QueryAsync(db => db.Parties
            .Where(p => p.Code == code)
            .Select(p => new { p.CreatedAtUtc, p.LastActivityUtc })
            .SingleAsync());
        Assert.True(times.LastActivityUtc > times.CreatedAtUtc);
    }

    [Fact]
    public async Task PartyCart_NotMember_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, stranger) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PutAsync(CartUrl(code, dishId), null)).StatusCode);
    }

    [Fact]
    public async Task PartyCart_NoToken_Returns401()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().PutAsync(CartUrl(code, dishId), null)).StatusCode);
    }

    [Fact]
    public async Task PartyCart_OtherPartyGuest_Returns404()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var codeA = await StartPartyAsync(hostA);
        var (_, guestTokenA) = await JoinGuestAsync(codeA);

        var (_, hostB) = await factory.CreateUserClientAsync();
        var codeB = await StartPartyAsync(hostB);
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.NotFound,
            (await ClientWithToken(guestTokenA).PutAsync(CartUrl(codeB, dishId), null)).StatusCode);
    }

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string CartUrl(string code, Guid dishId) => $"{PartiesUrl}/{code}/cart/{dishId}";

    private static string Tag() => Guid.NewGuid().ToString("N")[..6];

    private async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    private async Task<Guid> JoinUserAsync(HttpClient user, string code)
    {
        var response = await user.PostAsync(JoinUrl(code), null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JoinedParty>())!.ParticipantId;
    }

    private async Task<(Guid ParticipantId, string GuestToken)> JoinGuestAsync(string code)
    {
        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Guest {Tag()}" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = (await response.Content.ReadFromJsonAsync<JoinedParty>())!;
        return (joined.ParticipantId, joined.GuestToken!);
    }

    private async Task<PartyView> GetPartyAsync(HttpClient client, string code)
    {
        var response = await client.GetAsync($"{PartiesUrl}/{code}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<PartyView>())!;
    }

    private async Task ClosePartyAsync(string code) =>
        await factory.QueryAsync(async db =>
        {
            var party = await db.Parties.SingleAsync(x => x.Code == code);
            party.End(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });

    private Task<int?> InterestAsync(Guid userId, Guid dishId) => factory.QueryAsync(db => db.DishInterests
        .Where(i => i.UserId == userId && i.DishId == dishId)
        .Select(i => (int?)i.Count)
        .SingleOrDefaultAsync());

    private HttpClient ClientWithToken(string token)
    {
        var client = factory.CreateClient();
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
