using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>Like / dislike buttons (FR-07). Every query is limited to the caller's own rows.</summary>
public class ReactionService(IAppDbContext db, TimeProvider time)
{
    public Task SetAsync(Guid userId, Guid dishId, bool liked, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not found.");

        var reaction = await db.DishReactions.SingleOrDefaultAsync(r => r.UserId == userId && r.DishId == dishId, ct);
        if (reaction is null)
        {
            reaction = new DishReaction { UserId = userId, DishId = dishId };
            db.DishReactions.Add(reaction);
        }

        reaction.Liked = liked;
        reaction.UpdatedAtUtc = time.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    });

    /// <summary>Back to neutral. Nothing to clear is not an error.</summary>
    public Task ClearAsync(Guid userId, Guid dishId, CancellationToken ct) =>
        db.DishReactions.Where(r => r.UserId == userId && r.DishId == dishId).ExecuteDeleteAsync(ct);
}
