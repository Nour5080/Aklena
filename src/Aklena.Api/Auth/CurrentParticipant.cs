using System.Security.Claims;
using Aklena.Application.Parties;
using Aklena.Infrastructure.Identity;

namespace Aklena.Api.Auth;

public static class CurrentParticipant
{
    /// <summary>
    /// The caller of a party endpoint: a guest when the token has the "party" claim (only guest tokens
    /// have it), otherwise the logged-in user. Only behind the PartyMember policy.
    /// </summary>
    public static PartyCaller PartyCaller(this ClaimsPrincipal user)
    {
        var party = user.FindFirst(GuestTokenService.PartyClaim)?.Value;
        if (party is null)
            return Application.Parties.PartyCaller.User(user.Id());

        var participant = user.FindFirst(GuestTokenService.ParticipantClaim)?.Value
            ?? throw new InvalidOperationException("A guest token without a participant.");
        return Application.Parties.PartyCaller.Guest(Guid.Parse(party), Guid.Parse(participant));
    }
}
