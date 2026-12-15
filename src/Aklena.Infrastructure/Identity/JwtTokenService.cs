using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Infrastructure.Identity;

public record AccessToken(string Value, DateTime ExpiresAtUtc);

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider time)
{
    /// <summary>Compared with the account on every request, so the token can be cancelled (D-75).</summary>
    public const string StampClaim = "stamp";

    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan AdminLifetime = TimeSpan.FromHours(2); // it opens more, so it lives less

    public AccessToken Create(AppUser user, ICollection<string> roles)
    {
        var stamp = user.SecurityStamp ?? throw new InvalidOperationException("The user has no security stamp.");
        var now = time.GetUtcNow().UtcDateTime;

        var claims = new ClaimsIdentity();
        claims.AddClaim(new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()));
        claims.AddClaim(new Claim(StampClaim, HashOf(stamp)));
        claims.AddClaims(roles.Select(role => new Claim(JwtOptions.RoleClaim, role)));

        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = JwtOptions.Issuer,
            Audience = JwtOptions.Audience,
            Subject = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + (roles.Contains(Roles.Admin) ? AdminLifetime : Lifetime),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(options.Value.KeyBytes), SecurityAlgorithms.HmacSha256)
        });

        // Tokens store whole seconds, so report the expiry exactly as the token has it.
        return new AccessToken(token, handler.ReadJsonWebToken(token).ValidTo);
    }

    /// <summary>Anyone holding a token can read it, and Identity can make codes from the stamp, so only a hash goes in.</summary>
    public static string HashOf(string securityStamp) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(securityStamp)));
}
