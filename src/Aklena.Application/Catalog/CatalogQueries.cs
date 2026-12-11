using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>What any visitor can read. Every dish query here starts from PublishedDishes (FR-04).</summary>
public class CatalogQueries(IAppDbContext db)
{
    private IQueryable<Dish> PublishedDishes => db.Dishes.Where(d => d.Status == DishStatus.Published);

    /// <param name="onlyWithDishes">Leaves out cuisines that have no published dish (D-37).</param>
    public Task<List<CuisineDto>> GetCuisinesAsync(bool onlyWithDishes, CancellationToken ct) =>
        db.Cuisines
            .Where(c => !onlyWithDishes || PublishedDishes.Any(d => d.CuisineId == c.Id))
            .OrderBy(c => c.NameAr)
            .Select(c => new CuisineDto(c.Id, c.NameAr, c.NameEn, c.Region.ToString()))
            .ToListAsync(ct);

    public Task<PagedResult<DishSummaryDto>> ListDishesAsync(
        Region? region, int? cuisineId, string? search, int page, int pageSize, CancellationToken ct)
    {
        var dishes = PublishedDishes;

        if (region is not null)
            dishes = dishes.Where(d => d.Cuisine!.Region == region);
        if (cuisineId is not null)
            dishes = dishes.Where(d => d.CuisineId == cuisineId);

        var text = ArabicNormalizer.Normalize(search);
        if (text != "")
            dishes = dishes.Where(d => d.SearchText.Contains(text));

        return dishes
            .OrderBy(d => d.NameAr).ThenBy(d => d.Id)
            .Select(d => new DishSummaryDto(
                d.Id,
                d.NameAr!,
                d.NameEn,
                d.Cuisine!.NameAr,
                d.ImageUrl,
                d.PrepMinutes,
                d.Effort == null ? null : d.Effort.ToString()))
            .ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<DishDetailsDto> GetDishAsync(Guid id, CancellationToken ct) =>
        await PublishedDishes
            .Where(d => d.Id == id)
            .Select(d => new DishDetailsDto(
                d.Id,
                d.NameAr!,
                d.NameEn,
                d.DescriptionAr,
                d.DescriptionEn,
                d.InstructionsAr,
                d.InstructionsEn,
                d.CuisineId,
                d.Cuisine!.NameAr,
                d.Cuisine.Region.ToString(),
                d.VideoUrl,
                d.ImageUrl,
                d.PrepMinutes,
                d.Effort == null ? null : d.Effort.ToString()))
            .SingleOrDefaultAsync(ct)
        ?? throw new NotFoundException("Dish not found.");
}
