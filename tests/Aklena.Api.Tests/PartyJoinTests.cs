using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PartyJoinTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    [Fact]
    public async Task Party_Create_Returns201WithCode()
    {
        var (_, host) = await factory.CreateUserClientAsync();

        var response = await host.PostAsync(PartiesUrl, null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var started = await response.Content.ReadFromJsonAsync<StartedParty>();
        Assert.Equal(22, started!.Code.Length);
        Assert.EndsWith($"/api/parties/{started.Code}", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task Party_CreateTwice_ReturnsTheOpenOne()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        var again = await host.PostAsync(PartiesUrl, null);

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(code, (await again.Content.ReadFromJsonAsync<StartedParty>())!.Code);
    }

    [Fact]
    public async Task Party_CreateAfterClosed_StartsANewOne()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        await ClosePartyAsync(code);

        var response = await host.PostAsync(PartiesUrl, null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotEqual(code, (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code);
    }

    [Fact]
    public async Task Party_Preview_ShowsHostNameAndStatus()
    {
        var (userId, host) = await factory.CreateUserClientAsync();
        var hostName = $"Host {Tag()}";
        await RenameAsync(userId, hostName);
        var code = await StartPartyAsync(host);

        var preview = await factory.CreateClient().GetFromJsonAsync<PreviewView>($"{PartiesUrl}/{code}/preview");

        Assert.Equal(hostName, preview!.HostName);
        Assert.Equal("Open", preview.Status);
        Assert.Equal(1, preview.ParticipantCount);
    }

    [Fact]
    public async Task Party_Preview_UnknownCode_Returns404()
    {
        var visitor = factory.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound,
            (await visitor.GetAsync($"{PartiesUrl}/{new string('A', 22)}/preview")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync($"{PartiesUrl}/abc/preview")).StatusCode);
    }

    [Fact]
    public async Task Party_Join_AsUser()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();

        var response = await user.PostAsync(JoinUrl(code), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = await response.Content.ReadFromJsonAsync<JoinedParty>();
        Assert.Null(joined!.GuestToken);
        Assert.Null(joined.GuestTokenExpiresAtUtc);

        var party = await user.GetFromJsonAsync<PartyView>($"{PartiesUrl}/{code}");
        Assert.False(party!.IsHost);
        Assert.Equal(2, party.Participants.Count);
        Assert.Equal(joined.ParticipantId, party.MyParticipantId);
    }

    [Fact]
    public async Task Party_Join_AsGuest_GetsToken()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var name = $"Mona {Tag()}";

        var response = await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = name });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var joined = await response.Content.ReadFromJsonAsync<JoinedParty>();
        Assert.False(string.IsNullOrEmpty(joined!.GuestToken));
        Assert.NotNull(joined.GuestTokenExpiresAtUtc);
        Assert.InRange(joined.GuestTokenExpiresAtUtc!.Value,
            DateTime.UtcNow.AddHours(3).AddMinutes(50), DateTime.UtcNow.AddHours(4).AddMinutes(10));

        var party = await ClientWithToken(joined.GuestToken!).GetFromJsonAsync<PartyView>($"{PartiesUrl}/{code}");
        Assert.False(party!.IsHost);
        var me = Assert.Single(party.Participants, p => p.Id == joined.ParticipantId);
        Assert.True(me.IsGuest);
        Assert.Equal(name, me.Name);
    }

    [Fact]
    public async Task Party_JoinTwice_SameParticipant()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, user) = await factory.CreateUserClientAsync();

        var first = await (await user.PostAsync(JoinUrl(code), null)).Content.ReadFromJsonAsync<JoinedParty>();
        var second = await (await user.PostAsync(JoinUrl(code), null)).Content.ReadFromJsonAsync<JoinedParty>();

        Assert.Equal(first!.ParticipantId, second!.ParticipantId);
        var party = await user.GetFromJsonAsync<PartyView>($"{PartiesUrl}/{code}");
        Assert.Equal(2, party!.Participants.Count);
    }

    [Fact]
    public async Task Party_Join_GuestNameTaken_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var visitor = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = "Mona x1" })).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = "mona X1" })).StatusCode);
    }

    /// <summary>The database compares names more loosely than C#; its unique index has the last word.</summary>
    [Theory]
    [InlineData("منـى")] // stretched with a tatweel
    [InlineData("منى\u200f")] // an invisible right-to-left mark
    public async Task Party_Join_GuestNameSameForTheDatabase_Returns409(string lookAlike)
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var visitor = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = "منى" })).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = lookAlike })).StatusCode);
    }

    [Fact]
    public async Task Party_Join_NoGuestName_Returns400()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var visitor = factory.CreateClient();

        Assert.Equal(HttpStatusCode.BadRequest, (await visitor.PostAsync(JoinUrl(code), null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = "   " })).StatusCode);
    }

    [Fact]
    public async Task Party_Join_Full_Returns409()
    {
        var tag = Tag();
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var visitor = factory.CreateClient();

        // The host is participant 1, so 19 more fill the party to 20.
        for (var i = 1; i <= 19; i++)
        {
            var response = await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = $"G{i} {tag}" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Conflict,
            (await visitor.PostAsJsonAsync(JoinUrl(code), new { guestName = $"G20 {tag}" })).StatusCode);

        var (_, user) = await factory.CreateUserClientAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await user.PostAsync(JoinUrl(code), null)).StatusCode);
    }

    [Fact]
    public async Task Party_Join_Closed_Returns409()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        await ClosePartyAsync(code);
        var (_, user) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await user.PostAsync(JoinUrl(code), null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Late {Tag()}" })).StatusCode);
    }

    [Fact]
    public async Task Party_Get_AsHost_IsHost()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        var party = await host.GetFromJsonAsync<PartyView>($"{PartiesUrl}/{code}");

        Assert.Equal(code, party!.Code);
        Assert.Equal("Open", party.Status);
        Assert.True(party.IsHost);
        var hostParticipant = Assert.Single(party.Participants, p => p.IsHost);
        Assert.Equal(party.MyParticipantId, hostParticipant.Id);
        Assert.True(hostParticipant.IsHost);
        Assert.Empty(party.Cart);
        Assert.Null(party.DecidedDish);
    }

    [Fact]
    public async Task Party_ShowsDisplayNamesNotEmails()
    {
        var tag = Tag();
        var (hostId, host) = await factory.CreateUserClientAsync();
        await RenameAsync(hostId, $"Host {tag}");
        var code = await StartPartyAsync(host);

        var (bId, bUser) = await factory.CreateUserClientAsync();
        await RenameAsync(bId, $"Bee {tag}");
        await bUser.PostAsync(JoinUrl(code), null);

        await factory.CreateClient().PostAsJsonAsync(JoinUrl(code), new { guestName = $"Gee {tag}" });

        var response = await host.GetAsync($"{PartiesUrl}/{code}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Contains($"Host {tag}", raw);
        Assert.Contains($"Bee {tag}", raw);
        Assert.Contains($"Gee {tag}", raw);
        Assert.DoesNotContain("@test.local", raw);
        Assert.DoesNotContain("email", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Party_NotMember_Returns403()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);
        var (_, stranger) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"{PartiesUrl}/{code}")).StatusCode);
    }

    [Fact]
    public async Task Party_OtherParty_Returns404()
    {
        var (_, hostA) = await factory.CreateUserClientAsync();
        var codeA = await StartPartyAsync(hostA);
        var guest = await factory.CreateClient().PostAsJsonAsync(JoinUrl(codeA), new { guestName = $"Ali {Tag()}" });
        var guestToken = (await guest.Content.ReadFromJsonAsync<JoinedParty>())!.GuestToken!;

        var (_, hostB) = await factory.CreateUserClientAsync();
        var codeB = await StartPartyAsync(hostB);

        Assert.Equal(HttpStatusCode.NotFound, (await ClientWithToken(guestToken).GetAsync($"{PartiesUrl}/{codeB}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ClientWithToken(guestToken).GetAsync($"{PartiesUrl}/{codeA}")).StatusCode);
    }

    [Fact]
    public async Task Party_Get_NoToken_Returns401()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var code = await StartPartyAsync(host);

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"{PartiesUrl}/{code}")).StatusCode);
    }

    [Fact]
    public async Task Party_Get_UnknownCode_Returns404()
    {
        var (_, host) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.NotFound,
            (await host.GetAsync($"{PartiesUrl}/{new string('A', 22)}")).StatusCode);
    }

    private static string JoinUrl(string code) => $"{PartiesUrl}/{code}/join";

    private static string Tag() => Guid.NewGuid().ToString("N")[..6];

    private async Task<string> StartPartyAsync(HttpClient host)
    {
        var response = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<StartedParty>())!.Code;
    }

    private async Task ClosePartyAsync(string code) =>
        await factory.QueryAsync(async db =>
        {
            var party = await db.Parties.SingleAsync(x => x.Code == code);
            party.End(DateTime.UtcNow);
            return await db.SaveChangesAsync();
        });

    private async Task RenameAsync(Guid userId, string name) =>
        await factory.QueryAsync(async db =>
        {
            (await db.Users.SingleAsync(u => u.Id == userId)).DisplayName = name;
            return await db.SaveChangesAsync();
        });

    private HttpClient ClientWithToken(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record StartedParty(string Code);

    private record PreviewView(string HostName, string Status, int ParticipantCount);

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
