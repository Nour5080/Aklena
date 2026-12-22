using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Common;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class MealTests(ApiFactory factory)
{
    [Fact]
    public async Task Eat_LogsMealAndClearsCart()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var eaten = await factory.AddDishAsync("كشري");
        var other = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{other}", null);
        await client.PutAsync($"/api/cart/{eaten}", null);

        var response = await client.PostAsync($"/api/cart/{eaten}/eat", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = (await response.Content.ReadFromJsonAsync<EatResultDto>())!;
        var meal = await factory.QueryAsync(db => db.MealLogs.SingleAsync(m => m.Id == result.MealLogId));
        Assert.Equal((userId, eaten, MealLogSource.Cart), (meal.UserId, meal.DishId, meal.Source));
        Assert.Equal([eaten, other], meal.ClearedCart); // the cart before eating, newest first
        Assert.Equal(meal.EatenAtUtc.AddSeconds(30), result.UndoUntilUtc);
        Assert.Empty((await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!);
    }

    [Fact]
    public async Task Eat_DishNotInCart_Returns404()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var inCart = await factory.AddDishAsync();
        var notInCart = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{inCart}", null);

        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/cart/{notInCart}/eat", null)).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!); // cart untouched
    }

    [Fact]
    public async Task Eat_DishNoLongerPublished_Returns404()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{dishId}", null);
        await RejectAsync(dishId);

        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/cart/{dishId}/eat", null)).StatusCode);
    }

    [Fact]
    public async Task Undo_Within30Seconds_RestoresCartAndRemovesMeal()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var first = await factory.AddDishAsync();
        var second = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{first}", null);
        await client.PutAsync($"/api/cart/{second}", null);
        var meal = await EatAsync(client, first);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);

        Assert.False(await factory.QueryAsync(db => db.MealLogs.AnyAsync(m => m.Id == meal.MealLogId)));
        Assert.Equal([second, first], (await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!.Select(i => i.DishId));

        // The meal is gone, so a second undo finds nothing.
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);
    }

    [Fact]
    public async Task Undo_After30Seconds_Returns400()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, client) = await api.CreateUserClientAsync();
        var dishId = await api.AddDishAsync();
        await client.PutAsync($"/api/cart/{dishId}", null);
        var meal = await EatAsync(client, dishId);

        clock.Advance(TimeSpan.FromSeconds(31));

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);
        Assert.True(await api.QueryAsync(db => db.MealLogs.AnyAsync(m => m.Id == meal.MealLogId)));
    }

    [Fact]
    public async Task Undo_At30Seconds_StillWorks()
    {
        var clock = new TestClock();
        await using var api = factory.WithClock(clock);
        var (_, client) = await api.CreateUserClientAsync();
        var dishId = await api.AddDishAsync();
        await client.PutAsync($"/api/cart/{dishId}", null);
        var meal = await EatAsync(client, dishId);

        clock.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);
    }

    [Fact]
    public async Task Undo_SkipsDishesReAddedOrNoLongerPublished()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var eaten = await factory.AddDishAsync();
        var readded = await factory.AddDishAsync();
        var rejected = await factory.AddDishAsync();
        foreach (var dishId in new[] { eaten, readded, rejected })
            await client.PutAsync($"/api/cart/{dishId}", null);
        var meal = await EatAsync(client, eaten);

        await client.PutAsync($"/api/cart/{readded}", null); // back in the cart before the undo
        await RejectAsync(rejected);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);
        var cart = (await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!.Select(i => i.DishId).ToList();
        Assert.Equal(2, cart.Count);
        Assert.Contains(eaten, cart);
        Assert.Contains(readded, cart);
    }

    [Fact] // D-97: the meal is undone in any case, and what was added since stays.
    public async Task Undo_CartFilledAgain_StopsAtTheLimit_NewestFirst()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var older = await factory.AddDishAsync();
        var newer = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{older}", null);
        await client.PutAsync($"/api/cart/{newer}", null);
        var meal = await EatAsync(client, older);
        var added = await AddToCartAsync(client, CartItem.MaxPerUser - 1);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);

        var cart = (await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!.Select(i => i.DishId).ToList();
        Assert.Equal(CartItem.MaxPerUser, cart.Count);
        Assert.Contains(newer, cart);
        Assert.Empty(added.Except(cart));
        Assert.False(await factory.QueryAsync(db => db.MealLogs.AnyAsync(m => m.Id == meal.MealLogId)));
    }

    [Fact]
    public async Task Undo_WhileAdding_StopsAtTheLimit()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var eaten = await AddToCartAsync(client, 10);
        var meal = await EatAsync(client, eaten[0]);
        await AddToCartAsync(client, CartItem.MaxPerUser - 10);
        var more = new List<Guid>();
        for (var i = 0; i < 10; i++)
            more.Add(await factory.AddDishAsync());

        // Room for 10: the undo brings 10 back while 10 others are added.
        var undo = client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null);
        await Task.WhenAll(more.Select(dishId => client.PutAsync($"/api/cart/{dishId}", null)));

        Assert.Equal(HttpStatusCode.NoContent, (await undo).StatusCode);
        Assert.Equal(CartItem.MaxPerUser, (await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!.Count);
    }

    [Fact]
    public async Task Undo_OtherUsersMeal_Returns404()
    {
        var (_, owner) = await factory.CreateUserClientAsync();
        var (_, other) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await owner.PutAsync($"/api/cart/{dishId}", null);
        var meal = await EatAsync(owner, dishId);

        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)).StatusCode);
        Assert.True(await factory.QueryAsync(db => db.MealLogs.AnyAsync(m => m.Id == meal.MealLogId)));
        Assert.Empty((await other.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!);
    }

    [Fact]
    public async Task History_NewestFirst_OwnMealsOnly()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var (otherId, _) = await factory.CreateUserClientAsync();
        var older = await factory.AddDishAsync("فول");
        var newer = await factory.AddDishAsync("طعمية");
        await factory.QueryAsync(db =>
        {
            db.MealLogs.AddRange(
                Meal(userId, older, DateTime.UtcNow.AddDays(-3)),
                Meal(userId, newer, DateTime.UtcNow.AddDays(-1)),
                Meal(otherId, newer, DateTime.UtcNow));
            return db.SaveChangesAsync();
        });

        var history = (await client.GetFromJsonAsync<PagedResult<MealLogDto>>("/api/meals"))!;

        Assert.Equal(2, history.TotalCount);
        Assert.Equal(["طعمية", "فول"], history.Items.Select(m => m.DishNameAr));
        Assert.All(history.Items, m => Assert.Equal("Cart", m.Source));
    }

    [Fact]
    public async Task History_HasDishImage()
    {
        const string image = "https://example.com/foul.jpg";
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await factory.QueryAsync(async db =>
        {
            (await db.Dishes.FindAsync(dishId))!.ImageUrl = image;
            db.MealLogs.Add(Meal(userId, dishId, DateTime.UtcNow));
            return await db.SaveChangesAsync();
        });

        var history = (await client.GetFromJsonAsync<PagedResult<MealLogDto>>("/api/meals"))!;

        Assert.Equal(image, Assert.Single(history.Items).ImageUrl);
    }

    [Fact]
    public async Task History_Paging()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await factory.QueryAsync(db =>
        {
            for (var day = 1; day <= 3; day++)
                db.MealLogs.Add(Meal(userId, dishId, DateTime.UtcNow.AddDays(-day)));
            return db.SaveChangesAsync();
        });

        var page = (await client.GetFromJsonAsync<PagedResult<MealLogDto>>("/api/meals?page=2&pageSize=2"))!;

        Assert.Equal((2, 3), (page.Page, page.TotalCount));
        Assert.Single(page.Items);
    }

    /// <summary>A double click: the second finds the cart already cleared, as if it came later.</summary>
    [Fact]
    public async Task Eat_TwiceAtOnce_LogsOneMeal()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{dishId}", null);
        using var api = factory.WithBeforeSave(_ => EatAsync(client, dishId));

        var second = await api.SameCaller(client).PostAsync($"/api/cart/{dishId}/eat", null);

        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal(1, await factory.QueryAsync(db => db.MealLogs.CountAsync(m => m.UserId == userId)));
    }

    [Fact]
    public async Task Undo_TwiceAtOnce_RestoresTheCartOnce()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await client.PutAsync($"/api/cart/{dishId}", null);
        var meal = await EatAsync(client, dishId);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => client.PostAsync($"/api/meals/{meal.MealLogId}/undo", null)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(4, responses.Count(r => r.StatusCode == HttpStatusCode.NotFound)); // the meal is gone
        Assert.Single((await client.GetFromJsonAsync<List<CartItemDto>>("/api/cart"))!);
    }

    [Fact]
    public async Task Meals_Anonymous_Returns401()
    {
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/meals")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync($"/api/meals/{Guid.NewGuid()}/undo", null)).StatusCode);
    }

    private static async Task<EatResultDto> EatAsync(HttpClient client, Guid dishId)
    {
        var response = await client.PostAsync($"/api/cart/{dishId}/eat", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EatResultDto>())!;
    }

    private async Task<List<Guid>> AddToCartAsync(HttpClient client, int count)
    {
        var dishes = new List<Guid>();
        for (var i = 0; i < count; i++)
        {
            dishes.Add(await factory.AddDishAsync());
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"/api/cart/{dishes[i]}", null)).StatusCode);
        }
        return dishes;
    }

    private Task RejectAsync(Guid dishId) => factory.QueryAsync(async db =>
    {
        (await db.Dishes.SingleAsync(d => d.Id == dishId)).Reject();
        return await db.SaveChangesAsync();
    });

    private static MealLog Meal(Guid userId, Guid dishId, DateTime eatenAtUtc) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, DishId = dishId, EatenAtUtc = eatenAtUtc, Source = MealLogSource.Cart
    };
}
