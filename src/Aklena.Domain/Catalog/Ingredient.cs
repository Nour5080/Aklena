using Aklena.Domain.Common;

namespace Aklena.Domain.Catalog;

/// <summary>
/// One ingredient shared by every dish (D-46): translated once, reused everywhere.
/// It can count as a main ingredient (D-54), so "Red Onions" matches "بصل" in the fridge filter.
/// </summary>
public class Ingredient
{
    public const int MaxNameLength = 100;

    public Ingredient(string? nameAr, string? nameEn) => Rename(nameAr, nameEn);

    private Ingredient() { } // for EF Core

    public int Id { get; private set; }
    public string? NameAr { get; private set; }
    public string? NameEn { get; private set; }

    /// <summary>Basics like salt and water: counted as "at home" (D-48).</summary>
    public bool IsStaple { get; set; }

    public int? MainIngredientId { get; private set; }
    public Ingredient? MainIngredient { get; private set; }
    public string SearchText { get; private set; } = "";

    /// <summary>The id the fridge filter and the shopping list work with.</summary>
    public int MainId => MainIngredientId ?? Id;

    public void Rename(string? nameAr, string? nameEn)
    {
        var ar = CleanName(nameAr);
        var en = CleanName(nameEn);
        if (ar is null && en is null)
            throw new DomainException("An ingredient needs an Arabic or an English name.");
        if (ar?.Length > MaxNameLength || en?.Length > MaxNameLength)
            throw new DomainException($"An ingredient name can be at most {MaxNameLength} characters.");

        NameAr = ar;
        NameEn = en;
        SearchText = $"{ArabicNormalizer.Normalize(ar)} {ArabicNormalizer.Normalize(en)}".Trim();
    }

    /// <summary>Pass null to stop counting as another ingredient. One level only.</summary>
    public void CountAs(Ingredient? main)
    {
        if (main is null)
        {
            MainIngredient = null;
            MainIngredientId = null;
            return;
        }

        if (ReferenceEquals(main, this) || (Id != 0 && main.Id == Id))
            throw new DomainException("An ingredient cannot count as itself.");
        if (main.MainIngredientId is not null || main.MainIngredient is not null)
            throw new DomainException("The main ingredient already counts as another one.");

        MainIngredient = main;
        // A new main has no id yet: EF Core fills the key from the navigation when it saves.
        MainIngredientId = main.Id == 0 ? null : main.Id;
    }

    /// <summary>Trims and keeps one space between words; blank becomes null. Used to match names on import.</summary>
    public static string? CleanName(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? null
            : string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
