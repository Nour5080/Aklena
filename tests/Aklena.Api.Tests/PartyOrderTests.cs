using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>The host removes people and locks joining; nobody takes someone else's name (D-77).</summary>
[Collection(ApiCollection.Name)]
public class PartyOrderTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    // ---- remove ----

    [Fact]
    public async Task Remove_Guest_IsOutWithTheirPicks()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guest = await JoinGuestAsync(code, "Mona");
        var (shared, onlyTheirs) = (await factory.AddDishAsync(), await factory.AddDishAsync());
        await AddAsync(host, code, shared);
        await AddAsync(guest.Client, code, shared);
        await AddAsync(guest.Client, code, onlyTheirs);

        var response = await host.DeleteAsync(PersonUrl(code, guest.Id));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var party = await GetPartyAsync(host, code);
        Assert.DoesNotContain(party.Participants, p => p.Id == guest.Id);
        var line = Assert.Single(party.Cart);
        Assert.Equal((shared, 1), (line.DishId, line.Count));
        Assert.Equal(HttpStatusCode.NotFound, (await guest.Client.GetAsync(PartyUrl(code))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await guest.Client.PutAsync(CartUrl(code, shared), null)).StatusCode);
    }

    [Fact]
    public async Task Remove_User_IsOutAndGetsNoMeal()
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, user) = await factory.CreateUserClientAsync();
        var participantId = await JoinUserAsync(user, code);
        var dishId = await factory.AddDishAsync();
        await AddAsync(host, code, dishId);

        Assert.Equal(HttpStatusCode.NoContent, (await host.DeleteAsync(PersonUrl(code, participantId))).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync(PartyUrl(code))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await host.PostAsJsonAsync($"{PartyUrl(code)}/decide", new { dishId })).StatusCode);
        Assert.Equal([hostId], await factory.QueryAsync(db => db.MealLogs
            .Where(m => m.DishId == dishId && m.Source == MealLogSource.Party).Select(m => m.UserId).ToListAsync()));
        Assert.NotEqual(hostId, userId);
    }

    [Fact]
    public async Task Remove_ByAMember_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var victim = await JoinGuestAsync(code, "Mona");
        var guest = await JoinGuestAsync(code, "Ali");
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);
        var (_, stranger) = await factory.CreateUserClientAsync();

        foreach (var client in new[] { guest.Client, user, stranger })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync(PersonUrl(code, victim.Id))).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().DeleteAsync(PersonUrl(code, victim.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await victim.Client.GetAsync(PartyUrl(code))).StatusCode);
    }

    [Fact]
    public async Task Remove_TheHost_Returns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var me = (await GetPartyAsync(host, code)).MyParticipantId;

        Assert.Equal(HttpStatusCode.BadRequest, (await host.DeleteAsync(PersonUrl(code, me))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await host.GetAsync(PartyUrl(code))).StatusCode);
    }

    [Fact]
    public async Task Remove_SomeoneFromAnotherParty_Returns404()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, otherHost) = await factory.CreateUserClientAsync();
        var otherCode = await StartPartyAsync(otherHost);
        var other = await JoinGuestAsync(otherCode, "Mona");

        Assert.Equal(HttpStatusCode.NotFound, (await host.DeleteAsync(PersonUrl(code, other.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.Client.GetAsync(PartyUrl(otherCode))).StatusCode);
    }

    [Fact]
    public async Task RemoveAndLock_ClosedParty_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guest = await JoinGuestAsync(code, "Mona");
        Assert.Equal(HttpStatusCode.NoContent, (await host.PostAsync($"{PartyUrl(code)}/end", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await host.DeleteAsync(PersonUrl(code, guest.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await host.PutAsync(LockUrl(code), null)).StatusCode);
    }

    // ---- lock ----

    [Fact]
    public async Task Lock_NobodyNewGetsIn_EveryoneInsideStays()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guest = await JoinGuestAsync(code, "Mona");
        var (_, user) = await factory.CreateUserClientAsync();
        var participantId = await JoinUserAsync(user, code);
        Assert.False((await GetPreviewAsync(code)).JoinLocked);

        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(LockUrl(code), null)).StatusCode);

        Assert.True((await GetPreviewAsync(code)).JoinLocked);
        Assert.True((await GetPartyAsync(guest.Client, code)).JoinLocked);
        Assert.Equal(participantId, await JoinUserAsync(user, code)); // already in: the same person comes back

        var (_, late) = await factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await late.PostAsync(JoinUrl(code), null)).StatusCode);
        var refused = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = "Ali" });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("locked", await refused.Content.ReadAsStringAsync()); // the join page looks for this word
    }

    [Fact]
    public async Task Unlock_LetsPeopleInAgain()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(LockUrl(code), null)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await host.DeleteAsync(LockUrl(code))).StatusCode);

        await JoinGuestAsync(code, "Mona");
        Assert.False((await GetPartyAsync(host, code)).JoinLocked);
    }

    [Fact]
    public async Task Lock_ByAMember_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var guest = await JoinGuestAsync(code, "Mona");
        var (_, user) = await factory.CreateUserClientAsync();
        await JoinUserAsync(user, code);

        foreach (var client in new[] { guest.Client, user })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsync(LockUrl(code), null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync(LockUrl(code))).StatusCode);
        }
        Assert.False((await GetPreviewAsync(code)).JoinLocked);
    }

    [Fact] // the two together are what keeps someone out
    public async Task RemoveThenLock_TheyCannotComeBack()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();
        var participantId = await JoinUserAsync(user, code);
        Assert.Equal(HttpStatusCode.NoContent, (await host.DeleteAsync(PersonUrl(code, participantId))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await host.PutAsync(LockUrl(code), null)).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await user.PostAsync(JoinUrl(code), null)).StatusCode);
    }

    // ---- names ----

    [Theory]
    [InlineData("نور")]
    [InlineData("نـور")] // stretched with a tatweel
    [InlineData("نور\uFE0F")] // allowed after an emoji, but here it shows nothing
    public async Task Join_GuestWithTheNameOfTheHost_Returns409(string guestName)
    {
        var (hostId, host) = await factory.CreateUserClientAsync();
        await RenameAsync(hostId, "نور");
        var code = await StartPartyAsync(host);

        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("name", await response.Content.ReadAsStringAsync()); // the join page looks for this word
    }

    [Fact]
    public async Task Join_GuestWithTheNameOfAUserInTheParty_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, user) = await factory.CreateUserClientAsync();
        await RenameAsync(userId, "Mona");
        var visitor = factory.CreateClient();

        await JoinUserAsync(user, code);

        Assert.Equal(HttpStatusCode.Conflict,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = "mona" })).StatusCode);
    }

    [Fact]
    public async Task Join_GuestWithTheNameOfAUserOutsideTheParty_GetsIn()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (userId, _) = await factory.CreateUserClientAsync();
        await RenameAsync(userId, "Mona");

        await JoinGuestAsync(code, "Mona");
    }

    [Theory]
    [InlineData("منى\u200F")] // right-to-left mark
    [InlineData("Mo\u200Bna")] // zero width space
    [InlineData("\u202Eanom")] // turns the text around
    [InlineData("\u3164")] // drawn as nothing
    public async Task Join_GuestNameWithHiddenCharacters_Returns400(string guestName)
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("visible", await response.Content.ReadAsStringAsync()); // the join page looks for this word
    }

    [Theory]
    [InlineData("\u200B\u200B", HttpStatusCode.BadRequest)]
    [InlineData("No\u202Eur", HttpStatusCode.BadRequest)]
    [InlineData("نور \u2764\uFE0F", HttpStatusCode.Created)]
    public async Task Register_DisplayName_MustBeReadable(string displayName, HttpStatusCode expected)
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = $"{Guid.NewGuid():N}@test.local", password = "a-good-password", displayName });

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.BadRequest)
            Assert.Contains("visible", await response.Content.ReadAsStringAsync()); // the register page looks for this word
    }

    private static string PartyUrl(string code) => $"{PartiesUrl}/{code}";

    private static string JoinUrl(string code) => $"{PartyUrl(code)}/join";

    private static string LockUrl(string code) => $"{PartyUrl(code)}/lock";

    private static string PersonUrl(string code, Guid participantId) => $"{PartyUrl(code)}/participants/{participantId}";

    private static string CartUrl(string code, Guid dishId) => $"{PartyUrl(code)}/cart/{dishId}";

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

    private async Task<(Guid Id, HttpClient Client)> JoinGuestAsync(string code, string guestName)
    {
        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = (await response.Content.ReadFromJsonAsync<JoinedParty>())!;
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", joined.GuestToken);
        return (joined.ParticipantId, client);
    }

    private static async Task AddAsync(HttpClient client, string code, Guid dishId) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(CartUrl(code, dishId), null)).StatusCode);

    private static async Task<PartyView> GetPartyAsync(HttpClient client, string code) =>
        (await client.GetFromJsonAsync<PartyView>(PartyUrl(code)))!;

    private async Task<PreviewView> GetPreviewAsync(string code) =>
        (await factory.CreateClient().GetFromJsonAsync<PreviewView>($"{PartyUrl(code)}/preview"))!;

    private Task<int> RenameAsync(Guid userId, string name) => factory.QueryAsync(db => db.Users
        .Where(u => u.Id == userId).ExecuteUpdateAsync(set => set.SetProperty(u => u.DisplayName, name)));

    private record StartedParty(string Code);

    private record JoinedParty(Guid ParticipantId, string? GuestToken);

    private record PreviewView(bool JoinLocked);

    private record PartyView(Guid MyParticipantId, bool JoinLocked, List<PersonView> Participants, List<LineView> Cart);

    private record PersonView(Guid Id);

    private record LineView(Guid DishId, int Count);
}
