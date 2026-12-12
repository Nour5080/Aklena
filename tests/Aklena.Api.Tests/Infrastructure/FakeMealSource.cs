using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Stands in for TheMealDB. Each test class gets its own, so it only knows that test's meals.</summary>
public class FakeMealSource : IMealSource
{
    private readonly Dictionary<string, MealDto?> _meals = [];

    public Exception? ListError { get; set; }
    public HashSet<string> BrokenIds { get; } = [];

    /// <summary>Every meal lookup fails, as when TheMealDB is down.</summary>
    public bool Down { get; set; }

    /// <summary>Ids asked for with GetMealAsync, in order.</summary>
    public List<string> Requested { get; } = [];

    /// <summary>Runs before a meal is returned, to simulate something happening at the same time.</summary>
    public Func<string, Task>? WhileReading { get; set; }

    public string Add(Func<MealDto, MealDto>? change = null)
    {
        var meal = new MealDto(Guid.NewGuid().ToString("N"), "Meal", "Egypt", null, null, null, []);
        _meals[meal.Id] = change is null ? meal : change(meal);
        return meal.Id;
    }

    public string AddIdWithoutMeal()
    {
        var id = Guid.NewGuid().ToString("N");
        _meals[id] = null;
        return id;
    }

    public Task<IReadOnlyList<string>> GetMealIdsByAreaAsync(string area, CancellationToken ct) =>
        ListError is null
            ? Task.FromResult<IReadOnlyList<string>>(_meals.Keys.ToList())
            : Task.FromException<IReadOnlyList<string>>(ListError);

    public async Task<MealDto?> GetMealAsync(string id, CancellationToken ct)
    {
        Requested.Add(id);
        if (WhileReading is not null)
            await WhileReading(id);
        if (Down || BrokenIds.Contains(id))
            throw new UpstreamUnavailableException("TheMealDB is down.");
        return _meals.GetValueOrDefault(id); // unknown id (another test's dish): not found
    }
}
