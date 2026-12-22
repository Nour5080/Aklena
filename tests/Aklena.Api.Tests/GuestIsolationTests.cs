using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Api.Tests;

/// <summary>A guest token must open the party endpoints only, never a user endpoint (D-58).</summary>
[Collection(ApiCollection.Name)]
public class GuestIsolationTests(ApiFactory factory)
{
    private const string PartiesUrl = "/api/parties";

    [Theory]
    [InlineData("GET", "/api/cart")]
    [InlineData("GET", "/api/cart/shopping-list")]
    [InlineData("PUT", "/api/cart/{id}")]
    [InlineData("DELETE", "/api/cart/{id}")]
    [InlineData("POST", "/api/cart/{id}/eat")]
    [InlineData("GET", "/api/me/fridge")]
    [InlineData("PUT", "/api/me/fridge/1")]
    [InlineData("DELETE", "/api/me/fridge/1")]
    [InlineData("DELETE", "/api/me/fridge")]
    [InlineData("GET", "/api/meals")]
    [InlineData("POST", "/api/meals/{id}/undo")]
    [InlineData("PUT", "/api/dishes/{id}/reaction")]
    [InlineData("DELETE", "/api/dishes/{id}/reaction")]
    [InlineData("GET", "/api/me/settings")]
    [InlineData("PUT", "/api/me/settings")]
    [InlineData("GET", "/api/dishes/pick")]
    [InlineData("POST", "/api/dishes/{id}/methods")]
    [InlineData("DELETE", "/api/methods/{id}")]
    [InlineData("GET", "/api/admin/dishes")]
    [InlineData("POST", "/api/admin/imports/themealdb")]
    [InlineData("GET", "/api/admin/ingredients")]
    [InlineData("GET", "/api/admin/methods")]
    [InlineData("POST", "/api/parties")]
    [InlineData("POST", "/api/auth/renew")]
    public async Task GuestToken_RejectedByUserEndpoints(string method, string url)
    {
        var (_, guestToken) = await StartPartyWithGuestAsync();

        var request = new HttpRequestMessage(new HttpMethod(method), url.Replace("{id}", Guid.NewGuid().ToString()));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", guestToken);
        if (method is "POST" or "PUT")
            request.Content = JsonContent.Create(new { });

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GuestToken_WorksOnItsParty()
    {
        var (code, guestToken) = await StartPartyWithGuestAsync();

        var response = await ClientWithToken(guestToken).GetAsync($"{PartiesUrl}/{code}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GuestToken_OnDishList_IsVisitor()
    {
        var (_, guestToken) = await StartPartyWithGuestAsync();

        var withGuest = await ClientWithToken(guestToken).GetAsync("/api/dishes");
        var anonymous = await factory.CreateClient().GetAsync("/api/dishes");

        Assert.Equal(HttpStatusCode.OK, withGuest.StatusCode);
        Assert.Equal(HttpStatusCode.OK, anonymous.StatusCode);
        Assert.Equal(await anonymous.Content.ReadAsStringAsync(), await withGuest.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GuestToken_WrongSignature_Returns401()
    {
        var (code, guestToken) = await StartPartyWithGuestAsync();
        var me = await ClientWithToken(guestToken).GetFromJsonAsync<PartyView>($"{PartiesUrl}/{code}");
        var partyId = await factory.QueryAsync(db => db.Parties
            .Where(p => p.Code == code)
            .Select(p => p.Id)
            .SingleAsync());

        // Same claims and audience as a real guest token, but signed with a different key.
        var forged = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = GuestTokenService.Audience,
            Subject = new ClaimsIdentity(
            [
                new Claim(GuestTokenService.ParticipantClaim, me!.MyParticipantId.ToString()),
                new Claim(GuestTokenService.PartyClaim, partyId.ToString())
            ]),
            Expires = DateTime.UtcNow.AddHours(1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 48))), SecurityAlgorithms.HmacSha256)
        });

        var response = await ClientWithToken(forged).GetAsync($"{PartiesUrl}/{code}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(string Code, string GuestToken)> StartPartyWithGuestAsync()
    {
        var (_, host) = await factory.CreateUserClientAsync();
        var started = await host.PostAsync(PartiesUrl, null);
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        var code = (await started.Content.ReadFromJsonAsync<StartedParty>())!.Code;

        var joined = await factory.CreateClient().PostAsJsonAsync(
            $"{PartiesUrl}/{code}/join", new { guestName = $"Guest {Guid.NewGuid().ToString("N")[..6]}" });
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);

        return (code, (await joined.Content.ReadFromJsonAsync<JoinedParty>())!.GuestToken!);
    }

    private HttpClient ClientWithToken(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private record StartedParty(string Code);

    private record JoinedParty(Guid ParticipantId, string? GuestToken, DateTime? GuestTokenExpiresAtUtc);

    private record PartyView(Guid MyParticipantId);
}
