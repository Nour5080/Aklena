using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>Adds our own recipes to the catalog (D-70).</summary>
public class HomeDishService(IAppDbContext db, IngredientAdminService ingredients, TimeProvider time)
{
    /// <summary>
    /// Adds the dishes that were never added, waiting for review. One that exists, even if edited or rejected, only
    /// gets our photo when it has none (D-71), so pressing again after the list grows is safe.
    /// </summary>
    public async Task<AddHomeDishesResultDto> AddAsync(CancellationToken ct)
    {
        // Two at once: the unique ExternalId stops the second, which reads again and finds the dishes there.
        var (added, photosFilled) = await db.RepeatOnConflictAsync(() => AddMissingAsync(ct));

        // New ingredients are stored with the English name only; the known list gives the rest (D-66).
        // Runs even when nothing was added, in case it failed the last time.
        await ingredients.FillKnownAsync(ct);
        return new AddHomeDishesResultDto(added, HomeDishes.All.Count - added, photosFilled);
    }

    private async Task<(int Added, int PhotosFilled)> AddMissingAsync(CancellationToken ct)
    {
        var keys = HomeDishes.All.Select(d => d.Key).ToList();
        var stored = await db.Dishes
            .Where(d => d.ExternalId != null && keys.Contains(d.ExternalId))
            .ToDictionaryAsync(d => d.ExternalId!, ct);

        var withoutPhoto = stored.Values
            .Where(d => d.ImageUrl is null && HomeDishPhotos.ByDish.ContainsKey(d.ExternalId!))
            .ToList();
        foreach (var dish in withoutPhoto)
            dish.ImageUrl = HomeDishPhotos.ByDish[dish.ExternalId!].Url;

        var missing = HomeDishes.All.Where(d => !stored.ContainsKey(d.Key)).ToList();
        if (missing.Count > 0)
            await AddDishesAsync(missing, ct);

        await db.SaveChangesAsync(ct);
        return (missing.Count, withoutPhoto.Count);
    }

    private async Task AddDishesAsync(List<HomeDish> missing, CancellationToken ct)
    {
        var countries = missing.Select(d => d.Country).Distinct().ToList();
        var cuisineIds = await db.Cuisines
            .Where(c => countries.Contains(c.MealDbArea!))
            .ToDictionaryAsync(c => c.MealDbArea!, c => c.Id, ct);
        var names = missing.SelectMany(d => d.Ingredients).Select(i => i.NameEn).Distinct().ToList();
        // The database compares without case, so the dictionary does too.
        var byName = await db.Ingredients
            .Where(i => i.NameEn != null && names.Contains(i.NameEn))
            .ToDictionaryAsync(i => i.NameEn!, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var name in names.Where(n => !byName.ContainsKey(n)))
            byName[name] = new Ingredient(null, name);

        db.Dishes.AddRange(missing.Select(d => ToDish(d, cuisineIds[d.Country], byName)));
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
            ImageUrl = HomeDishPhotos.ByDish.GetValueOrDefault(home.Key)?.Url,
            PrepMinutes = home.PrepMinutes,
            Effort = home.Effort,
            Meals = home.Meals,
            Source = DishSource.Admin,
            ExternalId = home.Key,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };
        dish.SetVideoUrl(home.VideoUrl);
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
