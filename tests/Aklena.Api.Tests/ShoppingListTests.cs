using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>
/// Shopping list built from the cart: one line per main ingredient, missing lines first, staples never missing.
/// Every test creates its own user, so its cart is private. English names carry a unique tag.
/// </summary>
[Collection(ApiCollection.Name)]
public class ShoppingListTests(ApiFactory factory)
{
    private const string Url = "/api/cart/shopping-list";

    [Fact]
    public async Task ShoppingList_MergesSameIngredient()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var a = await factory.AddDishAsync(nameAr: "كشري", nameEn: tag);
        var b = await factory.AddDishAsync(nameAr: "أرز", nameEn: tag);
        await UseAsync(a, (rice, "1 cup"));
        await UseAsync(b, (rice, "2 cups"));
        await AddToCartAsync(client, a);
        await AddToCartAsync(client, b);

        var line = Assert.Single(await ListAsync(client));

        Assert.Equal(rice, line.IngredientId);
        Assert.Equal(2, line.Uses.Count);
        Assert.Equal(
            new (Guid DishId, string? Quantity)[] { (a, "1 cup"), (b, "2 cups") }.OrderBy(u => u.DishId),
            line.Uses.Select(u => (u.DishId, u.Quantity)).OrderBy(u => u.DishId));
    }

    [Fact]
    public async Task ShoppingList_MergesThroughMainIngredient()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var onionAr = $"بصل {tag}";
        var (onion, redOnions) = await factory.QueryAsync(async db =>
        {
            var onion = new Ingredient(onionAr, $"Onion {tag}");
            var redOnions = new Ingredient(null, $"Red Onions {tag}");
            redOnions.CountAs(onion);
            db.Ingredients.AddRange(onion, redOnions);
            await db.SaveChangesAsync();
            return (onion.Id, redOnions.Id);
        });
        var a = await factory.AddDishAsync(nameEn: tag);
        var b = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(a, (onion, null));
        await UseAsync(b, (redOnions, null));
        await AddToCartAsync(client, a);
        await AddToCartAsync(client, b);

        var line = Assert.Single(await ListAsync(client));

        Assert.Equal((onion, onionAr, true), (line.IngredientId, line.Name, line.NameIsArabic));
        Assert.Contains(line.Uses, u => u.DishId == a && u.IngredientName == onionAr);
        Assert.Contains(line.Uses, u => u.DishId == b && u.IngredientName == $"Red Onions {tag}");
    }

    [Fact]
    public async Task ShoppingList_MarksWhatYouHave()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, (rice, null), (tomato, null));
        await AddToCartAsync(client, dish);

        var lines = await ListAsync(client, $"have={rice}");

        Assert.Equal(2, lines.Count);
        Assert.Equal((tomato, false), (lines[0].IngredientId, lines[0].Have));
        Assert.Equal((rice, true), (lines[1].IngredientId, lines[1].Have));
    }

    [Fact]
    public async Task ShoppingList_SavedIdNowCountsAsMain_IsHave()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var (onion, redOnions) = await factory.QueryAsync(async db =>
        {
            var onion = new Ingredient(null, $"Onion {tag}");
            var redOnions = new Ingredient(null, $"Red Onions {tag}");
            redOnions.CountAs(onion);
            db.Ingredients.AddRange(onion, redOnions);
            await db.SaveChangesAsync();
            return (onion.Id, redOnions.Id);
        });
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, (onion, null));
        await AddToCartAsync(client, dish);

        var line = Assert.Single(await ListAsync(client, $"have={redOnions}"));

        Assert.Equal(onion, line.IngredientId);
        Assert.True(line.Have);
    }

    [Fact]
    public async Task ShoppingList_StaplesNeverMissing()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var salt = await AddIngredientAsync(null, $"Salt {tag}", staple: true);
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, (rice, null), (salt, null));
        await AddToCartAsync(client, dish);

        var lines = await ListAsync(client);

        Assert.Equal(2, lines.Count);
        Assert.Equal((rice, false), (lines[0].IngredientId, lines[0].Have));
        Assert.Equal((salt, true, true), (lines[1].IngredientId, lines[1].IsStaple, lines[1].Have));
    }

    [Fact]
    public async Task ShoppingList_EmptyCart_IsEmpty()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Empty(await ListAsync(client));
    }

    [Fact]
    public async Task ShoppingList_IsPerUser()
    {
        var (_, first) = await factory.CreateUserClientAsync();
        var (_, second) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, (rice, null));
        await AddToCartAsync(first, dish);

        Assert.Empty(await ListAsync(second));
        Assert.Equal(rice, Assert.Single(await ListAsync(first)).IngredientId);
    }

    [Fact]
    public async Task ShoppingList_SkipsUnpublishedDish()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var a = await factory.AddDishAsync(nameEn: tag);
        var b = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(a, (rice, null));
        await UseAsync(b, (tomato, null));
        await AddToCartAsync(client, a);
        await AddToCartAsync(client, b);

        // Reject is the only way to take a published dish out of the list (ReturnToReview needs a rejected dish).
        await factory.QueryAsync(async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == b)).Reject();
            return await db.SaveChangesAsync();
        });

        Assert.Equal(rice, Assert.Single(await ListAsync(client)).IngredientId);
    }

    [Fact]
    public async Task ShoppingList_BadHave_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{Url}?have=abc")).StatusCode);
    }

    [Fact]
    public async Task ShoppingList_Anonymous_Returns401()
    {
        var client = factory.CreateClientAs(null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Url)).StatusCode);
    }

    private static string NewTag() => $"tag{Guid.NewGuid():N}";

    private static async Task AddToCartAsync(HttpClient client, Guid dishId) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"/api/cart/{dishId}", null)).StatusCode);

    private static async Task<List<ShoppingItemDto>> ListAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<List<ShoppingItemDto>>(string.IsNullOrEmpty(query) ? Url : $"{Url}?{query}"))!;

    private Task<int> AddIngredientAsync(string? nameAr, string nameEn, bool staple = false) =>
        factory.QueryAsync(async db =>
        {
            var ingredient = new Ingredient(nameAr, nameEn) { IsStaple = staple };
            db.Ingredients.Add(ingredient);
            await db.SaveChangesAsync();
            return ingredient.Id;
        });

    private Task UseAsync(Guid dishId, params (int IngredientId, string? Quantity)[] rows) => factory.QueryAsync(db =>
    {
        for (var i = 0; i < rows.Length; i++)
            db.DishIngredients.Add(new DishIngredient
            {
                DishId = dishId, Position = i + 1, IngredientId = rows[i].IngredientId, QuantityEn = rows[i].Quantity
            });
        return db.SaveChangesAsync();
    });
}
