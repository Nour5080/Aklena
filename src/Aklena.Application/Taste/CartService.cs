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

    public async Task AddAsync(Guid userId, Guid dishId, CancellationToken ct)
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == dishId && d.Status == DishStatus.Published, ct))
            throw new NotFoundException("Dish not found.");

        // Already there: nothing to do, even when the cart is full.
        if (await db.CartItems.AnyAsync(c => c.UserId == userId && c.DishId == dishId, ct))
            return;

        var visibleCount = await db.CartItems.CountAsync(
            c => c.UserId == userId && c.Dish!.Status == DishStatus.Published, ct);
        if (visibleCount >= CartItem.MaxPerUser)
            throw new DomainException($"The cart can hold at most {CartItem.MaxPerUser} dishes.");

        var now = time.GetUtcNow().UtcDateTime;
        db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = now });
        await CountInterestAsync(userId, dishId, now, ct);
        await db.SaveChangesAsync(ct); // the item and the interest are saved together
    }

    /// <summary>Not being in the cart is not an error.</summary>
    public Task RemoveAsync(Guid userId, Guid dishId, CancellationToken ct) =>
        db.CartItems.Where(c => c.UserId == userId && c.DishId == dishId).ExecuteDeleteAsync(ct);

    /// <summary>+1 at most once per dish per UTC day (D-43), so add/remove spam cannot inflate it.</summary>
    private async Task CountInterestAsync(Guid userId, Guid dishId, DateTime nowUtc, CancellationToken ct)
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
