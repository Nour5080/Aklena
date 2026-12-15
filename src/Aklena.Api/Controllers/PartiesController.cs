using Aklena.Api.Auth;
using Aklena.Api.Limits;
using Aklena.Application.Parties;
using Aklena.Application.Parties.Dtos;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace Aklena.Api.Controllers;

/// <remarks>A party code is always 22 characters, so anything else is a 404 before any query.</remarks>
[ApiController]
[Route("api/parties")]
public class PartiesController(
    PartyService parties, GuestTokenService guestTokens, HubTokenService hubTokens) : ControllerBase
{
    /// <summary>201 with a new party, or 200 with the host's party that is still open.</summary>
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Start(CancellationToken ct)
    {
        var result = await parties.StartAsync(User.Id(), ct);
        var dto = new PartyStartedDto(result.Code);
        return result.Created ? CreatedAtAction(nameof(Get), new { code = result.Code }, dto) : Ok(dto);
    }

    /// <summary>A token to connect to the hub with, good for one minute. The hub checks the party itself.</summary>
    [HttpPost("hub-token")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public HubTokenDto HubToken() => new(hubTokens.Create(User.PartyCaller()).Value);

    [HttpGet("{code:length(22)}/preview")]
    public Task<PartyPreviewDto> Preview(string code, CancellationToken ct) => parties.PreviewAsync(code, ct);

    /// <summary>Logged in: joins with the account (no body). Visitor: {guestName} → a guest token.</summary>
    [HttpPost("{code:length(22)}/join")]
    [EnableRateLimiting(RateLimitSetup.JoinPolicy)]
    public async Task<JoinedPartyDto> Join(
        string code,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] JoinPartyRequest? body,
        CancellationToken ct)
    {
        var joined = await parties.JoinAsync(code, User.IdOrNull(), body?.GuestName, ct);
        if (!joined.IsGuest)
            return new JoinedPartyDto(joined.ParticipantId, null, null);

        var token = guestTokens.Create(joined.PartyId, joined.ParticipantId);
        return new JoinedPartyDto(joined.ParticipantId, token.Value, token.ExpiresAtUtc);
    }

    [HttpGet("{code:length(22)}")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public Task<PartyDto> Get(string code, CancellationToken ct) => parties.GetAsync(code, User.PartyCaller(), ct);

    /// <summary>Adds the caller's own pick to the shared cart (D-59).</summary>
    [HttpPut("{code:length(22)}/cart/{dishId:guid}")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> AddToCart(string code, Guid dishId, CancellationToken ct)
    {
        await parties.AddToCartAsync(code, User.PartyCaller(), dishId, ct);
        return NoContent();
    }

    /// <summary>"هناكلها" (D-60): host only; logs the meal for every registered participant and closes the party.</summary>
    [HttpPost("{code:length(22)}/decide")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> Decide(string code, DecidePartyRequest body, CancellationToken ct)
    {
        await parties.DecideAsync(code, User.PartyCaller(), body.DishId!.Value, ct);
        return NoContent();
    }

    /// <summary>The host closes the party without a decision.</summary>
    [HttpPost("{code:length(22)}/end")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> End(string code, CancellationToken ct)
    {
        await parties.EndAsync(code, User.PartyCaller(), ct);
        return NoContent();
    }

    /// <summary>The host takes someone out, with their picks (D-77).</summary>
    [HttpDelete("{code:length(22)}/participants/{participantId:guid}")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> Remove(string code, Guid participantId, CancellationToken ct)
    {
        await parties.RemoveAsync(code, User.PartyCaller(), participantId, ct);
        return NoContent();
    }

    /// <summary>The host lets nobody new in; everyone inside stays (D-77).</summary>
    [HttpPut("{code:length(22)}/lock")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> Lock(string code, CancellationToken ct)
    {
        await parties.SetJoinLockedAsync(code, User.PartyCaller(), true, ct);
        return NoContent();
    }

    [HttpDelete("{code:length(22)}/lock")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> Unlock(string code, CancellationToken ct)
    {
        await parties.SetJoinLockedAsync(code, User.PartyCaller(), false, ct);
        return NoContent();
    }

    /// <summary>Removes the caller's own pick; someone else's pick is a 404.</summary>
    [HttpDelete("{code:length(22)}/cart/{dishId:guid}")]
    [Authorize(Policy = AuthSetup.PartyMemberPolicy)]
    public async Task<IActionResult> RemoveFromCart(string code, Guid dishId, CancellationToken ct)
    {
        await parties.RemoveFromCartAsync(code, User.PartyCaller(), dishId, ct);
        return NoContent();
    }
}
