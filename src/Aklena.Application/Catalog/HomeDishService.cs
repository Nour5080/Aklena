using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>Adds our own Egyptian recipes to the catalog (D-70).</summary>
public class HomeDishService(IAppDbContext db, IngredientAdminService ingredients, TimeProvider time)
{
    /// <summary>
    /// Adds the dishes that were never added, waiting for review. One that exists is never touched, even if edited
    /// or rejected, so pressing again after the list grows is safe.
    /// </summary>
    public async Task<AddHomeDishesResultDto> AddAsync(CancellationToken ct)
    {
        // Two at once: the unique ExternalId stops the second, which reads again and finds the dishes there.
        var added = await db.RepeatOnConflictAsync(() => AddMissingAsync(ct));

        // New ingredients are stored with the English name only; the known list gives the rest (D-66).
        // Runs even when nothing was added, in case it failed the last time.
        await ingredients.FillKnownAsync(ct);
        return new AddHomeDishesResultDto(added, HomeDishes.All.Count - added);
    }

    private async Task<int> AddMissingAsync(CancellationToken ct)
    {
        var keys = HomeDishes.All.Select(d => d.Key).ToList();
        var stored = await db.Dishes
            .Where(d => d.ExternalId != null && keys.Contains(d.ExternalId))
            .Select(d => d.ExternalId)
            .ToListAsync(ct);
        var missing = HomeDishes.All.Where(d => !stored.Contains(d.Key)).ToList();
        if (missing.Count == 0)
            return 0;

        var cuisineId = await db.Cuisines
            .Where(c => c.MealDbArea == HomeDishes.CuisineArea)
            .Select(c => c.Id)
            .SingleAsync(ct);
        var names = missing.SelectMany(d => d.Ingredients).Select(i => i.NameEn).Distinct().ToList();
        // The database compares without case, so the dictionary does too.
        var byName = await db.Ingredients
            .Where(i => i.NameEn != null && names.Contains(i.NameEn))
            .ToDictionaryAsync(i => i.NameEn!, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var name in names.Where(n => !byName.ContainsKey(n)))
            byName[name] = new Ingredient(null, name);

        db.Dishes.AddRange(missing.Select(d => ToDish(d, cuisineId, byName)));
        await db.SaveChangesAsync(ct);
        return missing.Count;
    }

    private Dish ToDish(HomeDish home, int cuisineId, Dictionary<string, Ingredient> byName)
    {
        var dish = new Dish
        {
            NameAr = home.NameAr,
            NameEn = home.NameEn,
            DescriptionAr = home.DescriptionAr,
            InstructionsAr = string.Join('\n', home.Steps),
            CuisineId = cuisineId,
            PrepMinutes = home.PrepMinutes,
            Effort = home.Effort,
            Source = DishSource.Admin,
            ExternalId = home.Key,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };
        dish.RefreshSearchText();
        dish.Ingredients.AddRange(home.Ingredients.Select((line, index) => new DishIngredient
        {
            Position = index + 1,
            Ingredient = byName[line.NameEn],
            QuantityAr = line.QuantityAr
        }));
        return dish;
    }
}
