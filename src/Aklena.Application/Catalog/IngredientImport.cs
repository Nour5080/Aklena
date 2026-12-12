using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>
/// Turns a source meal's ingredient lines into dish rows (D-46, D-47). An ingredient is found by its
/// English name, ignoring case and extra spaces, so the admin's translation and staple mark are kept;
/// a new name becomes a new untranslated ingredient. One instance per import.
/// </summary>
internal sealed class IngredientImport(IAppDbContext db)
{
    private readonly Dictionary<string, Ingredient> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _created = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Loads, in one query, the stored ingredients these meals use.</summary>
    public async Task LoadAsync(IEnumerable<MealDto> meals, CancellationToken ct)
    {
        var names = meals
            .SelectMany(m => m.Ingredients)
            .Select(i => Ingredient.CleanName(i.Name))
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Count == 0)
            return;

        // The database compares without case, so "SALT" finds "Salt".
        var stored = await db.Ingredients.Where(i => i.NameEn != null && names.Contains(i.NameEn)).ToListAsync(ct);
        foreach (var ingredient in stored)
            _byName.TryAdd(ingredient.NameEn!, ingredient);
    }

    /// <summary>Throws DomainException, before creating anything, when a line does not fit.</summary>
    public List<DishIngredient> ToRows(IReadOnlyList<MealIngredientDto> lines)
    {
        var cleaned = lines
            .Select(l => (Name: Ingredient.CleanName(l.Name), Measure: Ingredient.CleanName(l.Measure)))
            .Where(l => l.Name is not null)
            .ToList();
        if (cleaned.Any(l => l.Name!.Length > Ingredient.MaxNameLength))
            throw new DomainException("an ingredient name is too long.");
        if (cleaned.Any(l => l.Measure?.Length > DishIngredient.MaxQuantityLength))
            throw new DomainException("an ingredient quantity is too long.");

        return cleaned
            .Select((line, index) => new DishIngredient
            {
                Position = index + 1,
                Ingredient = Find(line.Name!),
                QuantityEn = line.Measure
            })
            .ToList();
    }

    /// <summary>After a failed save: did someone else store one of the names this import created?</summary>
    public Task<bool> AnyCreatedNameStoredAsync(CancellationToken ct)
    {
        var names = _created.ToList();
        return names.Count == 0
            ? Task.FromResult(false)
            : db.Ingredients.AnyAsync(i => i.NameEn != null && names.Contains(i.NameEn), ct);
    }

    private Ingredient Find(string name)
    {
        if (_byName.TryGetValue(name, out var ingredient))
            return ingredient;

        // Saved with the dish that uses it (EF Core follows the navigation).
        ingredient = new Ingredient(null, name);
        _byName[name] = ingredient;
        _created.Add(name);
        return ingredient;
    }
}
