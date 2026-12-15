using System.Linq.Expressions;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>The admin's ingredient list (translate, staples, "counts as") and each dish's ingredient list.</summary>
public class IngredientAdminService(IAppDbContext db)
{
    private Expression<Func<Ingredient, AdminIngredientDto>> ToDto => i => new AdminIngredientDto(
        i.Id,
        i.NameAr,
        i.NameEn,
        i.IsStaple,
        i.MainIngredientId,
        i.MainIngredient == null ? null : i.MainIngredient.NameAr ?? i.MainIngredient.NameEn,
        db.DishIngredients.Count(d => d.IngredientId == i.Id));

    public Task<PagedResult<AdminIngredientDto>> ListAsync(
        bool untranslated, string? search, int page, int pageSize, CancellationToken ct)
    {
        var ingredients = db.Ingredients.AsQueryable();
        if (untranslated)
            ingredients = ingredients.Where(i => i.NameAr == null);

        var text = ArabicNormalizer.Normalize(search);
        if (text.Length > 0)
            ingredients = ingredients.Where(i => i.SearchText.Contains(text));

        return ingredients
            .OrderBy(i => i.NameAr != null) // untranslated first
            .ThenByDescending(i => db.DishIngredients.Count(d => d.IngredientId == i.Id)) // then the most used
            .ThenBy(i => i.NameEn).ThenBy(i => i.Id)
            .Select(ToDto)
            .ToPagedResultAsync(page, pageSize, ct);
    }

    public async Task<AdminIngredientDto> GetAsync(int id, CancellationToken ct) =>
        await db.Ingredients.Where(i => i.Id == id).Select(ToDto).SingleOrDefaultAsync(ct)
        ?? throw IngredientNotFound();

    public async Task<AdminIngredientDto> CreateAsync(UpsertIngredientRequest request, CancellationToken ct)
    {
        var ingredient = new Ingredient(request.NameAr, request.NameEn) { IsStaple = request.IsStaple };
        await ApplyAsync(ingredient, request, ct);
        db.Ingredients.Add(ingredient);
        await SaveAsync(ingredient, ct);
        return await GetAsync(ingredient.Id, ct);
    }

    public async Task UpdateAsync(int id, UpsertIngredientRequest request, CancellationToken ct)
    {
        var ingredient = await db.Ingredients.SingleOrDefaultAsync(i => i.Id == id, ct) ?? throw IngredientNotFound();
        ingredient.Rename(request.NameAr, request.NameEn);
        ingredient.IsStaple = request.IsStaple;
        await ApplyAsync(ingredient, request, ct);
        await SaveAsync(ingredient, ct);
    }

    /// <summary>
    /// Fills names, staples and "counts as" from the known list (D-66), only for ingredients nobody edited yet.
    /// Two at once can create the same main ingredient: the second repeats and finds it.
    /// </summary>
    public Task<FillKnownResultDto> FillKnownAsync(CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var names = KnownIngredients.All.Select(k => k.NameEn).ToList();
        // The database compares without case, so the dictionary does too.
        var stored = await db.Ingredients
            .Where(i => i.NameEn != null && names.Contains(i.NameEn))
            .ToDictionaryAsync(i => i.NameEn!, StringComparer.OrdinalIgnoreCase, ct);
        var mainIds = await db.Ingredients
            .Where(i => i.MainIngredientId != null)
            .Select(i => i.MainIngredientId!.Value)
            .ToHashSetAsync(ct);
        var known = KnownIngredients.All.ToDictionary(k => k.NameEn);
        var untouched = KnownIngredients.All
            .Where(k => stored.TryGetValue(k.NameEn, out var i) && i is { NameAr: null, IsStaple: false, MainIngredientId: null })
            .ToList();

        var created = 0;
        foreach (var item in untouched)
        {
            var ingredient = stored[item.NameEn];
            ingredient.Rename(item.NameAr, ingredient.NameEn);
            ingredient.IsStaple = item.IsStaple;

            // One level only (D-54): skip the link when others already count as this one, or its main counts as another.
            if (item.MainEn is null || mainIds.Contains(ingredient.Id))
                continue;
            if (!stored.TryGetValue(item.MainEn, out var main))
            {
                var missing = known[item.MainEn];
                main = new Ingredient(missing.NameAr, missing.NameEn) { IsStaple = missing.IsStaple };
                db.Ingredients.Add(main);
                stored[item.MainEn] = main;
                created++;
            }
            if (main.MainIngredientId is null)
                ingredient.CountAs(main);
        }

        await db.SaveChangesAsync(ct);
        var untranslated = await db.Ingredients.CountAsync(i => i.NameAr == null, ct);
        return new FillKnownResultDto(untouched.Count + created, untranslated);
    });

    public async Task<IReadOnlyList<AdminDishIngredientDto>> GetDishIngredientsAsync(Guid dishId, CancellationToken ct)
    {
        await EnsureDishExistsAsync(dishId, ct);
        return await db.DishIngredients
            .Where(i => i.DishId == dishId)
            .OrderBy(i => i.Position)
            .Select(i => new AdminDishIngredientDto(
                i.Position, i.IngredientId, i.Ingredient!.NameAr, i.Ingredient.NameEn, i.QuantityEn, i.QuantityAr))
            .ToListAsync(ct);
    }

    public async Task SetDishIngredientsAsync(Guid dishId, SetDishIngredientsRequest request, CancellationToken ct)
    {
        await EnsureDishExistsAsync(dishId, ct);

        var ids = request.Items.Select(i => i.IngredientId).Distinct().ToList();
        if (await db.Ingredients.CountAsync(i => ids.Contains(i.Id), ct) != ids.Count)
            throw new DomainException("Unknown ingredient.");

        // Update rows in place by position: deleting and re-adding the same key in one save
        // would make EF Core track two rows with one key.
        var rows = await db.DishIngredients.Where(i => i.DishId == dishId).ToDictionaryAsync(i => i.Position, ct);
        for (var index = 0; index < request.Items.Count; index++)
        {
            var item = request.Items[index];
            var position = index + 1;
            if (!rows.Remove(position, out var row))
            {
                row = new DishIngredient { DishId = dishId, Position = position };
                db.DishIngredients.Add(row);
            }

            row.IngredientId = item.IngredientId;
            row.QuantityEn = Ingredient.CleanName(item.QuantityEn);
            row.QuantityAr = Ingredient.CleanName(item.QuantityAr);
        }

        db.DishIngredients.RemoveRange(rows.Values); // positions past the new end
        await db.SaveChangesAsync(ct);
    }

    // "Counts as" (D-54), one level only. The entity checks the main's side; the other side needs the database.
    private async Task ApplyAsync(Ingredient ingredient, UpsertIngredientRequest request, CancellationToken ct)
    {
        if (request.MainIngredientId is not { } mainId)
        {
            ingredient.CountAs(null);
            return;
        }

        var main = await db.Ingredients.SingleOrDefaultAsync(i => i.Id == mainId, ct)
            ?? throw new DomainException("Unknown main ingredient.");
        if (ingredient.Id != 0 && await db.Ingredients.AnyAsync(i => i.MainIngredientId == ingredient.Id, ct))
            throw new DomainException("Other ingredients count as this one, so it cannot count as another.");

        ingredient.CountAs(main);
    }

    private async Task SaveAsync(Ingredient ingredient, CancellationToken ct)
    {
        if (await NameTakenAsync(ingredient, ct))
            throw NameTaken();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        // Another request took the name between the check and the save.
        catch (DbUpdateException)
        {
            if (!await NameTakenAsync(ingredient, ct))
                throw; // a different database problem: stays a 500
            throw NameTaken();
        }
    }

    // The database compares without case, so "SALT" is taken by "Salt".
    private Task<bool> NameTakenAsync(Ingredient ingredient, CancellationToken ct) =>
        ingredient.NameEn is { } nameEn
            ? db.Ingredients.AnyAsync(i => i.Id != ingredient.Id && i.NameEn == nameEn, ct)
            : Task.FromResult(false);

    private async Task EnsureDishExistsAsync(Guid dishId, CancellationToken ct)
    {
        if (!await db.Dishes.AnyAsync(d => d.Id == dishId, ct))
            throw new NotFoundException("Dish not found.");
    }

    private static NotFoundException IngredientNotFound() => new("Ingredient not found.");

    private static ConflictException NameTaken() => new("Another ingredient already has this English name.");
}
