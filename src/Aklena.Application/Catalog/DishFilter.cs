using Aklena.Domain.Catalog;
using Aklena.Domain.Common;

namespace Aklena.Application.Catalog;

/// <summary>Filters for the dish list and "pick for me" (FR-08, FR-15, FR-16).</summary>
/// <param name="MaxMinutes">Only dishes with a known prep time up to this (D-50).</param>
/// <param name="Meal">Only dishes for this meal; a dish with no meal set is left out (D-87).</param>
/// <param name="Have">Main ingredient ids the user has; empty = no fridge filter (D-49).</param>
public record DishFilter(
    Region? Region = null,
    int? CuisineId = null,
    string? Search = null,
    int? MaxMinutes = null,
    Effort? Effort = null,
    IReadOnlySet<int>? Have = null,
    MealTimes? Meal = null)
{
    public const int MaxHave = 50;

    public IReadOnlySet<int> HaveIds => Have ?? new HashSet<int>();

    /// <summary>Reads "1,2,3" from the address. Throws DomainException (400) on a bad id or more than 50.</summary>
    public static IReadOnlySet<int> ParseIds(string? ids)
    {
        var result = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(ids))
            return result;

        foreach (var part in ids.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(part, out var id) || id <= 0)
                throw new DomainException($"'{part}' is not an ingredient id.");
            result.Add(id);
        }

        if (result.Count > MaxHave)
            throw new DomainException($"At most {MaxHave} ingredients.");
        return result;
    }
}
