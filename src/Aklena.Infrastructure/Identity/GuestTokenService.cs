using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Aklena.Infrastructure.Identity;

/// <summary>
/// Tokens for party guests (D-58). Their own audience keeps them away from every user endpoint,
/// and they carry no "sub", so nothing can read them as a user.
/// </summary>
public class GuestTokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    public const string Audience = "aklena-party";
    public const string ParticipantClaim = "pid";
    public const string PartyClaim = "party";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(4);

    public AccessToken Create(Guid partyId, Guid participantId)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(
            [
                new Claim(ParticipantClaim, participantId.ToString()),
                new Claim(PartyClaim, partyId.ToString())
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
