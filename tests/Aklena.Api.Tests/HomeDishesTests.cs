using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Common;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>
/// Our own recipes and the button that adds them (D-70). They have fixed keys and real ingredient names,
/// so each test starts and ends by removing them.
/// </summary>
[Collection(ApiCollection.Name)]
public class HomeDishesTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/admin/imports/home-dishes";
    private const string Koronb = "home-mahshi-cabbage";
    private const string Fajitas = "home-chicken-fajitas"; // from another country, with a video

    private static readonly List<string> Keys = HomeDishes.All.Select(d => d.Key).ToList();

    private readonly HttpClient _admin = factory.CreateClientAs(Roles.Admin);

    public Task InitializeAsync() => factory.QueryAsync(async db =>
    {
        await db.Dishes.Where(d => Keys.Contains(d.ExternalId!)).ExecuteDeleteAsync();
        var names = KnownIngredients.All.Select(k => k.NameEn).ToList();
        var mine = db.Ingredients.Where(i => names.Contains(i.NameEn!));
        await db.Ingredients
            .Where(i => mine.Any(m => m.Id == i.MainIngredientId || m.Id == i.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.MainIngredientId, (int?)null));
        return await mine.ExecuteDeleteAsync();
    });

    public Task DisposeAsync() => InitializeAsync();

    // ---- the list ----

    [Fact]
    public void List_FitsTheDatabase()
    {
        Assert.Equal(Keys.Count, Keys.Distinct().Count());
        Assert.All(HomeDishes.All, d =>
        {
            Assert.StartsWith("home-", d.Key);
            Assert.InRange(d.Key.Length, 6, 50);
            Assert.InRange(d.NameAr.Length, 2, Dish.MaxNameLength);
            Assert.InRange(d.NameEn.Length, 2, Dish.MaxNameLength);
            Assert.InRange(d.PrepMinutes, 5, 300);
            Assert.NotEmpty(d.Steps);
            Assert.NotEqual(MealTimes.None, d.Meals);
            Assert.All(d.Steps, s => Assert.DoesNotContain('\n', s));
            Assert.True(d.VideoUrl is null || VideoUrl.IsValid(d.VideoUrl), d.Key);
        });
    }

    [Fact]
    public void List_IngredientsAreKnownAndNotRepeated()
    {
        var known = KnownIngredients.All.Select(k => k.NameEn).ToHashSet();

        Assert.All(HomeDishes.All, d =>
        {
            Assert.All(d.Ingredients, i =>
            {
                Assert.Contains(i.NameEn, known);
                Assert.InRange(i.QuantityAr.Length, 1, DishIngredient.MaxQuantityLength);
            });
            Assert.Equal(d.Ingredients.Length, d.Ingredients.Select(i => i.NameEn).Distinct().Count());
        });
    }

    [Fact]
    public void Photos_AreOfOurDishes_OpenLicensedAndCredited()
    {
        Assert.All(HomeDishPhotos.ByDish.Keys, key => Assert.Contains(key, Keys));
        Assert.All(HomeDishPhotos.ByDish, p =>
        {
            Assert.InRange(p.Value.Url.Length, 1, Dish.MaxUrlLength);
            Assert.All([p.Value.Url, p.Value.SourceUrl, p.Value.LicenseUrl], url => Assert.StartsWith("https://", url));
            Assert.NotEmpty(p.Value.Creator);
            Assert.Matches(@"^(CC BY(-SA)? \d\.\d|CC0 1\.0|Public domain)$", p.Value.License); // never NC or ND
        });
        Assert.Equal(HomeDishPhotos.ByDish.Count, HomeDishPhotos.ByDish.Values.Select(p => p.Url).Distinct().Count());
    }

    // ---- the button ----

    [Fact]
    public async Task Add_CreatesPendingDishesWithArabicIngredients()
    {
        var result = await AddOkAsync();

        Assert.Equal((HomeDishes.All.Count, 0), (result.Added, result.AlreadyThere));
        var expected = HomeDishes.All.Single(d => d.Key == Koronb);
        var dish = await GetAsync(Koronb);
        Assert.Equal((DishStatus.PendingReview, DishSource.Admin), (dish.Status, dish.Source));
        Assert.Equal((expected.NameAr, expected.NameEn, expected.DescriptionAr), (dish.NameAr, dish.NameEn, dish.DescriptionAr));
        Assert.Equal((expected.PrepMinutes, expected.Effort, expected.Meals), (dish.PrepMinutes, dish.Effort, dish.Meals));
        Assert.Equal("Egypt", dish.Cuisine!.NameEn);
        Assert.Equal(expected.Steps, dish.InstructionsAr!.Split('\n'));
        Assert.Contains("محشي", dish.SearchText);
        Assert.Equal(HomeDishPhotos.ByDish[Koronb].Url, dish.ImageUrl);
        var rows = dish.Ingredients.OrderBy(i => i.Position).ToList();
        Assert.Equal(expected.Ingredients, rows.Select(r => (r.Ingredient!.NameEn!, r.QuantityAr!)));
        Assert.All(rows, r => Assert.NotNull(r.Ingredient!.NameAr));
        Assert.True(rows.Single(r => r.Ingredient!.NameEn == "Salt").Ingredient!.IsStaple);
    }

    [Fact]
    public async Task Add_KeepsTheCountryAndTheVideo()
    {
        await AddOkAsync();

        var expected = HomeDishes.All.Single(d => d.Key == Fajitas);
        var dish = await GetAsync(Fajitas);
        Assert.Equal("Mexico", dish.Cuisine!.NameEn);
        Assert.NotNull(expected.VideoUrl);
        Assert.Equal(expected.VideoUrl, dish.VideoUrl);
        Assert.Null((await GetAsync(Koronb)).VideoUrl);
    }

    [Fact]
    public async Task Add_UsesStoredIngredients()
    {
        var id = await factory.QueryAsync(async db =>
        {
            var cabbage = new Ingredient("كرنب بتاعي", "cabbage"); // the admin's own name, and another case
            db.Ingredients.Add(cabbage);
            await db.SaveChangesAsync();
            return cabbage.Id;
        });

        await AddOkAsync();

        var row = (await GetAsync(Koronb)).Ingredients.Single(i => i.Position == 1);
        Assert.Equal((id, "كرنب بتاعي"), (row.IngredientId, row.Ingredient!.NameAr));
    }

    [Fact]
    public async Task Add_Twice_KeepsEditedAndRejectedDishes()
    {
        await AddOkAsync();
        await factory.QueryAsync(async db =>
        {
            var dish = await db.Dishes.SingleAsync(d => d.ExternalId == Koronb);
            dish.NameAr = "كرنب أمي";
            dish.Reject();
            return await db.SaveChangesAsync();
        });

        var second = await AddOkAsync();

        Assert.Equal((0, HomeDishes.All.Count), (second.Added, second.AlreadyThere));
        var after = await GetAsync(Koronb);
        Assert.Equal(("كرنب أمي", DishStatus.Rejected), (after.NameAr, after.Status));
    }

    [Fact]
    public async Task Add_FillsMissingPhotosOnly()
    {
        await AddOkAsync();
        var other = HomeDishPhotos.ByDish.Keys.First(k => k != Koronb);
        await SetPhotoAsync(Koronb, null);
        await SetPhotoAsync(other, "https://img.test/mine.jpg");

        var second = await AddOkAsync();

        Assert.Equal((0, 1), (second.Added, second.PhotosFilled));
        Assert.Equal(HomeDishPhotos.ByDish[Koronb].Url, (await GetAsync(Koronb)).ImageUrl);
        Assert.Equal("https://img.test/mine.jpg", (await GetAsync(other)).ImageUrl);
    }

    [Fact]
    public async Task DishPage_CreditsOurPhotoOnly()
    {
        await AddOkAsync();
        var id = (await GetAsync(Koronb)).Id;
        Assert.Equal(HttpStatusCode.NoContent, (await _admin.PostAsync($"/api/admin/dishes/{id}/publish", null)).StatusCode);
        var visitor = factory.CreateClient();

        var withOurs = await visitor.GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{id}");
        await SetPhotoAsync(Koronb, "https://img.test/mine.jpg");
        var withMine = await visitor.GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{id}");

        var photo = HomeDishPhotos.ByDish[Koronb];
        Assert.Equal(new PhotoCreditDto(photo.Creator, photo.SourceUrl, photo.License, photo.LicenseUrl), withOurs!.PhotoCredit);
        Assert.Null(withMine!.PhotoCredit);
    }

    [Fact]
    public async Task Add_TwiceAtOnce_AddsEachDishOnce()
    {
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ => first ??= await _admin.PostAsync(Url, null));

        var second = await api.SameCaller(_admin).PostAsync(Url, null);

        Assert.Equal(HttpStatusCode.OK, first!.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(Keys.Count, await factory.QueryAsync(db => db.Dishes.CountAsync(d => Keys.Contains(d.ExternalId!))));
    }

    [Theory]
    [InlineData(Roles.User, HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task Add_NotAdmin_IsRefused(string? role, HttpStatusCode expected) =>
        Assert.Equal(expected, (await factory.CreateClientAs(role).PostAsync(Url, null)).StatusCode);

    private async Task<AddHomeDishesResultDto> AddOkAsync()
    {
        var response = await _admin.PostAsync(Url, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AddHomeDishesResultDto>())!;
    }

    [Fact] // The service saves them as they are, so a photo from a new host must fail here (D-100).
    public void HomeDishPhotos_AreAllOnAllowedHosts() =>
        Assert.All(HomeDishPhotos.ByDish.Values, photo => Assert.True(PhotoUrl.IsValid(photo.Url), photo.Url));

    private Task SetPhotoAsync(string key, string? url) => factory.QueryAsync(async db =>
    {
        (await db.Dishes.SingleAsync(d => d.ExternalId == key)).ImageUrl = url;
        return await db.SaveChangesAsync();
    });

    private Task<Dish> GetAsync(string key) => factory.QueryAsync(db => db.Dishes
        .Include(d => d.Cuisine)
        .Include(d => d.Ingredients).ThenInclude(i => i.Ingredient)
        .SingleAsync(d => d.ExternalId == key));
}
