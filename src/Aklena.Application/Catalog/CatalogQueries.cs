using System.Linq.Expressions;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Application.Taste;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>What any visitor can read. Every dish query here starts from PublishedDishes (FR-04).</summary>
public class CatalogQueries(IAppDbContext db, TasteSignals taste, TimeProvider time)
{
    private const int PickFromTop = 5;

    private IQueryable<Dish> PublishedDishes => db.Dishes.Where(d => d.Status == DishStatus.Published);

    private static readonly Expression<Func<Dish, DishSummaryDto>> ToSummary = d => new DishSummaryDto(
        d.Id,
        d.NameAr!,
        d.NameEn,
        d.Cuisine!.NameAr,
        d.ImageUrl,
        d.PrepMinutes,
        d.Effort == null ? null : d.Effort.ToString());

    /// <param name="onlyWithDishes">Leaves out cuisines that have no published dish (D-37).</param>
    public Task<List<CuisineDto>> GetCuisinesAsync(bool onlyWithDishes, CancellationToken ct) =>
        db.Cuisines
            .Where(c => !onlyWithDishes || PublishedDishes.Any(d => d.CuisineId == c.Id))
            .OrderBy(c => c.NameAr)
            .Select(c => new CuisineDto(c.Id, c.NameAr, c.NameEn, c.Region.ToString()))
            .ToListAsync(ct);

    /// <param name="userId">Null for visitors: ordered by Arabic name. Otherwise by the user's ranking (FR-10).</param>
    public async Task<PagedResult<DishSummaryDto>> ListDishesAsync(
        Guid? userId, Region? region, int? cuisineId, string? search, int page, int pageSize, CancellationToken ct)
    {
        var byName = ByName(Filter(region, cuisineId, search));
        if (userId is null)
            return await byName.ToPagedResultAsync(page, pageSize, ct);

        // D-42: rank every matching dish in memory, then take the page.
        var ranked = await RankAsync(userId.Value, byName, ct);
        return ranked.ToPagedResult(page, pageSize);
    }

    /// <summary>"اختارلي": a random dish among the user's top 5 after the filters, never a disliked one (D-45).</summary>
    public async Task<DishSummaryDto> PickAsync(Guid userId, Region? region, int? cuisineId, CancellationToken ct)
    {
        var ranked = await RankWithSignalsAsync(userId, ByName(Filter(region, cuisineId, search: null)), ct);
        var top = ranked.Where(r => r.Signals.Liked != false).Take(PickFromTop).ToList();
        if (top.Count == 0)
            throw new NotFoundException("No dish matches these filters.");

        return top[Random.Shared.Next(top.Count)].Dish;
    }

    /// <param name="userId">Null for visitors: MyLiked is null and InCart is false.</param>
    public async Task<DishDetailsDto> GetDishAsync(Guid id, Guid? userId, CancellationToken ct)
    {
        var dish = await PublishedDishes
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
                d.Effort == null ? null : d.Effort.ToString(),
                null,
                false))
            .SingleOrDefaultAsync(ct)
            ?? throw new NotFoundException("Dish not found.");

        var ingredients = await db.DishIngredients
            .Where(i => i.DishId == id)
            .OrderBy(i => i.Position)
            .Select(i => new DishIngredientDto(
                i.IngredientId,
                i.Ingredient!.MainIngredientId ?? i.IngredientId,
                i.Ingredient.NameAr ?? i.Ingredient.NameEn!,
                i.Ingredient.NameAr != null,
                i.QuantityAr ?? i.QuantityEn,
                i.Ingredient.IsStaple))
            .ToListAsync(ct);
        dish = dish with { Ingredients = ingredients };

        if (userId is null)
            return dish;

        var liked = await db.DishReactions
            .Where(r => r.UserId == userId && r.DishId == id)
            .Select(r => (bool?)r.Liked)
            .SingleOrDefaultAsync(ct);
        var inCart = await db.CartItems.AnyAsync(c => c.UserId == userId && c.DishId == id, ct);
        return dish with { MyLiked = liked, InCart = inCart };
    }

    private IQueryable<Dish> Filter(Region? region, int? cuisineId, string? search)
    {
        var dishes = PublishedDishes;

        if (region is not null)
            dishes = dishes.Where(d => d.Cuisine!.Region == region);
        if (cuisineId is not null)
            dishes = dishes.Where(d => d.CuisineId == cuisineId);

        var text = ArabicNormalizer.Normalize(search);
        if (text != "")
            dishes = dishes.Where(d => d.SearchText.Contains(text));

        return dishes;
    }

    private static IQueryable<DishSummaryDto> ByName(IQueryable<Dish> dishes) =>
        dishes.OrderBy(d => d.NameAr).ThenBy(d => d.Id).Select(ToSummary);

    private record Ranked(DishSummaryDto Dish, DishSignals Signals);

    /// <summary>Best first. Equal scores keep the Arabic-name order: OrderByDescending is a stable sort.</summary>
    private async Task<List<DishSummaryDto>> RankAsync(Guid userId, IQueryable<DishSummaryDto> byName, CancellationToken ct) =>
        (await RankWithSignalsAsync(userId, byName, ct)).Select(r => r.Dish).ToList();

    private async Task<List<Ranked>> RankWithSignalsAsync(Guid userId, IQueryable<DishSummaryDto> byName, CancellationToken ct)
    {
        var dishes = await byName.ToListAsync(ct);
        var user = await taste.LoadAsync(userId, ct);
        var now = time.GetUtcNow().UtcDateTime;

        return dishes
            .Select(d => new Ranked(d, user.For(d.Id)))
            .OrderByDescending(r => RankingCalculator.Score(r.Signals, now, user.CooldownDays))
            .ToList();
    }
}
