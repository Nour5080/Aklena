using System.Security.Claims;

namespace Aklena.Api.Auth;

public static class CurrentUser
{
    /// <summary>
    /// The logged-in user's id, from the token's "sub" claim (Identity.Name, see AuthSetup).
    /// Only call it behind [Authorize]: there is always a valid token there.
    /// </summary>
    public static Guid Id(this ClaimsPrincipal user) =>
        Guid.Parse(user.Identity?.Name ?? throw new InvalidOperationException("No logged-in user."));

    /// <summary>The user's id on endpoints that visitors can call too; null for a visitor.</summary>
    public static Guid? IdOrNull(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.Id() : null;
}
