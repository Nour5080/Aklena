using Aklena.Application.Abstractions;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>
/// Interest from adding a dish to a cart, personal or party (D-43, D-59): +1 at most once per dish per
/// UTC day, so add/remove spam cannot inflate it. Adds or changes the row; the caller saves.
/// </summary>
internal static class InterestCounter
{
    public static async Task CountAsync(IAppDbContext db, Guid userId, Guid dishId, DateTime nowUtc, CancellationToken ct)
    {
        var interest = await db.DishInterests.SingleOrDefaultAsync(i => i.UserId == userId && i.DishId == dishId, ct);
        if (interest is null)
        {
            db.DishInterests.Add(new DishInterest { UserId = userId, DishId = dishId, Count = 1, LastCountedAtUtc = nowUtc });
            return;
        }

        if (interest.LastCountedAtUtc.Date < nowUtc.Date)
        {
            interest.Count++;
            interest.LastCountedAtUtc = nowUtc;
        }
    }
}
