using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

public class ImportService(IAppDbContext db, IMealSource source, TimeProvider time)
{
    /// <summary>Adds the area's new meals as dishes waiting for review. Known meals are skipped.</summary>
    public async Task<ImportResultDto> ImportAsync(string area, CancellationToken ct)
    {
        var cuisine = await db.Cuisines.AsNoTracking().SingleOrDefaultAsync(c => c.MealDbArea == area, ct)
            ?? throw new DomainException($"Unknown area '{area}'.");

        var ids = (await source.GetMealIdsByAreaAsync(area, ct)).Distinct().ToList();
        var known = await db.Dishes
            .Where(d => d.ExternalId != null && ids.Contains(d.ExternalId))
            .Select(d => d.ExternalId)
            .ToListAsync(ct);

        var errors = new List<string>();
        var newIds = ids.Except(known).ToList();
        var meals = new List<MealDto>();
        foreach (var id in newIds)
        {
            try
            {
                meals.Add(await source.GetMealAsync(id!, ct)
                    ?? throw new NotFoundException("the source has no details for it."));
            }
            catch (Exception e) when (e is UpstreamUnavailableException or NotFoundException)
            {
                errors.Add($"Meal {id}: {e.Message}");
            }
        }

        var ingredients = new IngredientImport(db);
        await ingredients.LoadAsync(meals, ct);

        var imported = 0;
        foreach (var meal in meals)
        {
            try
            {
                var dish = ToDish(meal, cuisine.Id);
                dish.Ingredients.AddRange(ingredients.ToRows(meal.Ingredients));
                db.Dishes.Add(dish);
                imported++;
            }
            catch (DomainException e)
            {
                errors.Add($"Meal {meal.Id}: {e.Message}");
            }
        }

        // One save at the end: if the request is cancelled half way, nothing is stored.
        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Another import saved some of these meals or new ingredients while this one was reading.
        // The unique indexes stopped the duplicates; tell the admin instead of a 500.
        catch (DbUpdateException)
        {
            if (!await AnyStoredAsync(newIds, ct) && !await ingredients.AnyCreatedNameStoredAsync(ct))
                throw; // a different database problem: stays a 500

            throw new ConflictException(
                "Another import saved some of these dishes or ingredients first. Import again to add the rest.");
        }

        return new ImportResultDto(imported, known.Count, errors.Count, errors);
    }

    /// <summary>
    /// Fills ingredients for imported dishes that have none, such as dishes imported before ingredients existed (D-47).
    /// A dish that has any ingredient is never touched, so the admin's edits stay.
    /// </summary>
    public async Task<FillIngredientsResultDto> FillIngredientsAsync(CancellationToken ct)
    {
        var dishes = await db.Dishes
            .Where(d => d.Source == DishSource.TheMealDb && d.ExternalId != null && !d.Ingredients.Any())
            .OrderBy(d => d.CreatedAtUtc).ThenBy(d => d.Id)
            .ToListAsync(ct);

        var errors = new List<string>();
        var found = new List<(Dish Dish, MealDto Meal)>();
        foreach (var dish in dishes)
        {
            // No catch for UpstreamUnavailableException: when TheMealDB is down, every call would wait
            // for the timeout, so the first failure stops the run (502) and nothing is saved.
            var meal = await source.GetMealAsync(dish.ExternalId!, ct);
            if (meal is null)
                errors.Add($"Meal {dish.ExternalId}: the source has no details for it.");
            else if (meal.Ingredients.Count == 0)
                errors.Add($"Meal {dish.ExternalId}: the source lists no ingredients.");
            else
                found.Add((dish, meal));
        }

        var ingredients = new IngredientImport(db);
        await ingredients.LoadAsync(found.Select(f => f.Meal), ct);

        var filled = 0;
        foreach (var (dish, meal) in found)
        {
            try
            {
                dish.Ingredients.AddRange(ingredients.ToRows(meal.Ingredients));
                filled++;
            }
            catch (DomainException e)
            {
                errors.Add($"Meal {dish.ExternalId}: {e.Message}");
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Another fill or import ran at the same time and saved first.
        catch (DbUpdateException)
        {
            var dishIds = found.Select(f => f.Dish.Id).ToList();
            if (!await db.DishIngredients.AnyAsync(i => dishIds.Contains(i.DishId), ct)
                && !await ingredients.AnyCreatedNameStoredAsync(ct))
                throw; // a different database problem: stays a 500

            throw new ConflictException("Another import saved some of these ingredients first. Run it again.");
        }

        return new FillIngredientsResultDto(filled, errors.Count, errors);
    }

    /// <summary>Asks the database itself; the dishes this import added are not counted.</summary>
    private Task<bool> AnyStoredAsync(List<string?> externalIds, CancellationToken ct) =>
        db.Dishes.AnyAsync(d => d.ExternalId != null && externalIds.Contains(d.ExternalId), ct);

    private Dish ToDish(MealDto meal, int cuisineId)
    {
        if (meal.Name.Length > Dish.MaxNameLength)
            throw new DomainException("the name is too long.");

        var dish = new Dish
        {
            NameEn = meal.Name,
            InstructionsEn = meal.Instructions,
            CuisineId = cuisineId,
            ImageUrl = Fits(meal.ImageUrl) && HttpsUrl.IsValid(meal.ImageUrl) ? meal.ImageUrl : null,
            Source = DishSource.TheMealDb,
            ExternalId = meal.Id,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime
        };

        // A bad link should not block the dish; the admin can add a video during review.
        if (Fits(meal.YoutubeUrl) && VideoUrl.IsValid(meal.YoutubeUrl))
            dish.SetVideoUrl(meal.YoutubeUrl);

        return dish;
    }

    private static bool Fits(string? url) => url is { Length: <= Dish.MaxUrlLength };
}
