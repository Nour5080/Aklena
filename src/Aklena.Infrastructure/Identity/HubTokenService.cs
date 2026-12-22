using System.Security.Claims;
using Aklena.Application.Parties;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Infrastructure.Identity;

/// <summary>
/// Tokens that only connect to the party hub (D-75). A browser must put this one in the URL, and URLs end up in
/// logs, so it has its own audience and one minute to live. The connection itself stays open after that.
/// </summary>
public class HubTokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    public const string Audience = "aklena-hub";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    /// <param name="stamp">
    /// The stamp claim of a user's own token, for <c>Watch</c> to compare again (D-99). Null for a guest.
    /// </param>
    public AccessToken Create(PartyCaller caller, string? stamp = null)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = Audience,
            // The same claims as the caller's own token, so the hub reads who it is in the same way.
            Subject = new ClaimsIdentity(caller.IsGuest
                ?
                [
                    new Claim(GuestTokenService.ParticipantClaim, caller.GuestParticipantId.ToString()!),
                    new Claim(GuestTokenService.PartyClaim, caller.GuestPartyId.ToString()!)
                ]
                :
                [
                    new Claim(JwtRegisteredClaimNames.Sub, caller.UserId.ToString()!),
                    new Claim(JwtTokenService.StampClaim, stamp ?? "") // without one, Watch refuses
                ]),
            IssuedAt = now,
            NotBefore = now,
            Expires = now + Lifetime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(options.Value.KeyBytes), SecurityAlgorithms.HmacSha256)
        });

        return new AccessToken(token, handler.ReadJsonWebToken(token).ValidTo);
    }
}
