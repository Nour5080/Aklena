using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog;
using Aklena.Application.Catalog.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>
/// The known ingredient list and the button that applies it (D-66). The list has real names such as "Garlic",
/// so each test starts by removing them; other test classes use tagged names.
/// </summary>
[Collection(ApiCollection.Name)]
public class KnownIngredientsTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/admin/ingredients/known";

    private readonly HttpClient _admin = factory.CreateClientAs(Roles.Admin);
    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];

    public Task InitializeAsync() => factory.QueryAsync(async db =>
    {
        var names = KnownIngredients.All.Select(k => k.NameEn).ToList();
        var mine = db.Ingredients.Where(i => names.Contains(i.NameEn!));
        await db.Ingredients
            .Where(i => mine.Any(m => m.Id == i.MainIngredientId || m.Id == i.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(i => i.MainIngredientId, (int?)null));
        return await mine.ExecuteDeleteAsync();
    });

    public Task DisposeAsync() => Task.CompletedTask;

    // ---- the list ----

    [Fact]
    public void KnownList_NamesAreUniqueAndArabic()
    {
        Assert.Empty(KnownIngredients.All
            .GroupBy(k => k.NameEn, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key));
        Assert.All(KnownIngredients.All, k =>
        {
            Assert.Contains(k.NameAr, c => c is >= 'ء' and <= 'ي');
            // The entity accepts and keeps both names exactly as written.
            var ingredient = new Ingredient(k.NameAr, k.NameEn);
            Assert.Equal((k.NameAr, k.NameEn), (ingredient.NameAr, ingredient.NameEn));
        });
    }

    [Fact]
    public void KnownList_MainsAreInTheListAndCountAsNothing()
    {
        var mains = KnownIngredients.All.Where(k => k.MainEn is null).Select(k => k.NameEn).ToHashSet();

        Assert.All(KnownIngredients.All.Where(k => k.MainEn is not null), k => Assert.Contains(k.MainEn!, mains));
    }

    // ---- the button ----

    [Fact]
    public async Task FillKnown_FillsUntouched()
    {
        var onion = await AddAsync(null, "Onion");
        var redOnions = await AddAsync(null, "Red Onions");
        var salt = await AddAsync(null, "Salt");

        var result = await FillAsync();

        Assert.Equal(3, result.Filled);
        Assert.Equal(("بصل", false, null), await GetAsync(onion));
        Assert.Equal(("بصل أحمر", false, onion), await GetAsync(redOnions));
        Assert.Equal(("ملح", true, null), await GetAsync(salt));
    }

    [Fact]
    public async Task FillKnown_SaysHowManyAreStillUntranslated()
    {
        await AddAsync(null, $"Unknown {_tag}");
        await AddAsync(null, "Onion");

        var result = await FillAsync();

        Assert.Equal(await factory.QueryAsync(db => db.Ingredients.CountAsync(i => i.NameAr == null)), result.Untranslated);
    }

    [Fact]
    public async Task FillKnown_IgnoresCase()
    {
        var onion = await AddAsync(null, "ONION");

        await FillAsync();

        Assert.Equal(("بصل", false, null), await GetAsync(onion));
    }

    [Fact]
    public async Task FillKnown_KeepsAdminEdits()
    {
        var other = await AddAsync(null, $"Other {_tag}");
        var translated = await AddAsync("بصل بلدي", "Onion");
        var staple = await AddAsync(null, "Garlic", staple: true);
        var counted = await AddAsync(null, "Tomato", mainId: other);

        var result = await FillAsync();

        Assert.Equal(0, result.Filled);
        Assert.Equal(("بصل بلدي", false, null), await GetAsync(translated));
        Assert.Equal((null, true, null), await GetAsync(staple));
        Assert.Equal((null, false, other), await GetAsync(counted));
    }

    [Fact]
    public async Task FillKnown_CreatesMissingMain()
    {
        var clove = await AddAsync(null, "Garlic Clove");
        var minced = await AddAsync(null, "Minced Garlic");

        await FillAsync();

        var garlic = await factory.QueryAsync(db => db.Ingredients.SingleAsync(i => i.NameEn == "Garlic"));
        Assert.Equal(("ثوم", false, null), await GetAsync(garlic.Id));
        Assert.Equal(garlic.Id, (await GetAsync(clove)).MainId);
        Assert.Equal(garlic.Id, (await GetAsync(minced)).MainId);
    }

    [Fact]
    public async Task FillKnown_MainCountsAsAnother_SkipsTheLink()
    {
        var other = await AddAsync("حاجة", $"Other {_tag}");
        await AddAsync("ثوم", "Garlic", mainId: other);
        var clove = await AddAsync(null, "Garlic Clove");

        await FillAsync();

        var (nameAr, _, mainId) = await GetAsync(clove);
        Assert.Equal("فص ثوم", nameAr);
        Assert.Null(mainId);
    }

    [Fact]
    public async Task FillKnown_OthersCountAsIt_SkipsTheLink()
    {
        await AddAsync(null, "Garlic");
        var clove = await AddAsync(null, "Garlic Clove");
        var mine = await AddAsync("ثوم مهروس", $"Crushed {_tag}", mainId: clove);

        await FillAsync();

        var (nameAr, _, mainId) = await GetAsync(clove);
        Assert.Equal("فص ثوم", nameAr);
        Assert.Null(mainId); // one level only (D-54)
        Assert.Equal(clove, (await GetAsync(mine)).MainId);
    }

    [Fact]
    public async Task FillKnown_Twice_ChangesNothing()
    {
        var clove = await AddAsync(null, "Garlic Clove");
        await FillAsync();
        var after = await GetAsync(clove);

        var second = await FillAsync();

        Assert.Equal(0, second.Filled);
        Assert.Equal(after, await GetAsync(clove));
    }

    [Fact]
    public async Task FillKnown_TwiceAtOnce_CreatesTheMainOnce()
    {
        var clove = await AddAsync(null, "Garlic Clove");
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ => first = await _admin.PostAsync(Url, null));

        var second = await api.SameCaller(_admin).PostAsync(Url, null);

        Assert.Equal(HttpStatusCode.OK, first!.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var garlic = await factory.QueryAsync(db => db.Ingredients.SingleAsync(i => i.NameEn == "Garlic"));
        Assert.Equal(garlic.Id, (await GetAsync(clove)).MainId);
    }

    [Theory]
    [InlineData(Roles.User, HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task FillKnown_NotAdmin_IsRefused(string? role, HttpStatusCode expected) =>
        Assert.Equal(expected, (await factory.CreateClientAs(role).PostAsync(Url, null)).StatusCode);

    private async Task<FillKnownResultDto> FillAsync()
    {
        var response = await _admin.PostAsync(Url, null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FillKnownResultDto>())!;
    }

    private Task<(string? NameAr, bool IsStaple, int? MainId)> GetAsync(int id) => factory.QueryAsync(async db =>
    {
        var i = await db.Ingredients.SingleAsync(x => x.Id == id);
        return (i.NameAr, i.IsStaple, i.MainIngredientId);
    });

    private Task<int> AddAsync(string? nameAr, string nameEn, bool staple = false, int? mainId = null) =>
        factory.QueryAsync(async db =>
        {
            var ingredient = new Ingredient(nameAr, nameEn) { IsStaple = staple };
            if (mainId is not null)
                ingredient.CountAs(await db.Ingredients.SingleAsync(i => i.Id == mainId));
            db.Ingredients.Add(ingredient);
            await db.SaveChangesAsync();
            return ingredient.Id;
        });
}
