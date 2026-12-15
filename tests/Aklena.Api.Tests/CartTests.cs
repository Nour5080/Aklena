using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class CartTests(ApiFactory factory)
{
    private const string Url = "/api/cart";

    [Fact]
    public async Task Cart_AddTwice_KeepsOneItem()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync("كشري");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{dishId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{dishId}", null)).StatusCode);

        var cart = await GetCartAsync(client);
        var item = Assert.Single(cart);
        Assert.Equal((dishId, "كشري"), (item.DishId, item.NameAr));
    }

    [Fact]
    public async Task Cart_NewestFirst()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var first = await factory.AddDishAsync();
        var second = await factory.AddDishAsync();

        await client.PutAsync($"{Url}/{first}", null);
        await client.PutAsync($"{Url}/{second}", null);

        Assert.Equal([second, first], (await GetCartAsync(client)).Select(i => i.DishId));
    }

    [Theory]
    [InlineData(DishStatus.PendingReview)]
    [InlineData(DishStatus.Rejected)]
    public async Task Cart_AddUnpublished_Returns404(DishStatus status)
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync(status: status);

        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsync($"{Url}/{dishId}", null)).StatusCode);
    }

    [Fact]
    public async Task Cart_Full_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishes = new List<Guid>();
        for (var i = 0; i < 31; i++)
            dishes.Add(await factory.AddDishAsync());
        foreach (var dishId in dishes.Take(30))
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{dishId}", null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync($"{Url}/{dishes[30]}", null)).StatusCode);

        // A dish that is already in a full cart is not an error.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{dishes[0]}", null)).StatusCode);
        Assert.Equal(30, (await GetCartAsync(client)).Count);
    }

    [Fact]
    public async Task Cart_Remove_IsIdempotent()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await client.PutAsync($"{Url}/{dishId}", null);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{dishId}")).StatusCode);
        Assert.Empty(await GetCartAsync(client));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{dishId}")).StatusCode);
    }

    [Fact]
    public async Task Cart_IsPerUser()
    {
        var (_, first) = await factory.CreateUserClientAsync();
        var (_, second) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        await first.PutAsync($"{Url}/{dishId}", null);
        await second.DeleteAsync($"{Url}/{dishId}");

        Assert.Single(await GetCartAsync(first));
        Assert.Empty(await GetCartAsync(second));
    }

    [Fact]
    public async Task Cart_HidesDishThatIsNoLongerPublished()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var kept = await factory.AddDishAsync();
        var rejected = await factory.AddDishAsync();
        await client.PutAsync($"{Url}/{kept}", null);
        await client.PutAsync($"{Url}/{rejected}", null);

        await factory.QueryAsync(async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == rejected)).Reject();
            return await db.SaveChangesAsync();
        });

        var cart = await client.GetAsync(Url);
        Assert.Equal(HttpStatusCode.OK, cart.StatusCode);
        Assert.Equal([kept], (await cart.Content.ReadFromJsonAsync<List<CartItemDto>>())!.Select(i => i.DishId));
    }

    [Fact]
    public async Task Cart_Add_CountsInterestOncePerDay()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        // Add, remove and add again on the same day: counted once.
        await client.PutAsync($"{Url}/{dishId}", null);
        await client.DeleteAsync($"{Url}/{dishId}");
        await client.PutAsync($"{Url}/{dishId}", null);
        Assert.Equal(1, await InterestAsync(userId, dishId));

        // Last counted yesterday (seeded: token checks use the real clock): counted again.
        await factory.QueryAsync(async db =>
        {
            var interest = await db.DishInterests.SingleAsync(i => i.UserId == userId && i.DishId == dishId);
            interest.LastCountedAtUtc = DateTime.UtcNow.AddDays(-1);
            db.CartItems.Remove(await db.CartItems.SingleAsync(c => c.UserId == userId && c.DishId == dishId));
            return await db.SaveChangesAsync();
        });
        await client.PutAsync($"{Url}/{dishId}", null);
        Assert.Equal(2, await InterestAsync(userId, dishId));
    }

    /// <summary>
    /// Many clicks at once. Really in parallel, not with WithBeforeSave: one user's adds wait for each other (D-74),
    /// so a second add inside the first one's save would wait forever.
    /// </summary>
    [Fact]
    public async Task Cart_AddSameDishAtOnce_KeepsOneItem()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Task.Run(() => client.PutAsync($"{Url}/{dishId}", null))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Single(await GetCartAsync(client));
        Assert.Equal(1, await InterestAsync(userId, dishId));
    }

    [Fact]
    public async Task Cart_AddManyDishesAtOnce_StopsAtTheLimit()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishes = new List<Guid>();
        for (var i = 0; i < 40; i++)
            dishes.Add(await factory.AddDishAsync());

        var responses = await Task.WhenAll(dishes
            .Select(dishId => Task.Run(() => client.PutAsync($"{Url}/{dishId}", null))));

        Assert.Equal(30, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(10, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(30, (await GetCartAsync(client)).Count);
    }

    /// <summary>Another request stores the interest row first (the same dish added to a party): the item is still saved.</summary>
    [Fact]
    public async Task Cart_AddWhileInterestIsStored_SavesTheItem()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        using var api = factory.WithBeforeSave(_ => factory.QueryAsync(db =>
        {
            db.DishInterests.Add(new DishInterest
            {
                UserId = userId, DishId = dishId, Count = 1, LastCountedAtUtc = DateTime.UtcNow
            });
            return db.SaveChangesAsync();
        }));

        var response = await api.SameCaller(client).PutAsync($"{Url}/{dishId}", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(await GetCartAsync(client));
        Assert.Equal(1, await InterestAsync(userId, dishId));
    }

    [Fact]
    public async Task Cart_Anonymous_Returns401()
    {
        var client = factory.CreateClient();
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync($"{Url}/{dishId}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync($"{Url}/{dishId}/eat", null)).StatusCode);
    }

    private static async Task<List<CartItemDto>> GetCartAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<CartItemDto>>(Url))!;

    private Task<int?> InterestAsync(Guid userId, Guid dishId) => factory.QueryAsync(db => db.DishInterests
        .Where(i => i.UserId == userId && i.DishId == dishId)
        .Select(i => (int?)i.Count)
        .SingleOrDefaultAsync());
}
