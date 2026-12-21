using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests;

/// <summary>
/// Time, effort and fridge filters on the dish list, the filtered random pick, and the ingredient picker.
/// The database is shared, so every English name carries a unique tag and every ingredient is new.
/// </summary>
[Collection(ApiCollection.Name)]
public class FilterTests(ApiFactory factory)
{
    [Fact]
    public async Task Filter_MaxMinutes_HidesSlowAndUnknown()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var quick = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        var slow = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await factory.AddDishAsync(nameAr: "ج طبق", nameEn: tag); // no prep time
        await SetTimeAsync(quick, 20);
        await SetTimeAsync(slow, 60);

        Assert.Equal([quick], await ListIdsAsync(client, $"search={tag}&maxMinutes=30"));
        Assert.Equal(new[] { quick, slow }.Order(), (await ListIdsAsync(client, $"search={tag}&maxMinutes=60")).Order());
    }

    [Theory]
    [InlineData("Breakfast", true, false)]
    [InlineData("Lunch", false, true)]
    [InlineData("Dinner", true, true)]
    public async Task Filter_Meal(string meal, bool findsFul, bool findsKoshari)
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var ful = await factory.AddDishAsync(nameEn: tag);
        var koshari = await factory.AddDishAsync(nameEn: tag);
        await factory.AddDishAsync(nameEn: tag); // no meal set: never found
        await SetMealsAsync(ful, MealTimes.Breakfast | MealTimes.Dinner);
        await SetMealsAsync(koshari, MealTimes.Lunch | MealTimes.Dinner);

        var found = await ListIdsAsync(client, $"search={tag}&meal={meal}");

        Assert.Equal((findsFul, findsKoshari), (found.Contains(ful), found.Contains(koshari)));
        Assert.Equal((findsFul ? 1 : 0) + (findsKoshari ? 1 : 0), found.Count);
    }

    [Fact]
    public async Task Filter_Effort()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var quick = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        var feast = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await SetTimeAsync(quick, 15, Effort.Quick);
        await SetTimeAsync(feast, 90, Effort.Feast);

        Assert.Equal([quick], await ListIdsAsync(client, $"search={tag}&effort=Quick"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public async Task Filter_MaxMinutes_OutOfRange_Returns400(int maxMinutes) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.CreateClient().GetAsync($"/api/dishes?maxMinutes={maxMinutes}")).StatusCode);

    [Fact]
    public async Task Fridge_OrdersByPercent()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var onion = await AddIngredientAsync(null, $"Onion {tag}");
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var a = await factory.AddDishAsync(nameAr: "بصل وأرز", nameEn: tag);
        var b = await factory.AddDishAsync(nameAr: "أرز بالطماطم", nameEn: tag);
        var c = await factory.AddDishAsync(nameAr: "طماطم", nameEn: tag);
        await UseAsync(a, rice, onion);
        await UseAsync(b, rice, onion, tomato);
        await UseAsync(c, tomato);

        var result = await ListAsync(client, $"search={tag}&have={Have(rice, onion)}");

        // B has a worse match (66%) but its Arabic name sorts after A's: the percentage must win.
        Assert.Equal<(Guid, int?)>([(a, 100), (b, 66)], result.Items.Select(d => (d.Id, d.MatchPercent)));
    }

    [Fact]
    public async Task Fridge_StaplesDoNotCount()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var salt = await AddIngredientAsync(null, $"Salt {tag}", staple: true);
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, rice, salt);

        var result = await ListAsync(client, $"search={tag}&have={Have(rice)}");

        var only = Assert.Single(result.Items);
        Assert.Equal(dish, only.Id);
        Assert.Equal(100, only.MatchPercent);
    }

    [Fact]
    public async Task Fridge_MatchesThroughMainIngredient()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var (onion, redOnions) = await factory.QueryAsync(async db =>
        {
            var onion = new Ingredient("بصل", $"Onion {tag}");
            var redOnions = new Ingredient(null, $"Red Onions {tag}");
            redOnions.CountAs(onion);
            db.Ingredients.AddRange(onion, redOnions);
            await db.SaveChangesAsync();
            return (onion.Id, redOnions.Id);
        });
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, redOnions);

        var result = await ListAsync(client, $"search={tag}&have={Have(onion)}");

        var only = Assert.Single(result.Items);
        Assert.Equal(dish, only.Id);
        Assert.Equal(100, only.MatchPercent);
    }

    [Fact]
    public async Task Fridge_CountsAsStaple_DoesNotCount()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var salt = await AddIngredientAsync(null, $"Salt {tag}", staple: true);
        var kosherSalt = await AddIngredientAsync(null, $"Kosher Salt {tag}");
        await CountAsAsync(kosherSalt, salt);
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, rice, kosherSalt);

        var result = await ListAsync(client, $"search={tag}&have={Have(rice)}");

        Assert.Equal(100, Assert.Single(result.Items).MatchPercent);
    }

    [Fact]
    public async Task Fridge_SavedIdNowCountsAsMain_StillMatches()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var onion = await AddIngredientAsync(null, $"Onion {tag}");
        var redOnions = await AddIngredientAsync(null, $"Red Onions {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, onion);
        await CountAsAsync(redOnions, onion); // after the visitor saved "Red Onions"

        var result = await ListAsync(client, $"search={tag}&have={Have(redOnions)}");

        Assert.Equal(100, Assert.Single(result.Items).MatchPercent);
    }

    [Fact]
    public async Task Pick_SavedIdNowCountsAsMain_StillMatches()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var onion = await AddIngredientAsync(null, $"Onion {tag}");
        var redOnions = await AddIngredientAsync(null, $"Red Onions {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, onion);
        await CountAsAsync(redOnions, onion);

        Assert.Equal(dish, (await PickAsync(client, $"have={Have(redOnions)}")).Id);
    }

    [Fact]
    public async Task Fridge_NoMatch_IsHidden()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, tomato);

        var result = await ListAsync(client, $"search={tag}&have={Have(rice)}");

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Fridge_DishWithoutIngredients_IsHidden()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        await factory.AddDishAsync(nameEn: tag);

        var result = await ListAsync(client, $"search={tag}&have={Have(rice)}");

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Fridge_TooManyIds_Returns400()
    {
        var ids = Enumerable.Range(1, 51).ToArray();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.CreateClient().GetAsync($"/api/dishes?have={Have(ids)}")).StatusCode);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("0")]
    public async Task Fridge_BadId_Returns400(string have) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.CreateClient().GetAsync($"/api/dishes?have={Uri.EscapeDataString(have)}")).StatusCode);

    [Fact]
    public async Task Fridge_Ties_KeepPersonalRanking()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var visitor = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var x = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        var y = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await UseAsync(x, rice);
        await UseAsync(y, rice);
        await SeedReactionAsync(userId, y, liked: true);
        var query = $"search={tag}&have={Have(rice)}";

        Assert.Equal([y, x], await ListIdsAsync(client, query));
        Assert.Equal([x, y], await ListIdsAsync(visitor, query));
    }

    [Fact]
    public async Task Fridge_CombinesWithOtherFilters()
    {
        var client = factory.CreateClient();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var a = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await UseAsync(a, rice);
        await UseAsync(b, rice);
        await SetTimeAsync(a, 20);
        await SetTimeAsync(b, 90);

        Assert.Equal([a], await ListIdsAsync(client, $"search={tag}&have={Have(rice)}&maxMinutes=30"));
    }

    [Fact]
    public async Task Fridge_ShowsMissing_InDishOrder()
    {
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var tomato = await AddIngredientAsync("طماطم", $"Tomato {tag}");
        var bread = await AddIngredientAsync(null, $"Bread {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, tomato, rice, bread);

        var only = await SingleWithFridgeAsync(tag, rice);

        Assert.Equal([new(tomato, "طماطم", true), new(bread, $"Bread {tag}", false)], only.Missing!);
        Assert.Equal(2, only.MissingCount);
    }

    [Fact]
    public async Task Fridge_Missing_AtMost3NamesAndFullCount()
    {
        var tag = NewTag();
        var ids = new List<int>();
        for (var i = 1; i <= 6; i++)
            ids.Add(await AddIngredientAsync(null, $"Item {i} {tag}"));
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, ids.ToArray());

        var only = await SingleWithFridgeAsync(tag, ids[0]);

        Assert.Equal(ids[1..4], only.Missing!.Select(i => i.Id));
        Assert.Equal(5, only.MissingCount);
    }

    [Fact]
    public async Task Fridge_Missing_LeavesOutStaples()
    {
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var salt = await AddIngredientAsync(null, $"Salt {tag}", staple: true);
        var kosherSalt = await AddIngredientAsync(null, $"Kosher Salt {tag}");
        await CountAsAsync(kosherSalt, salt);
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, salt, kosherSalt, rice, tomato);

        var only = await SingleWithFridgeAsync(tag, rice);

        Assert.Equal(tomato, Assert.Single(only.Missing!).Id);
        Assert.Equal(1, only.MissingCount);
    }

    [Fact]
    public async Task Fridge_Missing_UsesMainNameOnce()
    {
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var onion = await AddIngredientAsync("بصل", $"Onion {tag}");
        var redOnions = await AddIngredientAsync("بصل أحمر", $"Red Onions {tag}");
        await CountAsAsync(redOnions, onion);
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, redOnions, onion, rice);

        var only = await SingleWithFridgeAsync(tag, rice);

        Assert.Equal([new(onion, "بصل", true)], only.Missing!);
        Assert.Equal(1, only.MissingCount);
    }

    [Fact]
    public async Task Fridge_NothingMissing_IsEmpty()
    {
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, rice);

        var only = await SingleWithFridgeAsync(tag, rice);

        Assert.Empty(only.Missing!);
        Assert.Equal(0, only.MissingCount);
    }

    [Fact]
    public async Task List_WithoutHave_HasNoMissing()
    {
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, rice);

        var only = Assert.Single((await ListAsync(factory.CreateClient(), $"search={tag}")).Items);

        Assert.Null(only.Missing);
        Assert.Null(only.MissingCount);
    }

    [Fact]
    public async Task Pick_KeepsNewFilters()
    {
        var (_, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var a = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag); // no prep time
        var b = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await UseAsync(a, rice);
        await UseAsync(b, tomato);

        for (var i = 0; i < 10; i++)
        {
            var pick = await PickAsync(client, $"have={Have(rice)}");
            Assert.Equal(a, pick.Id);
            Assert.Equal(100, pick.MatchPercent);
        }

        // A has no prep time, so the time limit hides it; B does not use rice.
        for (var i = 0; i < 10; i++)
            Assert.Equal(HttpStatusCode.NotFound,
                (await client.GetAsync($"/api/dishes/pick?have={Have(rice)}&maxMinutes=30")).StatusCode);

        await SetMealsAsync(a, MealTimes.Lunch);
        Assert.Equal(a, (await PickAsync(client, $"have={Have(rice)}&meal=Lunch")).Id);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.GetAsync($"/api/dishes/pick?have={Have(rice)}&meal=Breakfast")).StatusCode);
    }

    [Theory]
    [InlineData("Brunch")]
    [InlineData("8")]
    public async Task Filter_UnknownMeal_Returns400(string meal) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await factory.CreateClient().GetAsync($"/api/dishes?meal={meal}")).StatusCode);

    [Fact]
    public async Task Pick_SkipsDishEatenToday()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var a = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        var b = await factory.AddDishAsync(nameAr: "ب طبق", nameEn: tag);
        await UseAsync(a, rice);
        await UseAsync(b, rice);
        await SeedMealAsync(userId, a, DateTime.UtcNow.AddHours(-1));

        var picks = new HashSet<Guid>();
        for (var i = 0; i < 15; i++)
            picks.Add((await PickAsync(client, $"have={Have(rice)}")).Id);

        Assert.DoesNotContain(a, picks);
        Assert.Contains(b, picks);
    }

    [Fact]
    public async Task Pick_OnlyDishEatenToday_StillPicksIt()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        var tag = NewTag();
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var a = await factory.AddDishAsync(nameAr: "أ طبق", nameEn: tag);
        await UseAsync(a, rice);
        await SeedMealAsync(userId, a, DateTime.UtcNow.AddHours(-1));

        Assert.Equal(a, (await PickAsync(client, $"have={Have(rice)}")).Id);
    }

    [Fact]
    public async Task IngredientSearch_OnlyUsedByPublishedDishes()
    {
        var tag = NewTag();
        var usedByPublished = await AddIngredientAsync(null, $"Used {tag}");
        var usedOnlyByPending = await AddIngredientAsync(null, $"Pending {tag}");
        await AddIngredientAsync(null, $"Unused {tag}");
        var published = await factory.AddDishAsync(nameEn: tag);
        var pending = await factory.AddDishAsync(status: DishStatus.PendingReview, nameEn: tag);
        await UseAsync(published, usedByPublished);
        await UseAsync(pending, usedOnlyByPending);

        var result = await IngredientsAsync($"search={tag}");

        Assert.Equal(new[] { usedByPublished }, result.Select(i => i.Id));
    }

    [Fact]
    public async Task IngredientSearch_FindsMainThroughCountsAs()
    {
        var tag = NewTag();
        var (onion, redOnions) = await factory.QueryAsync(async db =>
        {
            var onion = new Ingredient("بصل", $"Onion {tag}");
            var redOnions = new Ingredient(null, $"Red Onions {tag}");
            redOnions.CountAs(onion);
            db.Ingredients.AddRange(onion, redOnions);
            await db.SaveChangesAsync();
            return (onion.Id, redOnions.Id);
        });
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, redOnions);

        var result = await IngredientsAsync($"search={Uri.EscapeDataString($"red onions {tag}")}");

        var only = Assert.Single(result);
        Assert.Equal((onion, "بصل", true), (only.Id, only.Name, only.NameIsArabic));
    }

    [Fact]
    public async Task IngredientSearch_MostUsedFirst_ThenByName()
    {
        var tag = NewTag();
        var tomato = await AddIngredientAsync(null, $"Tomato {tag}");
        var rice = await AddIngredientAsync(null, $"Rice {tag}");
        var garlic = await AddIngredientAsync(null, $"Garlic {tag}");
        var onion = await AddIngredientAsync(null, $"Onion {tag}");
        var redOnions = await AddIngredientAsync(null, $"Red Onions {tag}");
        await CountAsAsync(redOnions, onion);
        await UseAsync(await factory.AddDishAsync(nameEn: tag), onion, tomato, rice);
        await UseAsync(await factory.AddDishAsync(nameEn: tag), redOnions, tomato, rice);
        await UseAsync(await factory.AddDishAsync(nameEn: tag), redOnions, garlic);
        for (var i = 0; i < 4; i++) // dishes nobody can see do not count
            await UseAsync(await factory.AddDishAsync(status: DishStatus.PendingReview, nameEn: tag), garlic);

        var result = await IngredientsAsync($"search={tag}");

        // Onion: once itself and twice as red onions. Rice and tomato: twice each.
        Assert.Equal(new[] { onion, rice, tomato, garlic }, result.Select(i => i.Id));
    }

    [Fact]
    public async Task IngredientSearch_HidesStaples()
    {
        var tag = NewTag();
        var salt = await AddIngredientAsync(null, $"Salt {tag}", staple: true);
        var dish = await factory.AddDishAsync(nameEn: tag);
        await UseAsync(dish, salt);

        Assert.Empty(await IngredientsAsync($"search={tag}"));
    }

    [Fact]
    public async Task IngredientSearch_ByIds()
    {
        var tag = NewTag();
        var a = await AddIngredientAsync(null, $"Alpha {tag}");
        var b = await AddIngredientAsync(null, $"Beta {tag}");

        var result = await IngredientsAsync($"ids={a},{b}");

        Assert.Equal(new[] { a, b }.Order(), result.Select(i => i.Id).Order());
    }

    /// <summary>The browser hides what is already in the fridge (up to 50), so 20 more must still arrive.</summary>
    [Fact]
    public async Task IngredientSearch_FullFridgeStillLeaves20()
    {
        var tag = NewTag();
        var dish = await factory.AddDishAsync(nameEn: tag);
        var ids = await factory.QueryAsync(async db =>
        {
            var many = Enumerable.Range(1, 71).Select(i => new Ingredient(null, $"Item {i} {tag}")).ToList();
            db.Ingredients.AddRange(many);
            await db.SaveChangesAsync();
            return many.Select(i => i.Id).ToArray();
        });
        await UseAsync(dish, ids);

        Assert.Equal(70, (await IngredientsAsync($"search={tag}")).Count);
    }

    private static string NewTag() => $"tag{Guid.NewGuid():N}";

    private static string Have(params int[] ids) => string.Join(',', ids);

    private static async Task<PagedResult<DishSummaryDto>> ListAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedResult<DishSummaryDto>>($"/api/dishes?{query}"))!;

    private static async Task<List<Guid>> ListIdsAsync(HttpClient client, string query) =>
        (await ListAsync(client, query)).Items.Select(d => d.Id).ToList();

    private async Task<DishSummaryDto> SingleWithFridgeAsync(string tag, params int[] have) =>
        Assert.Single((await ListAsync(factory.CreateClient(), $"search={tag}&have={Have(have)}")).Items);

    private static async Task<DishSummaryDto> PickAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/api/dishes/pick?{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<DishSummaryDto>())!;
    }

    private async Task<List<IngredientOptionDto>> IngredientsAsync(string query) =>
        (await factory.CreateClient().GetFromJsonAsync<List<IngredientOptionDto>>($"/api/ingredients?{query}"))!;

    private Task<int> AddIngredientAsync(string? nameAr, string nameEn, bool staple = false) =>
        factory.QueryAsync(async db =>
        {
            var ingredient = new Ingredient(nameAr, nameEn) { IsStaple = staple };
            db.Ingredients.Add(ingredient);
            await db.SaveChangesAsync();
            return ingredient.Id;
        });

    private Task CountAsAsync(int ingredientId, int mainId) => factory.QueryAsync(async db =>
    {
        var ingredient = await db.Ingredients.SingleAsync(i => i.Id == ingredientId);
        ingredient.CountAs(await db.Ingredients.SingleAsync(i => i.Id == mainId));
        return await db.SaveChangesAsync();
    });

    private Task UseAsync(Guid dishId, params int[] ingredientIds) => factory.QueryAsync(db =>
    {
        for (var i = 0; i < ingredientIds.Length; i++)
            db.DishIngredients.Add(new DishIngredient { DishId = dishId, Position = i + 1, IngredientId = ingredientIds[i] });
        return db.SaveChangesAsync();
    });

    private Task SetMealsAsync(Guid dishId, MealTimes meals) => factory.QueryAsync(async db =>
    {
        (await db.Dishes.SingleAsync(d => d.Id == dishId)).Meals = meals;
        return await db.SaveChangesAsync();
    });

    private Task SetTimeAsync(Guid dishId, int? prepMinutes, Effort? effort = null) => factory.QueryAsync(async db =>
    {
        var dish = await db.Dishes.SingleAsync(d => d.Id == dishId);
        dish.PrepMinutes = prepMinutes;
        dish.Effort = effort;
        return await db.SaveChangesAsync();
    });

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
