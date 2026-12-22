using Aklena.Api.Auth;
using Aklena.Api.Hubs;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;

namespace Aklena.Api.Limits;

/// <summary>
/// Whose request it is, only to count it (D-101). It checks the token's signature and date but asks no database,
/// so it runs before the login is checked. It says nothing about what the request may do: a cancelled token
/// has an owner here too.
/// </summary>
public class RequestOwner(IOptionsMonitor<JwtBearerOptions> schemes)
{
    private const string Bearer = JwtBearerDefaults.AuthenticationScheme + " ";

    /// <summary>One text per person, or per address when no token proves who it is.</summary>
    public async Task<string> OfAsync(HttpContext context)
    {
        var onHub = context.Request.Path.StartsWithSegments(PartyHub.Path);
        if (TokenOf(context.Request, onHub) is { } token)
        {
            string[] accepted = onHub
                ? [AuthSetup.HubScheme]
                : [JwtBearerDefaults.AuthenticationScheme, AuthSetup.GuestScheme];
            foreach (var scheme in accepted)
            {
                if (await OwnerAsync(token, schemes.Get(scheme)) is { } owner)
                    return owner;
            }
        }

        return $"address:{ClientAddress.Of(context)}";
    }

    private static string? TokenOf(HttpRequest request, bool onHub)
    {
        if (onHub && request.Query.TryGetValue(AuthSetup.HubTokenQuery, out var inQuery))
            return inQuery;

        var header = request.Headers[HeaderNames.Authorization].ToString();
        return header.StartsWith(Bearer, StringComparison.OrdinalIgnoreCase) ? header[Bearer.Length..].Trim() : null;
    }

    private static async Task<string?> OwnerAsync(string token, JwtBearerOptions scheme)
    {
        // Never read a claim before this: anyone can write a token with someone else's id in it.
        var result = await scheme.TokenHandlers[0].ValidateTokenAsync(token, scheme.TokenValidationParameters);
        if (!result.IsValid)
            return null;

        // With the stamp, so a cancelled token has its own count and cannot use up its owner's.
        var claims = result.ClaimsIdentity;
        return claims.FindFirst(JwtRegisteredClaimNames.Sub)?.Value is { } userId
            ? $"user:{userId}:{claims.FindFirst(JwtTokenService.StampClaim)?.Value}"
            : $"guest:{claims.FindFirst(GuestTokenService.ParticipantClaim)?.Value}";
    }
}
