using Aklena.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Catalog;

/// <summary>Reads the ids a browser saved as "what I have" (D-49).</summary>
internal static class FridgeIds
{
    /// <summary>
    /// Each id as its main ingredient (D-67): "Red Onions", saved before the admin made it count as "Onion",
    /// means "Onion" now. Ids that no longer exist are dropped.
    /// </summary>
    public static async Task<IReadOnlySet<int>> ToMainIdsAsync(IAppDbContext db, IReadOnlySet<int> have, CancellationToken ct)
    {
        if (have.Count == 0)
            return have;

        var ids = have.ToList(); // EF Core translates List.Contains, not a set's
        return await db.Ingredients
            .Where(i => ids.Contains(i.Id))
            .Select(i => i.MainIngredientId ?? i.Id)
            .ToHashSetAsync(ct);
    }
}
