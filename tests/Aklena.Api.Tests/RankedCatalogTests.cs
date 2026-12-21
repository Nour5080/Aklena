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
    private const int ManyDishesCountry = 7;
    private const int FridgeCountry = 8;
    private const int SkipCountry = 9;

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

    /// <summary>With the old top 5, a new user got the first five by name again and again.</summary>
    [Fact]
    public async Task Pick_NewUser_ReachesEveryDish()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var dishes = new HashSet<Guid>();
        for (var i = 0; i < 8; i++)
            dishes.Add(await factory.AddDishAsync(cuisineId: ManyDishesCountry));

        var picks = new HashSet<Guid>();
        for (var i = 0; i < 120; i++) // missing one of 8 is a one in a million chance
            picks.Add((await PickAsync(client, $"cuisineId={ManyDishesCountry}")).Id);

        Assert.Equal(dishes.Order(), picks.Order());
    }

    [Fact]
    public async Task Pick_SavedFridge_ComesFirst_AndOnlyMine()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var (otherId, _) = await factory.CreateUserClientAsync();
        var cookable = await factory.AddDishAsync(cuisineId: FridgeCountry);
        var notCookable = await factory.AddDishAsync(cuisineId: FridgeCountry);
        await SeedFridgeAsync(userId, cookable);
        await SeedFridgeAsync(otherId, notCookable);

        var cookablePicks = 0;
        for (var i = 0; i < 100; i++)
            if ((await PickAsync(client, $"cuisineId={FridgeCountry}")).Id == cookable)
                cookablePicks++;

        // Expected 86: 50 of 70 from the fridge, and half of the new ones. Without the fridge it would be 50.
        Assert.InRange(cookablePicks, 69, 99);
    }

    [Fact]
    public async Task Pick_Skip_GivesAnotherDish()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var a = await factory.AddDishAsync(cuisineId: SkipCountry);
        var b = await factory.AddDishAsync(cuisineId: SkipCountry);

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(b, (await PickAsync(client, $"cuisineId={SkipCountry}&skip={a}")).Id);
            // Both were picked: the older one comes back, not the newest.
            Assert.Equal(a, (await PickAsync(client, $"cuisineId={SkipCountry}&skip={b}&skip={a}")).Id);
        }
    }

    [Fact]
    public async Task Pick_BadSkip_Returns400()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var eleven = string.Join('&', Enumerable.Range(0, 11).Select(_ => $"skip={Guid.NewGuid()}"));

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/dishes/pick?skip=abc")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/api/dishes/pick?{eleven}")).StatusCode);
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

    /// <summary>A new ingredient, used by the dish and in this user's fridge.</summary>
    private Task SeedFridgeAsync(Guid userId, Guid dishId) => factory.QueryAsync(async db =>
    {
        var ingredient = new Ingredient(null, $"Item {Guid.NewGuid():N}");
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        db.DishIngredients.Add(new DishIngredient { DishId = dishId, Position = 1, IngredientId = ingredient.Id });
        db.FridgeItems.Add(new FridgeItem { UserId = userId, IngredientId = ingredient.Id, AddedAtUtc = DateTime.UtcNow });
        return await db.SaveChangesAsync();
    });

    private Task SeedReactionAsync(Guid userId, Guid dishId, bool liked) => factory.QueryAsync(db =>
    {
        db.DishReactions.Add(new DishReaction { UserId = userId, DishId = dishId, Liked = liked, UpdatedAtUtc = DateTime.UtcNow });
        return db.SaveChangesAsync();
    });
}
