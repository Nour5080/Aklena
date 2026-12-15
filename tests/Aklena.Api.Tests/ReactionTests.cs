using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class ReactionTests(ApiFactory factory)
{
    private static string Url(Guid dishId) => $"/api/dishes/{dishId}/reaction";

    [Fact]
    public async Task Reaction_LikeThenDislike_KeepsLast()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(Url(dishId), new { liked = true })).StatusCode);
        Assert.True(await LikedAsync(userId, dishId));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(Url(dishId), new { liked = false })).StatusCode);
        Assert.False(await LikedAsync(userId, dishId));
        Assert.Equal(1, await factory.QueryAsync(db => db.DishReactions.CountAsync(r => r.UserId == userId)));
    }

    [Fact]
    public async Task Reaction_Clear_IsIdempotent()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await client.PutAsJsonAsync(Url(dishId), new { liked = true });

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Url(dishId))).StatusCode);
        Assert.Null(await LikedAsync(userId, dishId));

        // Clearing again (or a dish with no reaction) is not an error.
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Url(dishId))).StatusCode);
    }

    [Fact]
    public async Task Reaction_IsPerUser()
    {
        var (first, firstClient) = await factory.CreateUserClientAsync();
        var (second, secondClient) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        await firstClient.PutAsJsonAsync(Url(dishId), new { liked = true });
        await secondClient.PutAsJsonAsync(Url(dishId), new { liked = false });
        await secondClient.DeleteAsync(Url(dishId));

        Assert.True(await LikedAsync(first, dishId));
        Assert.Null(await LikedAsync(second, dishId));
    }

    [Theory]
    [InlineData(DishStatus.PendingReview)]
    [InlineData(DishStatus.Rejected)]
    public async Task Reaction_UnpublishedDish_Returns404(DishStatus status)
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync(status: status);

        var response = await client.PutAsJsonAsync(Url(dishId), new { liked = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reaction_UnknownDish_Returns404()
    {
        var (_, client) = await factory.CreateUserClientAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(Url(Guid.NewGuid()), new { liked = true })).StatusCode);
    }

    [Fact]
    public async Task Reaction_WithoutLiked_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync(Url(dishId), new { })).StatusCode);
    }

    /// <summary>Like and dislike clicked together on a new dish: both work and the one saved last stays.</summary>
    [Fact]
    public async Task Reaction_TwoAtOnce_KeepsTheLastSaved()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        HttpResponseMessage? first = null;
        using var api = factory.WithBeforeSave(async _ =>
            first = await client.PutAsJsonAsync(Url(dishId), new { liked = true }));

        var second = await api.SameCaller(client).PutAsJsonAsync(Url(dishId), new { liked = false });

        Assert.Equal(HttpStatusCode.NoContent, first!.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.False(await LikedAsync(userId, dishId));
    }

    [Fact]
    public async Task Reaction_Anonymous_Returns401()
    {
        var dishId = await factory.AddDishAsync();
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync(Url(dishId), new { liked = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(Url(dishId))).StatusCode);
    }

    private Task<bool?> LikedAsync(Guid userId, Guid dishId) => factory.QueryAsync(db => db.DishReactions
        .Where(r => r.UserId == userId && r.DishId == dishId)
        .Select(r => (bool?)r.Liked)
        .SingleOrDefaultAsync());
}
