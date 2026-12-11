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

        var imported = 0;
        var errors = new List<string>();
        foreach (var id in ids.Except(known))
        {
            try
            {
                var meal = await source.GetMealAsync(id!, ct)
                    ?? throw new NotFoundException("the source has no details for it.");
                db.Dishes.Add(ToDish(meal, cuisine.Id));
                imported++;
            }
            catch (Exception e) when (e is UpstreamUnavailableException or NotFoundException or DomainException)
            {
                errors.Add($"Meal {id}: {e.Message}");
            }
        }

        // One save at the end: if the request is cancelled half way, nothing is stored.
        await db.SaveChangesAsync(ct);
        return new ImportResultDto(imported, known.Count, errors.Count, errors);
    }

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
