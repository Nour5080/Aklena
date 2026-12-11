using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Infrastructure.Identity;

public record AccessToken(string Value, DateTime ExpiresAtUtc);

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public AccessToken Create(Guid userId, IEnumerable<string> roles)
    {
        var now = time.GetUtcNow().UtcDateTime;

        var claims = new ClaimsIdentity();
        claims.AddClaim(new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()));
        claims.AddClaims(roles.Select(role => new Claim(JwtOptions.RoleClaim, role)));

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            Subject = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + Lifetime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(options.Value.KeyBytes), SecurityAlgorithms.HmacSha256)
        });

        // Tokens store whole seconds, so report the expiry exactly as the token has it.
        return new AccessToken(token, handler.ReadJsonWebToken(token).ValidTo);
    }
}
