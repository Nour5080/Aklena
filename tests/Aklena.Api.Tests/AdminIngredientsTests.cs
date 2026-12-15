using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class AdminIngredientsTests(ApiFactory factory)
{
    private const string Url = "/api/admin/ingredients";

    private readonly HttpClient _admin = factory.CreateClientAs(Roles.Admin);

    // Every English name carries this tag, so search results only contain this test's rows.
    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task AdminIngredients_UntranslatedFirst()
    {
        await AddAsync("بصل", $"Onion {_tag}");
        await AddAsync(null, $"Garlic {_tag}");

        var list = await ListAsync($"?search={_tag}");

        Assert.Equal($"Garlic {_tag}", list.Items[0].NameEn);
        Assert.Null(list.Items[0].NameAr);

        var untranslated = await ListAsync($"?search={_tag}&untranslated=true");

        Assert.Single(untranslated.Items);
        Assert.Equal($"Garlic {_tag}", untranslated.Items[0].NameEn);
    }

    [Fact]
    public async Task AdminIngredients_MostUsedFirst_AmongUntranslated()
    {
        var rice = await AddAsync(null, $"Rice {_tag}");
        var cumin = await AddAsync(null, $"Cumin {_tag}");
        await UseIngredientAsync(await factory.AddDishAsync(), cumin);
        await UseIngredientAsync(await factory.AddDishAsync(), cumin);

        var list = await ListAsync($"?search={_tag}");

        Assert.Equal(2, list.Items.Count);
        Assert.Equal(cumin, list.Items[0].Id);
        Assert.Equal(2, list.Items[0].DishCount);
        Assert.Equal(rice, list.Items[1].Id);
        Assert.Equal(0, list.Items[1].DishCount);
    }

    [Fact]
    public async Task AdminIngredients_Create_Returns201()
    {
        var response = await _admin.PostAsJsonAsync(Url, Body("ملح", null, staple: true));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var dto = (await _admin.GetFromJsonAsync<AdminIngredientDto>(response.Headers.Location))!;
        Assert.Equal("ملح", dto.NameAr);
        Assert.Null(dto.NameEn);
        Assert.True(dto.IsStaple);
    }

    [Fact]
    public async Task AdminIngredients_Create_NoName_Returns400()
    {
        var response = await _admin.PostAsJsonAsync(Url, Body(" ", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminIngredients_Update_IsSaved()
    {
        var onion = await AddAsync(null, $"Onion {_tag}");
        var red = await AddAsync(null, $"Red Onions {_tag}");

        var response = await PutAsync(red, Body("بصل أحمر", $"Red Onions {_tag}", staple: false, mainId: onion));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var dto = await GetAsync(red);
        Assert.Equal("بصل أحمر", dto.NameAr);
        Assert.Equal(onion, dto.MainIngredientId);
        Assert.Equal($"Onion {_tag}", dto.MainIngredientName);

        Assert.Equal(HttpStatusCode.NoContent,
            (await PutAsync(red, Body("بصل أحمر", $"Red Onions {_tag}", staple: true, mainId: null))).StatusCode);
        dto = await GetAsync(red);
        Assert.Null(dto.MainIngredientId);
        Assert.True(dto.IsStaple);
    }

    [Fact]
    public async Task AdminIngredients_DuplicateEnglishName_Returns409()
    {
        await AddAsync(null, $"Salt {_tag}");
        var pepper = await AddAsync(null, $"Pepper {_tag}");

        var response = await PutAsync(pepper, Body(null, $"SALT {_tag}"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal($"Pepper {_tag}", (await GetAsync(pepper)).NameEn);
    }

    [Fact]
    public async Task AdminIngredients_SameArabicName_IsAllowed()
    {
        var onion = await AddAsync(null, $"Onion {_tag}");
        var onions = await AddAsync(null, $"Onions {_tag}");

        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(onion, Body("بصل", $"Onion {_tag}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(onions, Body("بصل", $"Onions {_tag}"))).StatusCode);
    }

    [Fact]
    public async Task AdminIngredients_MainOfMain_Returns400()
    {
        var a = await AddAsync(null, $"Onion {_tag}");
        var b = await AddAsync(null, $"Onions {_tag}");
        var c = await AddAsync(null, $"Red Onions {_tag}");
        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(b, Body(null, $"Onions {_tag}", mainId: a))).StatusCode);

        var response = await PutAsync(c, Body(null, $"Red Onions {_tag}", mainId: b));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminIngredients_IngredientWithDependents_CannotCountAsAnother_Returns400()
    {
        var a = await AddAsync(null, $"Onion {_tag}");
        var b = await AddAsync(null, $"Onions {_tag}");
        var c = await AddAsync(null, $"Shallot {_tag}");
        Assert.Equal(HttpStatusCode.NoContent, (await PutAsync(b, Body(null, $"Onions {_tag}", mainId: a))).StatusCode);

        var response = await PutAsync(a, Body(null, $"Onion {_tag}", mainId: c));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null((await GetAsync(a)).MainIngredientId);
    }

    [Fact]
    public async Task AdminIngredients_CannotCountAsItself_Returns400()
    {
        var a = await AddAsync(null, $"Onion {_tag}");

        var response = await PutAsync(a, Body(null, $"Onion {_tag}", mainId: a));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminIngredients_UnknownMain_Returns400()
    {
        var a = await AddAsync(null, $"Onion {_tag}");

        var response = await PutAsync(a, Body(null, $"Onion {_tag}", mainId: int.MaxValue));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdminIngredients_UnknownId_Returns404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _admin.GetAsync($"{Url}/{int.MaxValue}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await PutAsync(int.MaxValue, Body(null, $"Onion {_tag}"))).StatusCode);
    }

    [Theory]
    [InlineData(Roles.User, HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task AdminIngredients_NotAdmin_IsRefused(string? role, HttpStatusCode expected)
    {
        var client = factory.CreateClientAs(role);
        var dishId = await factory.AddDishAsync();
        var ingredient = await AddAsync(null, $"Onion {_tag}");

        Assert.Equal(expected, (await client.GetAsync(Url)).StatusCode);
        Assert.Equal(expected,
            (await client.PutAsJsonAsync($"/api/admin/dishes/{dishId}/ingredients",
                new { items = new[] { Line(ingredient) } })).StatusCode);
    }

    [Fact]
    public async Task DishIngredients_Replace_KeepsOrder()
    {
        var dish = await factory.AddDishAsync();
        var x = await AddAsync(null, $"X {_tag}");
        var y = await AddAsync(null, $"Y {_tag}");
        var z = await AddAsync(null, $"Z {_tag}");
        Assert.Equal(HttpStatusCode.NoContent,
            (await SetDishAsync(dish, Line(x, "1"), Line(y, "2"), Line(z, "3"))).StatusCode);

        var response = await SetDishAsync(dish, Line(z, " ", "٣"), Line(x, "1 cup", null));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var rows = await _admin.GetFromJsonAsync<List<AdminDishIngredientDto>>($"/api/admin/dishes/{dish}/ingredients");
        Assert.Equal(2, rows!.Count);
        Assert.Equal((1, z), (rows[0].Position, rows[0].IngredientId));
        Assert.Null(rows[0].QuantityEn);
        Assert.Equal("٣", rows[0].QuantityAr);
        Assert.Equal((2, x), (rows[1].Position, rows[1].IngredientId));
        Assert.Equal("1 cup", rows[1].QuantityEn);
    }

    [Fact]
    public async Task DishIngredients_UnknownIngredient_Returns400()
    {
        var dish = await factory.AddDishAsync();
        var x = await AddAsync(null, $"X {_tag}");
        Assert.Equal(HttpStatusCode.NoContent, (await SetDishAsync(dish, Line(x))).StatusCode);

        var response = await SetDishAsync(dish, Line(x), Line(int.MaxValue));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var rows = await _admin.GetFromJsonAsync<List<AdminDishIngredientDto>>($"/api/admin/dishes/{dish}/ingredients");
        Assert.Single(rows!);
        Assert.Equal(x, rows![0].IngredientId);
    }

    [Fact]
    public async Task DishIngredients_TooMany_Returns400()
    {
        var dish = await factory.AddDishAsync();
        var x = await AddAsync(null, $"X {_tag}");
        var items = Enumerable.Range(0, 41).Select(_ => Line(x)).ToArray();

        var response = await SetDishAsync(dish, items);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DishIngredients_UnknownDish_Returns404()
    {
        var id = Guid.NewGuid();
        var x = await AddAsync(null, $"X {_tag}");

        Assert.Equal(HttpStatusCode.NotFound, (await _admin.GetAsync($"/api/admin/dishes/{id}/ingredients")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetDishAsync(id, Line(x))).StatusCode);
    }

    [Fact]
    public async Task Details_ShowsIngredients_ArabicWhenTranslated()
    {
        var dish = await factory.AddDishAsync();
        var onion = await AddAsync("بصل", $"Onion {_tag}");
        var cumin = await AddAsync(null, $"Cumin {_tag}", staple: true);
        var redOnions = await AddAsync(null, $"Red Onions {_tag}", mainId: onion);
        Assert.Equal(HttpStatusCode.NoContent,
            (await SetDishAsync(dish, Line(onion, "2", "٢"), Line(cumin, "1 tbs", null), Line(redOnions, null, null)))
            .StatusCode);

        var details = await factory.CreateClientAs(null).GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dish}");

        var ingredients = details!.Ingredients!;
        Assert.Equal(3, ingredients.Count);
        Assert.Equal((onion, onion, "بصل", true, "٢"),
            (ingredients[0].Id, ingredients[0].MainId, ingredients[0].Name, ingredients[0].NameIsArabic, ingredients[0].Quantity));
        Assert.Equal((cumin, $"Cumin {_tag}", false, "1 tbs", true),
            (ingredients[1].Id, ingredients[1].Name, ingredients[1].NameIsArabic, ingredients[1].Quantity, ingredients[1].IsStaple));
        Assert.Equal((redOnions, onion, $"Red Onions {_tag}", (string?)null),
            (ingredients[2].Id, ingredients[2].MainId, ingredients[2].Name, ingredients[2].Quantity));
    }

    [Fact]
    public async Task Details_CountsAsStaple_IsStaple()
    {
        var dish = await factory.AddDishAsync();
        var salt = await AddAsync(null, $"Salt {_tag}", staple: true);
        var kosherSalt = await AddAsync(null, $"Kosher Salt {_tag}", mainId: salt);
        await UseIngredientAsync(dish, kosherSalt);

        var details = await factory.CreateClientAs(null).GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dish}");

        Assert.True(Assert.Single(details!.Ingredients!).IsStaple);
    }

    [Fact]
    public async Task Details_NoIngredients_IsEmptyList()
    {
        var dish = await factory.AddDishAsync();

        var details = await factory.CreateClientAs(null).GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dish}");

        Assert.NotNull(details!.Ingredients);
        Assert.Empty(details.Ingredients);
    }

    private static object Body(string? nameAr, string? nameEn, bool staple = false, int? mainId = null) =>
        new { nameAr, nameEn, isStaple = staple, mainIngredientId = mainId };

    private static object Line(int ingredientId, string? quantityEn = null, string? quantityAr = null) =>
        new { ingredientId, quantityEn, quantityAr };

    /// <summary>Inserts an ingredient directly. A main is counted through the domain method, as the import does.</summary>
    private async Task<int> AddAsync(string? nameAr, string? nameEn, bool staple = false, int? mainId = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ingredient = new Ingredient(nameAr, nameEn) { IsStaple = staple };
        if (mainId is not null)
            ingredient.CountAs(await db.Ingredients.SingleAsync(i => i.Id == mainId));
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        return ingredient.Id;
    }

    private async Task UseIngredientAsync(Guid dishId, int ingredientId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.DishIngredients.Add(new DishIngredient { DishId = dishId, Position = 1, IngredientId = ingredientId });
        await db.SaveChangesAsync();
    }

    private Task<HttpResponseMessage> PutAsync(int id, object body) =>
        _admin.PutAsJsonAsync($"{Url}/{id}", body);

    private Task<HttpResponseMessage> SetDishAsync(Guid dishId, params object[] items) =>
        _admin.PutAsJsonAsync($"/api/admin/dishes/{dishId}/ingredients", new { items });

    private async Task<AdminIngredientDto> GetAsync(int id) =>
        (await _admin.GetFromJsonAsync<AdminIngredientDto>($"{Url}/{id}"))!;

    private async Task<PagedResult<AdminIngredientDto>> ListAsync(string query) =>
        (await _admin.GetFromJsonAsync<PagedResult<AdminIngredientDto>>(Url + query))!;
}
