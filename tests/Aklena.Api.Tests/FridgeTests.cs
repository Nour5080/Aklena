using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>"What I have at home", saved with the account (D-82). A guest token is refused in GuestIsolationTests.</summary>
[Collection(ApiCollection.Name)]
public class FridgeTests(ApiFactory factory)
{
    private const string Url = "/api/me/fridge";

    [Fact]
    public async Task Fridge_New_IsEmpty()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Empty(await GetFridgeAsync(client));
    }

    [Fact]
    public async Task Fridge_Add_IsSavedInOrder()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var ids = await AddIngredientsAsync(3);

        // Not in id order, so the order of adding is what counts.
        foreach (var id in new[] { ids[2], ids[0], ids[1] })
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{id}", null)).StatusCode);

        Assert.Equal([ids[2], ids[0], ids[1]], await GetFridgeAsync(client));
    }

    [Fact]
    public async Task Fridge_AddTwice_KeepsOne()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var id = (await AddIngredientsAsync(1))[0];

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{id}", null)).StatusCode);

        Assert.Equal([id], await GetFridgeAsync(client));
    }

    /// <summary>Really in parallel, as in CartTests: one user's adds wait for each other (D-74).</summary>
    [Fact]
    public async Task Fridge_AddSameAtOnce_KeepsOne()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var id = (await AddIngredientsAsync(1))[0];

        var responses = await Task.WhenAll(Enumerable.Range(0, 2)
            .Select(_ => Task.Run(() => client.PutAsync($"{Url}/{id}", null))));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.Equal([id], await GetFridgeAsync(client));
    }

    [Fact]
    public async Task Fridge_IsPerUser()
    {
        var (_, first) = await factory.CreateUserClientAsync();
        var (_, second) = await factory.CreateUserClientAsync();
        var ids = await AddIngredientsAsync(2);
        await first.PutAsync($"{Url}/{ids[0]}", null);
        await first.PutAsync($"{Url}/{ids[1]}", null);

        Assert.Empty(await GetFridgeAsync(second));

        // What the second user removes or clears is not the first user's.
        Assert.Equal(HttpStatusCode.NoContent, (await second.DeleteAsync($"{Url}/{ids[0]}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await second.DeleteAsync(Url)).StatusCode);

        Assert.Equal([ids[0], ids[1]], await GetFridgeAsync(first));
    }

    [Fact]
    public async Task Fridge_UnknownIngredient_Returns404()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var missing = await factory.QueryAsync(db => db.Ingredients.MaxAsync(i => (int?)i.Id)) ?? 0;

        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsync($"{Url}/{missing + 1000}", null)).StatusCode);
        Assert.Empty(await GetFridgeAsync(client));
    }

    [Fact]
    public async Task Fridge_Full_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var ids = await AddIngredientsAsync(FridgeItem.MaxPerUser + 1);
        foreach (var id in ids.Take(FridgeItem.MaxPerUser))
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{id}", null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync($"{Url}/{ids[FridgeItem.MaxPerUser]}", null)).StatusCode);

        // An ingredient that is already in a full fridge is not an error.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"{Url}/{ids[0]}", null)).StatusCode);
        Assert.Equal(FridgeItem.MaxPerUser, (await GetFridgeAsync(client)).Count);
    }

    [Fact]
    public async Task Fridge_LastPlaceAtOnce_KeepsTheLimit()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var ids = await AddIngredientsAsync(FridgeItem.MaxPerUser + 1);
        await factory.QueryAsync(db =>
        {
            foreach (var id in ids.Take(FridgeItem.MaxPerUser - 1))
                db.FridgeItems.Add(new FridgeItem { UserId = userId, IngredientId = id, AddedAtUtc = DateTime.UtcNow });
            return db.SaveChangesAsync();
        });

        var responses = await Task.WhenAll(ids.Skip(FridgeItem.MaxPerUser - 1)
            .Select(id => Task.Run(() => client.PutAsync($"{Url}/{id}", null))));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(FridgeItem.MaxPerUser, await CountRowsAsync(userId));
    }

    [Fact]
    public async Task Fridge_Remove_IsIdempotent()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var ids = await AddIngredientsAsync(2);
        await client.PutAsync($"{Url}/{ids[0]}", null);
        await client.PutAsync($"{Url}/{ids[1]}", null);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{ids[0]}")).StatusCode);
        Assert.Equal([ids[1]], await GetFridgeAsync(client));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{ids[0]}")).StatusCode);
        Assert.Equal([ids[1]], await GetFridgeAsync(client));
    }

    [Fact]
    public async Task Fridge_Clear_EmptiesIt()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        foreach (var id in await AddIngredientsAsync(3))
            await client.PutAsync($"{Url}/{id}", null);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Url)).StatusCode);
        Assert.Empty(await GetFridgeAsync(client));

        // An empty fridge is cleared without an error too.
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Url)).StatusCode);
    }

    [Fact]
    public async Task Fridge_Visitor_Returns401()
    {
        var client = factory.CreateClient();
        var id = (await AddIngredientsAsync(1))[0];

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync($"{Url}/{id}", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(Url)).StatusCode);
    }

    [Fact]
    public async Task Fridge_DeletedAccount_TakesItsFridge()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        foreach (var id in await AddIngredientsAsync(2))
            await client.PutAsync($"{Url}/{id}", null);
        Assert.Equal(2, await CountRowsAsync(userId));

        await factory.QueryAsync(db => db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync());

        Assert.Equal(0, await CountRowsAsync(userId));
    }

    private static async Task<List<int>> GetFridgeAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<List<int>>(Url))!;

    private Task<int> CountRowsAsync(Guid userId) => factory.QueryAsync(db => db.FridgeItems.CountAsync(f => f.UserId == userId));

    /// <summary>New ingredients with unique English names (the name is unique in the database).</summary>
    private Task<List<int>> AddIngredientsAsync(int count) => factory.QueryAsync(async db =>
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        var ingredients = Enumerable.Range(0, count).Select(i => new Ingredient(null, $"Fridge {i} {tag}")).ToList();
        db.Ingredients.AddRange(ingredients);
        await db.SaveChangesAsync();
        return ingredients.Select(i => i.Id).ToList();
    });
}
