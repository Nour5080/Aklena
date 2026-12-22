using System.Security.Claims;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Auth;

public static class TokenStamp
{
    /// <summary>
    /// True when the user has logged out of all devices since this token was made, or changed the password, or the
    /// account is gone (D-75). Only for a user's token: a guest has no account.
    /// </summary>
    public static async Task<bool> IsCancelledAsync(this AppDbContext db, ClaimsPrincipal user)
    {
        var userId = user.Id();
        // Not cancelled when the browser leaves: it is one row by its key, and JwtBearer logs a cancelled query as an error.
        var stamp = await db.Users.Where(u => u.Id == userId).Select(u => u.SecurityStamp)
            .SingleOrDefaultAsync(CancellationToken.None);

        return stamp is null || user.FindFirst(JwtTokenService.StampClaim)?.Value != JwtTokenService.HashOf(stamp);
    }
}
