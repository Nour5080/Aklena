using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>The user's cart (FR-08). Every query is limited to the caller's own rows.</summary>
public class CartService(IAppDbContext db, TimeProvider time)
{
    /// <summary>Newest first. A dish that was rejected after it was added is hidden, not an error.</summary>
    public Task<List<CartItemDto>> ListAsync(Guid userId, CancellationToken ct) => db.CartItems
        .Where(c => c.UserId == userId && c.Dish!.Status == DishStatus.Published)
        .OrderByDescending(c => c.AddedAtUtc).ThenBy(c => c.DishId)
        .Select(c => new CartItemDto(c.DishId, c.Dish!.NameAr!, c.Dish.ImageUrl, c.AddedAtUtc))
        .ToListAsync(ct);

    /// <summary>Adding twice is nothing, also when both requests come at once (a double click).</summary>
    public Task AddAsync(Guid userId, Guid dishId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not found.");

        await using var transaction = await db.BeginForUserAsync(userId, ct);

        // Already there: nothing to do, even when the cart is full.
        if (await db.CartItems.AnyAsync(c => c.UserId == userId && c.DishId == dishId, ct))
            return;

        var visibleCount = await db.CartItems.CountAsync(
            c => c.UserId == userId && c.Dish!.Status == DishStatus.Published, ct);
        if (visibleCount >= CartItem.MaxPerUser)
            throw new DomainException($"The cart can hold at most {CartItem.MaxPerUser} dishes.");

        var now = time.GetUtcNow().UtcDateTime;
        db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = now });
        await InterestCounter.CountAsync(db, userId, dishId, now, ct);
        await db.SaveChangesAsync(ct); // the item and the interest are saved together
        await transaction.CommitAsync(ct);
    });

    /// <summary>Not being in the cart is not an error.</summary>
    public Task RemoveAsync(Guid userId, Guid dishId, CancellationToken ct) =>
        db.CartItems.Where(c => c.UserId == userId && c.DishId == dishId).ExecuteDeleteAsync(ct);
}
