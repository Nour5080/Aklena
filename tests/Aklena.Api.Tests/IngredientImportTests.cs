using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class IngredientImportTests : IDisposable
{
    private readonly FakeMealSource _source = new();
    private readonly WebApplicationFactory<Program> _api;
    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];

    public IngredientImportTests(ApiFactory factory) => _api = factory.WithWebHostBuilder(builder =>
        builder.ConfigureTestServices(services => services.AddSingleton<IMealSource>(_source)));

    public void Dispose() => _api.Dispose();

    // ---- import ----

    [Fact]
    public async Task Import_SavesIngredientsInOrder()
    {
        var id = _source.Add(m => m with
        {
            Ingredients = [Item($"Rice {_tag}", "2 cups "), Item($"Onion {_tag}", "1"), Item($"Salt {_tag}", "  ")]
        });

        await ImportOkAsync();

        var rows = await RowsAsync(id);
        Assert.Equal([1, 2, 3], rows.Select(r => r.Position));
        Assert.Equal([$"Rice {_tag}", $"Onion {_tag}", $"Salt {_tag}"], rows.Select(r => r.Ingredient!.NameEn));
        Assert.Equal(["2 cups", "1", null], rows.Select(r => r.QuantityEn));
        Assert.All(rows, r => Assert.Null(r.QuantityAr));
        Assert.All(rows, r => Assert.Null(r.Ingredient!.NameAr)); // translated later by the admin
        Assert.All(rows, r => Assert.False(r.Ingredient!.IsStaple));
    }

    [Fact]
    public async Task Import_SameIngredientTwice_IsOneIngredient()
    {
        var first = _source.Add(m => m with { Ingredients = [Item($"Garlic Clove {_tag}", "4")] });
        var second = _source.Add(m => m with { Ingredients = [Item($"  garlic   clove {_tag.ToUpperInvariant()} ", "2")] });

        await ImportOkAsync();

        var a = Assert.Single(await RowsAsync(first));
        var b = Assert.Single(await RowsAsync(second));
        Assert.Equal(a.IngredientId, b.IngredientId);
        Assert.Equal(1, await CountIngredientsAsync($"Garlic Clove {_tag}"));
    }

    [Fact]
    public async Task Import_ReusesExistingIngredient_IgnoringCase()
    {
        // The admin already translated it and marked it as a staple: the import must keep that.
        var existing = new Ingredient("ملح", $"Salt {_tag}") { IsStaple = true };
        await QueryAsync(db => { db.Ingredients.Add(existing); return db.SaveChangesAsync(); });
        var id = _source.Add(m => m with { Ingredients = [Item($"SALT {_tag}", "To taste")] });

        await ImportOkAsync();

        var row = Assert.Single(await RowsAsync(id));
        Assert.Equal(existing.Id, row.IngredientId);
        Assert.Equal(("ملح", $"Salt {_tag}", true), (row.Ingredient!.NameAr, row.Ingredient.NameEn, row.Ingredient.IsStaple));
        Assert.Equal(1, await CountIngredientsAsync($"Salt {_tag}"));
    }

    [Fact]
    public async Task Import_IngredientTooLong_FailsThatMealOnly()
    {
        var good = _source.Add(m => m with { Ingredients = [Item($"Lentils {_tag}", "1 cup")] });
        var longName = _source.Add(m => m with { Ingredients = [Item(new string('x', 101), "1")] });
        var longQuantity = _source.Add(m => m with { Ingredients = [Item($"Rice {_tag}", new string('1', 101))] });

        var result = await ImportOkAsync();

        Assert.Equal((1, 2), (result.Imported, result.Failed));
        Assert.Contains(result.Errors, e => e.Contains(longName));
        Assert.Contains(result.Errors, e => e.Contains(longQuantity));
        Assert.Single(await RowsAsync(good));
        Assert.Equal(0, await CountIngredientsAsync($"Rice {_tag}")); // nothing left over from the failed meal
    }

    [Fact]
    public async Task Import_WhenAnotherImportAddsSameIngredientFirst_Returns409()
    {
        var name = $"Cumin {_tag}";
        _source.Add(m => m with { Ingredients = [Item(name, "1 tbs")] });
        // Just before this import saves, another import saves the same new ingredient.
        using var api = WithBeforeSave(api => QueryAsync(api, db =>
        {
            db.Ingredients.Add(new Ingredient(null, name));
            return db.SaveChangesAsync();
        }));

        var response = await api.CreateClientAs(Roles.Admin).PostAsJsonAsync("/api/admin/imports/themealdb", new { area = "Egypt" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1, await CountIngredientsAsync(name));
    }

    // ---- fill ingredients for dishes imported before Task 3.2 ----

    [Fact]
    public async Task FillIngredients_FillsOnlyDishesWithout()
    {
        var externalId = _source.Add(m => m with { Ingredients = [Item($"Beef {_tag}", "1lb"), Item($"Onion {_tag}", "1")] });
        var dishId = await AddImportedDishAsync(externalId);
        var adminDishId = await AddImportedDishAsync(externalId: null); // added by hand: never asked for

        var result = await FillOkAsync();

        Assert.Equal(1, result.Filled);
        var rows = await RowsByDishAsync(dishId);
        Assert.Equal([$"Beef {_tag}", $"Onion {_tag}"], rows.Select(r => r.Ingredient!.NameEn));
        Assert.Equal(["1lb", "1"], rows.Select(r => r.QuantityEn));
        Assert.Empty(await RowsByDishAsync(adminDishId));
        Assert.Equal([externalId], _source.Requested.Where(r => r == externalId));
    }

    [Fact]
    public async Task FillIngredients_SkipsDishesThatHaveThem()
    {
        // The admin already set this dish's ingredients: the source is not even asked.
        var externalId = _source.Add(m => m with { Ingredients = [Item($"Beef {_tag}", "1lb")] });
        var dishId = await AddImportedDishAsync(externalId);
        var mine = new Ingredient("فول", $"Fava Beans {_tag}");
        await QueryAsync(async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == dishId)).Ingredients
                .Add(new DishIngredient { Position = 1, Ingredient = mine, QuantityAr = "كوباية" });
            return await db.SaveChangesAsync();
        });

        var result = await FillOkAsync();

        Assert.Equal(0, result.Filled);
        var row = Assert.Single(await RowsByDishAsync(dishId));
        Assert.Equal((mine.Id, "كوباية"), (row.IngredientId, row.QuantityAr));
        Assert.DoesNotContain(externalId, _source.Requested);
    }

    [Fact]
    public async Task FillIngredients_MealGone_IsReported()
    {
        var gone = _source.AddIdWithoutMeal();
        var dishId = await AddImportedDishAsync(gone);

        var result = await FillOkAsync();

        Assert.Contains(result.Errors, e => e.Contains(gone));
        Assert.True(result.Failed >= 1);
        Assert.Empty(await RowsByDishAsync(dishId));
    }

    [Fact]
    public async Task FillIngredients_WhenUpstreamFails_Returns502()
    {
        var externalId = _source.Add(m => m with { Ingredients = [Item($"Beef {_tag}", "1lb")] });
        var dishId = await AddImportedDishAsync(externalId);
        _source.Down = true;

        var response = await FillAsync(Roles.Admin);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Single(_source.Requested); // stops at the first failure instead of waiting on every dish
        Assert.Empty(await RowsByDishAsync(dishId));
    }

    [Fact]
    public async Task FillIngredients_WhenAnotherFillSavesFirst_Returns409()
    {
        var externalId = _source.Add(m => m with { Ingredients = [Item($"Beef {_tag}", "1lb")] });
        var dishId = await AddImportedDishAsync(externalId);
        var other = new Ingredient(null, $"Lamb {_tag}");
        using var api = WithBeforeSave(api => QueryAsync(api, async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == dishId)).Ingredients.Add(new DishIngredient { Position = 1, Ingredient = other });
            return await db.SaveChangesAsync();
        }));

        var response = await api.CreateClientAs(Roles.Admin).PostAsync("/api/admin/imports/ingredients", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(other.Id, Assert.Single(await RowsByDishAsync(dishId)).IngredientId);
    }

    [Theory]
    [InlineData(Roles.User, HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task FillIngredients_NotAdmin_IsRefused(string? role, HttpStatusCode expected) =>
        Assert.Equal(expected, (await FillAsync(role)).StatusCode);

    // ---- helpers ----

    private static MealIngredientDto Item(string name, string? measure) => new(name, measure);

    private async Task<ImportResultDto> ImportOkAsync()
    {
        var response = await _api.CreateClientAs(Roles.Admin).PostAsJsonAsync("/api/admin/imports/themealdb", new { area = "Egypt" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ImportResultDto>())!;
    }

    private Task<HttpResponseMessage> FillAsync(string? role) =>
        _api.CreateClientAs(role).PostAsync("/api/admin/imports/ingredients", null);

    private async Task<FillIngredientsResultDto> FillOkAsync()
    {
        var response = await FillAsync(Roles.Admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FillIngredientsResultDto>())!;
    }

    private Task<Guid> AddImportedDishAsync(string? externalId) => QueryAsync(async db =>
    {
        var dish = new Dish
        {
            NameEn = "Old import",
            CuisineId = (await db.Cuisines.SingleAsync(c => c.MealDbArea == "Egypt")).Id,
            Source = externalId is null ? DishSource.Admin : DishSource.TheMealDb,
            ExternalId = externalId,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        return dish.Id;
    });

    private Task<List<DishIngredient>> RowsAsync(string externalId) => QueryAsync(db => db.Dishes
        .Where(d => d.ExternalId == externalId)
        .SelectMany(d => d.Ingredients)
        .Include(i => i.Ingredient)
        .OrderBy(i => i.Position)
        .ToListAsync());

    private Task<List<DishIngredient>> RowsByDishAsync(Guid dishId) => QueryAsync(db => db.DishIngredients
        .Where(i => i.DishId == dishId)
        .Include(i => i.Ingredient)
        .OrderBy(i => i.Position)
        .ToListAsync());

    private Task<int> CountIngredientsAsync(string nameEn) =>
        QueryAsync(db => db.Ingredients.CountAsync(i => i.NameEn == nameEn));

    private Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query) => QueryAsync(_api, query);

    private static async Task<T> QueryAsync<T>(WebApplicationFactory<Program> api, Func<AppDbContext, Task<T>> query)
    {
        using var scope = api.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>The API, with <paramref name="action"/> run once just before its next save: a request racing this one.</summary>
    private WebApplicationFactory<Program> WithBeforeSave(Func<WebApplicationFactory<Program>, Task> action)
    {
        WebApplicationFactory<Program>? api = null;
        var interceptor = new BeforeSave(() => action(api!));
        api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(interceptor))));
        return api;
    }

    private sealed class BeforeSave(Func<Task> action) : SaveChangesInterceptor
    {
        private Func<Task>? _action = action;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            // Once only: the racing save itself goes through this interceptor too.
            if (Interlocked.Exchange(ref _action, null) is { } run)
                await run();
            return result;
        }
    }
}
