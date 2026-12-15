using Aklena.Application.Abstractions;
using Aklena.Application.Catalog;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>The shopping list for the caller's whole cart (FR-17, D-17, D-51).</summary>
public class ShoppingListService(IAppDbContext db)
{
    /// <summary>Missing first. Only the caller's cart and only published dishes.</summary>
    public async Task<List<ShoppingItemDto>> GetAsync(Guid userId, IReadOnlySet<int> haveIds, CancellationToken ct)
    {
        var have = await FridgeIds.ToMainIdsAsync(db, haveIds, ct);

        // Cart order (newest first), then each dish's own ingredient order.
        var rows = await db.CartItems
            .Where(c => c.UserId == userId && c.Dish!.Status == DishStatus.Published)
            .SelectMany(
                c => db.DishIngredients.Where(i => i.DishId == c.DishId),
                (c, i) => new
                {
                    c.DishId,
                    c.AddedAtUtc,
                    i.Position,
                    DishNameAr = c.Dish!.NameAr!,
                    Name = i.Ingredient!.NameAr ?? i.Ingredient.NameEn!,
                    Quantity = i.QuantityAr ?? i.QuantityEn,
                    MainId = i.Ingredient.MainIngredientId ?? i.IngredientId,
                    MainNameAr = i.Ingredient.MainIngredient == null ? i.Ingredient.NameAr : i.Ingredient.MainIngredient.NameAr,
                    MainNameEn = i.Ingredient.MainIngredient == null ? i.Ingredient.NameEn : i.Ingredient.MainIngredient.NameEn,
                    // D-48: a staple itself, or counting as one.
                    IsStaple = i.Ingredient.IsStaple
                        || (i.Ingredient.MainIngredient != null && i.Ingredient.MainIngredient.IsStaple)
                })
            .OrderByDescending(r => r.AddedAtUtc).ThenBy(r => r.DishId).ThenBy(r => r.Position)
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.MainId)
            .Select(g =>
            {
                var first = g.First();
                var isStaple = g.All(r => r.IsStaple);
                return new ShoppingItemDto(
                    g.Key,
                    first.MainNameAr ?? first.MainNameEn!,
                    first.MainNameAr != null,
                    isStaple,
                    isStaple || have.Contains(g.Key),
                    g.Select(r => new ShoppingUseDto(r.DishId, r.DishNameAr, r.Name, r.Quantity)).ToList());
            })
            .OrderBy(i => i.Have)
            .ThenBy(i => i.Name, StringComparer.Ordinal)
            .ToList();
    }
}
