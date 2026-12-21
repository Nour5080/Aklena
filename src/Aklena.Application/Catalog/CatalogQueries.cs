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
    /// <summary>The browser hides what is already in the fridge, so a full fridge must still leave 20 to offer.</summary>
    private const int MaxIngredientOptions = DishFilter.MaxHave + 20;

    private const int MaxMissingNames = 3;

    /// <summary>D-53: "pick for me" avoids a dish eaten this recently, when any other dish matches.</summary>
    private static readonly TimeSpan PickSkipsEatenWithin = TimeSpan.FromHours(24);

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
        Guid? userId, DishFilter filter, int page, int pageSize, CancellationToken ct)
    {
        var dishes = Filter(filter);
        var byName = ByName(dishes);
        if (userId is null && filter.HaveIds.Count == 0)
            return await byName.ToPagedResultAsync(page, pageSize, ct);

        // D-42: rank every matching dish in memory, then take the page.
        var ordered = userId is null ? await byName.ToListAsync(ct) : await RankAsync(userId.Value, byName, ct);
        if (filter.HaveIds.Count == 0)
            return ordered.ToPagedResult(page, pageSize);

        // D-49: by % of ingredients you have; equal % keeps the order above (stable sort).
        var matches = await FridgeMatchesAsync(dishes, filter.HaveIds, ct);
        return ordered
            .Select(d => WithMatch(d, matches))
            .Where(d => d.MatchPercent > 0)
            .OrderByDescending(d => d.MatchPercent)
            .ToList()
            .ToPagedResult(page, pageSize);
    }

    /// <summary>
    /// "اختارلي": a random dish by the rule of <see cref="PickCalculator"/> (D-85), never a disliked one (D-45).
    /// Dishes eaten in the last 24 hours are skipped while any other dish matches (D-53).
    /// </summary>
    /// <param name="skip">What it picked before, newest first, so pressing again gives another dish.</param>
    public async Task<DishSummaryDto> PickAsync(
        Guid userId, DishFilter filter, IReadOnlyList<Guid> skip, CancellationToken ct)
    {
        var dishes = Filter(filter with { Search = null });
        var candidates = (await RankWithSignalsAsync(userId, ByName(dishes), ct))
            .Where(r => r.Signals.Liked != false)
            .ToList();

        // The fridge filter sends its own ids; without it, the fridge saved in the account counts.
        var fridgeFilter = filter.HaveIds.Count > 0;
        var have = fridgeFilter
            ? filter.HaveIds
            : await db.FridgeItems.Where(f => f.UserId == userId).Select(f => f.IngredientId).ToHashSetAsync(ct);
        var matches = have.Count > 0 ? await FridgeMatchesAsync(dishes, have, ct) : [];

        if (fridgeFilter)
        {
            candidates = candidates
                .Select(r => r with { Dish = WithMatch(r.Dish, matches) })
                .Where(r => r.Dish.MatchPercent > 0)
                .ToList();
        }

        var recently = time.GetUtcNow().UtcDateTime - PickSkipsEatenWithin;
        if (candidates.Any(r => !(r.Signals.LastEatenAtUtc > recently)))
            candidates.RemoveAll(r => r.Signals.LastEatenAtUtc > recently);
        if (candidates.Count == 0)
            throw new NotFoundException("No dish matches these filters.");

        // With few dishes the oldest picks come back first, and the newest one last.
        for (var count = skip.Count; count > 0; count--)
        {
            var newest = skip.Take(count).ToHashSet();
            if (candidates.All(r => newest.Contains(r.Dish.Id)))
                continue;
            candidates.RemoveAll(r => newest.Contains(r.Dish.Id));
            break;
        }

        var index = PickCalculator.Choose(
            candidates.Select(r => new PickCandidate(r.Signals, r.Score, matches.GetValueOrDefault(r.Dish.Id)?.Percent)).ToList(),
            Random.Shared.NextDouble(),
            Random.Shared.NextDouble());
        return candidates[index].Dish;
    }

    /// <summary>Main ingredients for the fridge picker, or the named ones (to show saved chips).</summary>
    public Task<List<IngredientOptionDto>> SearchIngredientsAsync(string? search, IReadOnlySet<int> ids, CancellationToken ct)
    {
        if (ids.Count > 0)
        {
            var idList = ids.ToList(); // EF Core translates List.Contains, not a set's
            return db.Ingredients
                .Where(i => idList.Contains(i.Id))
                .OrderBy(i => i.Id)
                .Select(i => new IngredientOptionDto(i.Id, i.NameAr ?? i.NameEn!, i.NameAr != null))
                .ToListAsync(ct);
        }

        // A main ingredient counts as used when a published dish uses it or one that counts as it (D-54).
        // Counted once for all of them: counting inside the Select below runs again for every ingredient.
        var uses = db.DishIngredients
            .Where(di => PublishedDishes.Any(d => d.Id == di.DishId))
            .GroupBy(di => di.Ingredient!.MainIngredientId ?? di.IngredientId)
            .Select(g => new { MainId = g.Key, Count = g.Count() });
        var mains = db.Ingredients.Where(i => i.MainIngredientId == null && !i.IsStaple);

        var text = ArabicNormalizer.Normalize(search);
        if (text != "")
            mains = mains.Where(i => i.SearchText.Contains(text)
                || db.Ingredients.Any(x => x.MainIngredientId == i.Id && x.SearchText.Contains(text)));

        return mains
            .Join(uses, i => i.Id, u => u.MainId, (i, u) => new
            {
                i.Id,
                Name = i.NameAr ?? i.NameEn!,
                IsArabic = i.NameAr != null,
                Uses = u.Count
            })
            .OrderByDescending(x => x.Uses).ThenBy(x => x.Name).ThenBy(x => x.Id)
            .Take(MaxIngredientOptions)
            .Select(x => new IngredientOptionDto(x.Id, x.Name, x.IsArabic))
            .ToListAsync(ct);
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
                i.Ingredient.IsStaple
                    || (i.Ingredient.MainIngredient != null && i.Ingredient.MainIngredient.IsStaple)))
            .ToListAsync(ct);
        dish = dish with { Ingredients = ingredients, PhotoCredit = HomeDishPhotos.CreditFor(dish.ImageUrl) };

        if (userId is null)
            return dish;

        var liked = await db.DishReactions
            .Where(r => r.UserId == userId && r.DishId == id)
            .Select(r => (bool?)r.Liked)
            .SingleOrDefaultAsync(ct);
        var inCart = await db.CartItems.AnyAsync(c => c.UserId == userId && c.DishId == id, ct);
        return dish with { MyLiked = liked, InCart = inCart };
    }

    private IQueryable<Dish> Filter(DishFilter filter)
    {
        var dishes = PublishedDishes;

        if (filter.Region is not null)
            dishes = dishes.Where(d => d.Cuisine!.Region == filter.Region);
        if (filter.CuisineId is not null)
            dishes = dishes.Where(d => d.CuisineId == filter.CuisineId);
        // D-50: an unknown time cannot be promised as "under X minutes".
        if (filter.MaxMinutes is not null)
            dishes = dishes.Where(d => d.PrepMinutes != null && d.PrepMinutes <= filter.MaxMinutes);
        if (filter.Effort is not null)
            dishes = dishes.Where(d => d.Effort == filter.Effort);
        if (filter.Meal is not null)
            dishes = dishes.Where(d => (d.Meals & filter.Meal) != 0);

        var text = ArabicNormalizer.Normalize(filter.Search);
        if (text != "")
            dishes = dishes.Where(d => d.SearchText.Contains(text));

        return dishes;
    }

    private record Match(int? Percent, IReadOnlyList<IngredientOptionDto> Missing, int MissingCount);

    private static DishSummaryDto WithMatch(DishSummaryDto dish, Dictionary<Guid, Match> matches) =>
        matches.GetValueOrDefault(dish.Id) is { } match
            ? dish with { MatchPercent = match.Percent, Missing = match.Missing, MissingCount = match.MissingCount }
            : dish;

    /// <summary>% (FridgeMatch) and what is missing (D-68) per dish; dishes without ingredient rows are not in the result.</summary>
    private async Task<Dictionary<Guid, Match>> FridgeMatchesAsync(
        IQueryable<Dish> dishes, IReadOnlySet<int> haveIds, CancellationToken ct)
    {
        var have = await FridgeIds.ToMainIdsAsync(db, haveIds, ct);
        var rows = await db.DishIngredients
            .Where(i => dishes.Any(d => d.Id == i.DishId))
            .Select(i => new
            {
                i.DishId,
                i.Position,
                MainId = i.Ingredient!.MainIngredientId ?? i.IngredientId,
                MainNameAr = i.Ingredient.MainIngredient == null ? i.Ingredient.NameAr : i.Ingredient.MainIngredient.NameAr,
                MainNameEn = i.Ingredient.MainIngredient == null ? i.Ingredient.NameEn : i.Ingredient.MainIngredient.NameEn,
                // D-67: a staple itself, or counting as one.
                IsStaple = i.Ingredient.IsStaple
                    || (i.Ingredient.MainIngredient != null && i.Ingredient.MainIngredient.IsStaple)
            })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.DishId)
            .ToDictionary(g => g.Key, g =>
            {
                var missing = g
                    .Where(r => !r.IsStaple && !have.Contains(r.MainId))
                    .OrderBy(r => r.Position)
                    .DistinctBy(r => r.MainId)
                    .Select(r => new IngredientOptionDto(r.MainId, r.MainNameAr ?? r.MainNameEn!, r.MainNameAr != null))
                    .ToList();
                return new Match(
                    FridgeMatch.Percent(g.Select(r => (r.MainId, r.IsStaple)), have),
                    missing.Take(MaxMissingNames).ToList(),
                    missing.Count);
            });
    }

    private static IQueryable<DishSummaryDto> ByName(IQueryable<Dish> dishes) =>
        dishes.OrderBy(d => d.NameAr).ThenBy(d => d.Id).Select(ToSummary);

    private record Ranked(DishSummaryDto Dish, DishSignals Signals, double Score);

    /// <summary>Best first. Equal scores keep the Arabic-name order: OrderByDescending is a stable sort.</summary>
    private async Task<List<DishSummaryDto>> RankAsync(Guid userId, IQueryable<DishSummaryDto> byName, CancellationToken ct) =>
        (await RankWithSignalsAsync(userId, byName, ct)).Select(r => r.Dish).ToList();

    private async Task<List<Ranked>> RankWithSignalsAsync(Guid userId, IQueryable<DishSummaryDto> byName, CancellationToken ct)
    {
        var dishes = await byName.ToListAsync(ct);
        var user = await taste.LoadAsync(userId, ct);
        var now = time.GetUtcNow().UtcDateTime;

        return dishes
            .Select(d => (Dish: d, Signals: user.For(d.Id)))
            .Select(x => new Ranked(x.Dish, x.Signals, RankingCalculator.Score(x.Signals, now, user.CooldownDays)))
            .OrderByDescending(r => r.Score)
            .ToList();
    }
}
