using Aklena.Application.Catalog.Dtos;

namespace Aklena.Application.Abstractions;

/// <summary>An external catalog of meals. Throws UpstreamUnavailableException when it cannot answer.</summary>
public interface IMealSource
{
    /// <param name="area">The country name, for example "Egypt" (D-34).</param>
    Task<IReadOnlyList<string>> GetMealIdsByAreaAsync(string area, CancellationToken ct);

    /// <returns>The meal, or null if the source does not have it.</returns>
    Task<MealDto?> GetMealAsync(string id, CancellationToken ct);
}
