namespace Aklena.Domain.Catalog;

/// <summary>How much of a dish you can make with what you have (FR-15, D-48, D-54).</summary>
public static class FridgeMatch
{
    /// <summary>
    /// Percent (rounded down) of the dish's non-staple ingredients found in <paramref name="have"/>.
    /// Pass each ingredient's main id (<see cref="Ingredient.MainId"/>). Null when nothing but staples is left.
    /// </summary>
    public static int? Percent(IEnumerable<(int MainId, bool IsStaple)> dishIngredients, IReadOnlySet<int> have)
    {
        var needed = dishIngredients.Where(i => !i.IsStaple).Select(i => i.MainId).ToHashSet();
        if (needed.Count == 0)
            return null;

        var available = needed.Count(have.Contains);
        return available * 100 / needed.Count;
    }
}
