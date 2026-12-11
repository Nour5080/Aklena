using System.Net.Http.Json;
using System.Text.Json;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;

namespace Aklena.Infrastructure.MealDb;

public class TheMealDbClient(HttpClient http) : IMealSource
{
    public async Task<IReadOnlyList<string>> GetMealIdsByAreaAsync(string area, CancellationToken ct)
    {
        var meals = await GetMealsAsync($"filter.php?a={Uri.EscapeDataString(area)}", ct);
        return meals.Select(m => m.Id!).ToList();
    }

    public async Task<MealDto?> GetMealAsync(string id, CancellationToken ct)
    {
        var meals = await GetMealsAsync($"lookup.php?i={Uri.EscapeDataString(id)}", ct);
        if (meals.Count == 0)
            return null;

        var meal = meals[0];
        return new MealDto(
            meal.Id!,
            meal.Name!,
            meal.Country ?? "",
            NullIfBlank(meal.Instructions),
            NullIfBlank(meal.ImageUrl),
            NullIfBlank(meal.YoutubeUrl));
    }

    private async Task<List<MealDbMeal>> GetMealsAsync(string path, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync(path, ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<MealDbResponse>(ct);
            var meals = body?.Meals ?? [];
            if (meals.Any(m => string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.Name)))
                throw new JsonException("A meal has no id or name.");

            return meals;
        }
        // A timeout also arrives as a cancellation, so check that the caller did not cancel.
        catch (Exception e) when (e is HttpRequestException or JsonException
            || (e is OperationCanceledException && !ct.IsCancellationRequested))
        {
            throw new UpstreamUnavailableException("TheMealDB is not available right now. Try again later.", e);
        }
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
