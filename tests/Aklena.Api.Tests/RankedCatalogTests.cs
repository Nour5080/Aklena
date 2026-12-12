using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;

namespace Aklena.Api.Tests;

/// <summary>
/// The list is shared with other tests, so each test gives its dishes a unique English tag and searches for it.
/// Taste data is seeded straight into the database with past dates: token checks use the real clock.
/// </summary>
[Collection(ApiCollection.Name)]
public class RankedCatalogTests(ApiFactory factory)
{
    // No other test uses these countries. Not id 1: AppDbContextTests uses the first cuisine.
    private const int OtherCountry = 4;  // Andorra
    private const int PickCountry = 5;   // Angola
    private const int EmptyCountry = 6;  // Antigua and Barbuda

    [Fact]
    public async Task List_LoggedIn_EatenTodayDropsToBottom()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var a = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync("ب طبق", nameEn: tag);
        var c = await factory.AddDishAsync("ج طبق", nameEn: tag);
        await SeedMealAsync(userId, a, DateTime.UtcNow.AddHours(-1));

        Assert.Equal([b, c, a], await ListIdsAsync(client, tag));
    }

    [Fact]
    public async Task List_LoggedIn_LikedFirst()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var a = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync("ب طبق", nameEn: tag);
        await SeedReactionAsync(userId, b, liked: true);

        Assert.Equal([b, a], await ListIdsAsync(client, tag));
    }

    [Fact]
    public async Task List_LoggedIn_DislikedLast()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var disliked = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var eatenNow = await factory.AddDishAsync("ب طبق", nameEn: tag);
        var unknown = await factory.AddDishAsync("ج طبق", nameEn: tag);
        await SeedReactionAsync(userId, disliked, liked: false);
        await SeedMealAsync(userId, eatenNow, DateTime.UtcNow.AddMinutes(-1));

        // Disliked goes below even a dish eaten a minute ago.
        Assert.Equal([unknown, eatenNow, disliked], await ListIdsAsync(client, tag));
    }

    [Fact]
    public async Task List_LoggedIn_CooldownSettingApplies()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var eaten = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var unknown = await factory.AddDishAsync("ب طبق", nameEn: tag);
        await SeedMealAsync(userId, eaten, DateTime.UtcNow.AddDays(-3));

        // Default cooldown 7: three days ago is still "recent".
        Assert.Equal([unknown, eaten], await ListIdsAsync(client, tag));

        // Cooldown 2: the cooldown is over, and having eaten it once adds a little.
        await client.PutAsJsonAsync("/api/me/settings", new { cooldownDays = 2 });
        Assert.Equal([eaten, unknown], await ListIdsAsync(client, tag));
    }

    [Fact]
    public async Task List_LoggedIn_KeepsFiltersAndPaging()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var a = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync("ب طبق", nameEn: tag);
        var c = await factory.AddDishAsync("ج طبق", nameEn: tag);
        var otherCountry = await factory.AddDishAsync("د طبق", nameEn: tag, cuisineId: OtherCountry);
        var pending = await factory.AddDishAsync("ه طبق", nameEn: tag, status: DishStatus.PendingReview);
        await SeedReactionAsync(userId, c, liked: true);
        await SeedReactionAsync(userId, otherCountry, liked: true);

        var first = await ListAsync(client, $"search={tag}&cuisineId={TestData.Egypt}&page=1&pageSize=2");
        var second = await ListAsync(client, $"search={tag}&cuisineId={TestData.Egypt}&page=2&pageSize=2");
        var pastTheEnd = await ListAsync(client, $"search={tag}&cuisineId={TestData.Egypt}&page=9&pageSize=2");

        Assert.Equal(3, first.TotalCount);
        Assert.Equal([c, a], first.Items.Select(d => d.Id));
        Assert.Equal([b], second.Items.Select(d => d.Id));
        Assert.Equal(2, pastTheEnd.Page);
        Assert.Equal([b], pastTheEnd.Items.Select(d => d.Id));
        Assert.DoesNotContain(pending, first.Items.Concat(second.Items).Select(d => d.Id));
    }

    [Fact]
    public async Task List_Anonymous_StillByArabicName()
    {
        var (userId, _) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var a = await factory.AddDishAsync("أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync("ب طبق", nameEn: tag);
        await SeedReactionAsync(userId, a, liked: false);
        await SeedReactionAsync(userId, b, liked: true);

        Assert.Equal([a, b], await ListIdsAsync(factory.CreateClient(), tag));
    }

    [Fact]
    public async Task Pick_ReturnsOneOfTop5()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var liked = new HashSet<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var dishId = await factory.AddDishAsync();
            await SeedReactionAsync(userId, dishId, liked: true);
            liked.Add(dishId);
        }

        var picks = new HashSet<Guid>();
        for (var i = 0; i < 20; i++)
            picks.Add((await PickAsync(client, $"cuisineId={TestData.Egypt}")).Id);

        Assert.Subset(liked, picks);
        Assert.True(picks.Count > 1, "the pick should be random among the top 5");
    }

    [Fact]
    public async Task Pick_NeverDisliked()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var disliked = await factory.AddDishAsync(cuisineId: PickCountry);
        var unknown = await factory.AddDishAsync(cuisineId: PickCountry);
        await SeedReactionAsync(userId, disliked, liked: false);

        // Only two dishes in this country: the disliked one must never come up.
        for (var i = 0; i < 10; i++)
            Assert.Equal(unknown, (await PickAsync(client, $"cuisineId={PickCountry}")).Id);
    }

    [Fact]
    public async Task Pick_NothingMatches_Returns404()
    {
        var (userId, client) = await factory.CreateUserClientAsync();

        // No dish at all in this country.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/dishes/pick?cuisineId={EmptyCountry}")).StatusCode);

        // Only a disliked one.
        var disliked = await factory.AddDishAsync(cuisineId: EmptyCountry);
        await SeedReactionAsync(userId, disliked, liked: false);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/dishes/pick?cuisineId={EmptyCountry}")).StatusCode);
    }

    [Fact]
    public async Task Pick_Anonymous_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/dishes/pick")).StatusCode);

    [Fact]
    public async Task Details_LoggedIn_ShowsMyReactionAndCart()
    {
        var (_, owner) = await factory.CreateUserClientAsync();
        var (_, other) = await factory.CreateUserClientAsync();
        var dishId = await factory.AddDishAsync();
        await owner.PutAsJsonAsync($"/api/dishes/{dishId}/reaction", new { liked = true });
        await owner.PutAsync($"/api/cart/{dishId}", null);

        var mine = (await owner.GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dishId}"))!;
        var theirs = (await other.GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dishId}"))!;
        var visitor = (await factory.CreateClient().GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{dishId}"))!;

        Assert.Equal((true, true), (mine.MyLiked, mine.InCart));
        Assert.Equal((null, false), (theirs.MyLiked, theirs.InCart));
        Assert.Equal((null, false), (visitor.MyLiked, visitor.InCart));
    }

    private static string NewTag() => $"tag{Guid.NewGuid():N}";

    private static async Task<PagedResult<DishSummaryDto>> ListAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedResult<DishSummaryDto>>($"/api/dishes?{query}"))!;

    private static async Task<List<Guid>> ListIdsAsync(HttpClient client, string tag) =>
        (await ListAsync(client, $"search={tag}")).Items.Select(d => d.Id).ToList();

    private static async Task<DishSummaryDto> PickAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/dishes/pick?{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DishSummaryDto>())!;
    }

    private Task SeedMealAsync(Guid userId, Guid dishId, DateTime eatenAtUtc) => factory.QueryAsync(db =>
    {
        db.MealLogs.Add(new MealLog
        {
            Id = Guid.NewGuid(), UserId = userId, DishId = dishId, EatenAtUtc = eatenAtUtc, Source = MealLogSource.Cart
        });
        return db.SaveChangesAsync();
    });

    private Task SeedReactionAsync(Guid userId, Guid dishId, bool liked) => factory.QueryAsync(db =>
    {
        db.DishReactions.Add(new DishReaction { UserId = userId, DishId = dishId, Liked = liked, UpdatedAtUtc = DateTime.UtcNow });
        return db.SaveChangesAsync();
    });
}
