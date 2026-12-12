using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Abstractions;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class ImportTests : IDisposable
{
    private readonly FakeMealSource _source = new();
    private readonly WebApplicationFactory<Program> _api;

    public ImportTests(ApiFactory factory) => _api = factory.WithWebHostBuilder(builder =>
        builder.ConfigureTestServices(services => services.AddSingleton<IMealSource>(_source)));

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Import_CreatesPendingDishes()
    {
        var id = _source.Add(m => m with
        {
            Name = "Koshari",
            Instructions = "Cook the lentils.",
            ImageUrl = "https://img.test/1.jpg",
            YoutubeUrl = "https://www.youtube.com/watch?v=abc"
        });

        var result = await ImportOkAsync();

        Assert.Equal((1, 0, 0), (result.Imported, result.Skipped, result.Failed));
        var dish = Assert.Single(await DishesAsync(id));
        Assert.Equal("Koshari", dish.NameEn);
        Assert.Null(dish.NameAr);
        Assert.Equal("Cook the lentils.", dish.InstructionsEn);
        Assert.Equal("https://img.test/1.jpg", dish.ImageUrl);
        Assert.Equal("https://www.youtube.com/watch?v=abc", dish.VideoUrl);
        Assert.Equal(DishStatus.PendingReview, dish.Status);
        Assert.Equal(DishSource.TheMealDb, dish.Source);
        Assert.Equal("koshari", dish.SearchText);
        Assert.InRange(dish.CreatedAtUtc, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
        Assert.Equal("Egypt", await CuisineAreaAsync(dish.CuisineId));
    }

    [Fact]
    public async Task Import_SameAreaTwice_SkipsExisting()
    {
        var first = _source.Add();
        await ImportOkAsync();
        var second = _source.Add();

        var result = await ImportOkAsync();

        Assert.Equal((1, 1, 0), (result.Imported, result.Skipped, result.Failed));
        Assert.Single(await DishesAsync(first));
        Assert.Single(await DishesAsync(second));
    }

    [Fact]
    public async Task Import_WhenUpstreamFails_Returns502()
    {
        var id = _source.Add();
        _source.ListError = new UpstreamUnavailableException("TheMealDB is down.");

        var response = await ImportAsync(Roles.Admin, "Egypt");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Empty(await DishesAsync(id));
    }

    [Fact]
    public async Task Import_OneMealFails_ImportsTheRest()
    {
        var good = _source.Add();
        var broken = _source.Add();
        _source.BrokenIds.Add(broken);
        var missing = _source.AddIdWithoutMeal();
        var tooLong = _source.Add(m => m with { Name = new string('x', 201) });

        var result = await ImportOkAsync();

        Assert.Equal((1, 0, 3), (result.Imported, result.Skipped, result.Failed));
        Assert.Equal(3, result.Errors.Count);
        Assert.Contains(result.Errors, e => e.Contains(broken));
        Assert.Contains(result.Errors, e => e.Contains(missing));
        Assert.Contains(result.Errors, e => e.Contains(tooLong));
        Assert.Single(await DishesAsync(good));
    }

    [Fact]
    public async Task Import_WhenAnotherImportSavesFirst_Returns409()
    {
        var id = _source.Add();
        // While this import is still reading meals, another import of the same area saves the meal.
        _source.WhileReading = SaveDishFromOtherImportAsync;

        var response = await ImportAsync(Roles.Admin, "Egypt");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Single(await DishesAsync(id));
    }

    [Theory]
    [InlineData("https://evil.com/video", "http://img.test/not-https.jpg")]
    [InlineData("javascript:alert(1)", "javascript:alert(1)")]
    public async Task Import_UnsafeLinks_AreDropped(string video, string image)
    {
        var id = _source.Add(m => m with { YoutubeUrl = video, ImageUrl = image });

        await ImportOkAsync();

        var dish = Assert.Single(await DishesAsync(id));
        Assert.Null(dish.VideoUrl);
        Assert.Null(dish.ImageUrl);
    }

    [Theory]
    [InlineData("Atlantis")]
    [InlineData("")]
    public async Task Import_UnknownArea_Returns400(string area) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportAsync(Roles.Admin, area)).StatusCode);

    [Fact]
    public async Task Import_AsUser_Returns403() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await ImportAsync(Roles.User, "Egypt")).StatusCode);

    [Fact]
    public async Task Import_Anonymous_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await ImportAsync(null, "Egypt")).StatusCode);

    private Task<HttpResponseMessage> ImportAsync(string? role, string area) =>
        _api.CreateClientAs(role).PostAsJsonAsync("/api/admin/imports/themealdb", new { area });

    private async Task<ImportResultDto> ImportOkAsync()
    {
        var response = await ImportAsync(Roles.Admin, "Egypt");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ImportResultDto>())!;
    }

    private async Task<List<Dish>> DishesAsync(string externalId)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Dishes.Where(d => d.ExternalId == externalId).ToListAsync();
    }

    private async Task SaveDishFromOtherImportAsync(string externalId)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Dishes.Add(new Dish
        {
            NameEn = "Meal", CuisineId = 52, ExternalId = externalId, CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private async Task<string?> CuisineAreaAsync(int cuisineId)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Cuisines.SingleAsync(c => c.Id == cuisineId)).MealDbArea;
    }

    private class FakeMealSource : IMealSource
    {
        private readonly Dictionary<string, MealDto?> _meals = [];

        public Exception? ListError { get; set; }
        public HashSet<string> BrokenIds { get; } = [];

        /// <summary>Runs before a meal is returned, to simulate something happening at the same time.</summary>
        public Func<string, Task>? WhileReading { get; set; }

        public string Add(Func<MealDto, MealDto>? change = null)
        {
            var meal = new MealDto(Guid.NewGuid().ToString("N"), "Meal", "Egypt", null, null, null);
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
            if (WhileReading is not null)
                await WhileReading(id);
            if (BrokenIds.Contains(id))
                throw new UpstreamUnavailableException("TheMealDB is down.");
            return _meals[id];
        }
    }
}
