using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>"We'll eat it", its 30 s undo, and the history (FR-09, D-20, D-44).</summary>
public class MealService(IAppDbContext db, TimeProvider time)
{
    /// <summary>Logs the meal with a snapshot of the cart, then clears the cart, in one save.</summary>
    public Task<EatResultDto> EatFromCartAsync(Guid userId, Guid dishId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var cart = await db.CartItems
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.AddedAtUtc).ThenBy(c => c.DishId)
            .ToListAsync(ct);

        // A rejected dish is hidden from the cart, so it cannot be eaten from it either.
        if (!cart.Any(c => c.DishId == dishId) ||
            !await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not in the cart.");

        var meal = new MealLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            DishId = dishId,
            EatenAtUtc = time.GetUtcNow().UtcDateTime,
            Source = MealLogSource.Cart,
            ClearedCart = cart.Select(c => c.DishId).ToList() // newest first, so undo keeps the order
        };
        db.MealLogs.Add(meal);
        db.CartItems.RemoveRange(cart);
        await db.SaveChangesAsync(ct);

        return new EatResultDto(meal.Id, meal.UndoUntilUtc);
    });

    /// <summary>
    /// Removes the meal and puts the cart back, in one save. Skips dishes that are back in the cart
    /// already or no longer published. Only as many come back as fit in the cart, newest first; a full
    /// cart still undoes the meal (D-97). Interest is not counted again.
    /// </summary>
    public Task UndoAsync(Guid userId, Guid mealId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        // Same lock as adding to the cart, so an add cannot pass the limit meanwhile. Taken before the
        // meal is read, so a second undo waits here and then finds the meal gone.
        await using var transaction = await db.BeginForUserAsync(userId, ct);

        var meal = await db.MealLogs.SingleOrDefaultAsync(m => m.Id == mealId && m.UserId == userId, ct)
            ?? throw new NotFoundException("Meal not found.");

        // The host's decision is logged for several people at once, so one of them cannot undo it (D-60).
        if (meal.Source == MealLogSource.Party)
            throw new DomainException("A party decision cannot be undone.");

        var now = time.GetUtcNow().UtcDateTime;
        if (!meal.CanUndo(now))
            throw new DomainException("It is too late to undo this meal.");

        var inCart = await db.CartItems.Where(c => c.UserId == userId).Select(c => c.DishId).ToListAsync(ct);
        var published = await db.Dishes
            .Where(d => meal.ClearedCart.Contains(d.Id) && d.Status == DishStatus.Published)
            .Select(d => d.Id)
            .ToListAsync(ct);

        // Hidden rows do not use up room, the same count as when adding.
        var visibleCount = await db.CartItems.CountAsync(
            c => c.UserId == userId && c.Dish!.Status == DishStatus.Published, ct);
        var restore = meal.ClearedCart
            .Where(id => published.Contains(id) && !inCart.Contains(id))
            .Take(CartItem.MaxPerUser - visibleCount) // nothing when there is no room
            .ToList();
        for (var i = 0; i < restore.Count; i++)
        {
            // Older items get slightly earlier times, so "newest first" matches the cart before eating.
            db.CartItems.Add(new CartItem { UserId = userId, DishId = restore[i], AddedAtUtc = now.AddMilliseconds(-i) });
        }

        db.MealLogs.Remove(meal);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    });

    /// <summary>The caller's meals, newest first. Dishes rejected later still show: it is their history.</summary>
    public Task<PagedResult<MealLogDto>> HistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct) =>
        db.MealLogs
            .Where(m => m.UserId == userId)
            .OrderByDescending(m => m.EatenAtUtc).ThenBy(m => m.Id)
            .Select(m => new MealLogDto(m.Id, m.DishId, m.Dish!.NameAr ?? m.Dish.NameEn, m.Dish.ImageUrl, m.EatenAtUtc, m.Source.ToString()))
            .ToPagedResultAsync(page, pageSize, ct);
}
