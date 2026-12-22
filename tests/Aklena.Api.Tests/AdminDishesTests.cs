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
public class AdminDishesTests(ApiFactory factory)
{
    private const string Url = "/api/admin/dishes";

    private readonly HttpClient _admin = factory.CreateClientAs(Roles.Admin);

    [Fact]
    public async Task Create_PublishesImmediately()
    {
        var response = await _admin.PostAsJsonAsync(Url, Valid() with
        {
            VideoUrl = "https://youtu.be/abc", ImageUrl = "https://www.themealdb.com/images/media/meals/1.jpg", PrepMinutes = 45, Effort = "Feast"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var dish = (await _admin.GetFromJsonAsync<AdminDishDto>(response.Headers.Location))!;
        Assert.Equal("كشري", dish.NameAr);
        Assert.Equal("مصر", dish.CuisineNameAr);
        Assert.Equal("https://youtu.be/abc", dish.VideoUrl);
        Assert.Equal("https://www.themealdb.com/images/media/meals/1.jpg", dish.ImageUrl);
        Assert.Equal(45, dish.PrepMinutes);
        Assert.Equal(("Feast", "Published", "Admin"), (dish.Effort, dish.Status, dish.Source));
        Assert.NotNull(dish.PublishedAtUtc);
    }

    [Theory]
    [InlineData("Breakfast, Dinner")]
    [InlineData("Lunch")]
    [InlineData("None")]
    public async Task Meals_AreSavedAndReturned(string meals)
    {
        var id = await PendingDishAsync("كشري");

        var response = await _admin.PutAsJsonAsync($"{Url}/{id}", Valid() with { Meals = meals });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(meals, (await GetAsync(id)).Meals);
        Assert.Contains((await ListAsync("?pageSize=50")).Items, d => d.Id == id && d.Meals == meals);
    }

    [Fact]
    public async Task Dates_AreReturnedAsUtc()
    {
        var id = await PendingDishAsync("كشري");
        await PostAsync(id, "publish");

        var json = await _admin.GetStringAsync($"{Url}/{id}");

        Assert.Matches("\"createdAtUtc\":\"[^\"]+Z\"", json);
        Assert.Matches("\"publishedAtUtc\":\"[^\"]+Z\"", json);
    }

    public static TheoryData<object> InvalidDishes => new()
    {
        Valid() with { NameAr = null },
        Valid() with { NameAr = "   " },
        Valid() with { NameEn = "" },
        Valid() with { NameEn = new string('x', 201) },
        Valid() with { InstructionsAr = new string('x', 8001) },
        Valid() with { CuisineId = 99999 },
        Valid() with { VideoUrl = "https://evil.com" },
        Valid() with { VideoUrl = "javascript:alert(1)" },
        Valid() with { ImageUrl = "javascript:alert(1)" },
        Valid() with { ImageUrl = "https://evil.com/1.jpg" }, // D-100
        Valid() with { PrepMinutes = 0 },
        Valid() with { PrepMinutes = 1441 },
        Valid() with { Effort = "Impossible" },
        Valid() with { Meals = "Brunch" },
        Valid() with { Meals = "8" }
    };

    [Theory]
    [MemberData(nameof(InvalidDishes), DisableDiscoveryEnumeration = true)]
    public async Task Create_Invalid_Returns400(object dish) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _admin.PostAsJsonAsync(Url, dish)).StatusCode);

    [Fact]
    public async Task Create_InvalidVideoUrl_Returns400() => Assert.Equal(
        HttpStatusCode.BadRequest,
        (await _admin.PostAsJsonAsync(Url, Valid() with { VideoUrl = "https://youtube.com.evil.com" })).StatusCode);

    [Fact]
    public async Task Update_ChangesDishAndSearchText()
    {
        var id = await PendingDishAsync();

        var response = await _admin.PutAsJsonAsync($"{Url}/{id}", Valid() with { NameAr = "ملوخية", VideoUrl = "" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var dish = await GetAsync(id);
        Assert.Equal("ملوخية", dish.NameAr);
        Assert.Null(dish.VideoUrl);
        Assert.Equal("PendingReview", dish.Status);
        Assert.Equal("ملوخيه koshari", await SearchTextAsync(id));
    }

    [Fact]
    public async Task Update_Pending_CanStillHaveNoArabicName()
    {
        var id = await PendingDishAsync();

        var response = await _admin.PutAsJsonAsync($"{Url}/{id}", Valid() with { NameAr = null });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Update_PublishedWithoutNameAr_Returns400()
    {
        var id = await PendingDishAsync("كشري");
        await PostAsync(id, "publish");

        var response = await _admin.PutAsJsonAsync($"{Url}/{id}", Valid() with { NameAr = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("كشري", (await GetAsync(id)).NameAr);
    }

    [Fact]
    public async Task Publish_WithoutNameAr_Returns400()
    {
        var id = await PendingDishAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(id, "publish")).StatusCode);
        Assert.Equal("PendingReview", (await GetAsync(id)).Status);
    }

    [Fact]
    public async Task Reject_ReturnToReview_ThenPublish()
    {
        var id = await PendingDishAsync("كشري");

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(id, "reject")).StatusCode);
        Assert.Equal("Rejected", (await GetAsync(id)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync(id, "publish")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(id, "return-to-review")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await PostAsync(id, "publish")).StatusCode);
        Assert.Equal("Published", (await GetAsync(id)).Status);
    }

    [Fact]
    public async Task List_FiltersByStatus_AndPages()
    {
        for (var i = 0; i < 3; i++)
            await PendingDishAsync();

        var first = await ListAsync("?status=PendingReview&page=1&pageSize=2");
        var second = await ListAsync("?status=PendingReview&page=2&pageSize=2");

        Assert.Equal(2, first.Items.Count);
        Assert.True(first.TotalCount >= 3);
        Assert.All(first.Items.Concat(second.Items), d => Assert.Equal("PendingReview", d.Status));
        Assert.Empty(first.Items.Select(d => d.Id).Intersect(second.Items.Select(d => d.Id)));
    }

    [Theory]
    [InlineData("?page=0&pageSize=0", 1, 1)]
    [InlineData("?page=-5&pageSize=500", 1, 50)]
    [InlineData("", 1, 20)]
    public async Task List_OutOfRangePaging_IsClamped(string query, int page, int pageSize)
    {
        var result = await ListAsync(query);

        Assert.Equal((page, pageSize), (result.Page, result.PageSize));
    }

    [Fact]
    public async Task List_HugePage_ReturnsLastPage()
    {
        // int.MaxValue also checks that "rows to skip" does not overflow.
        var result = await ListAsync($"?page={int.MaxValue}");

        Assert.Equal(Math.Max(1, (result.TotalCount + result.PageSize - 1) / result.PageSize), result.Page);
    }

    [Fact]
    public async Task UnknownDish_Returns404()
    {
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await _admin.GetAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _admin.PutAsJsonAsync($"{Url}/{id}", Valid())).StatusCode);
        foreach (var action in new[] { "publish", "reject", "return-to-review" })
            Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(id, action)).StatusCode);
    }

    [Fact]
    public Task AdminEndpoints_AsUser_Return403() => AssertAllReturnAsync(Roles.User, HttpStatusCode.Forbidden);

    [Fact]
    public Task AdminEndpoints_Anonymous_Return401() => AssertAllReturnAsync(null, HttpStatusCode.Unauthorized);

    private async Task AssertAllReturnAsync(string? role, HttpStatusCode expected)
    {
        var client = factory.CreateClientAs(role);
        var id = Guid.NewGuid();

        Assert.Equal(expected, (await client.GetAsync(Url)).StatusCode);
        Assert.Equal(expected, (await client.GetAsync($"{Url}/{id}")).StatusCode);
        Assert.Equal(expected, (await client.PostAsJsonAsync(Url, Valid())).StatusCode);
        Assert.Equal(expected, (await client.PutAsJsonAsync($"{Url}/{id}", Valid())).StatusCode);
        foreach (var action in new[] { "publish", "reject", "return-to-review" })
            Assert.Equal(expected, (await client.PostAsync($"{Url}/{id}/{action}", null)).StatusCode);
    }

    /// <summary>What a client sends as JSON. Effort is plain text, so invalid values can be tested too.</summary>
    private record DishBody(
        string? NameAr, string NameEn, string? InstructionsAr, int CuisineId,
        string? VideoUrl, string? ImageUrl, int? PrepMinutes, string? Effort, string Meals = "None");

    // 52 is Egypt in CuisineSeed.
    private static DishBody Valid() => new("كشري", "Koshari", null, 52, null, null, null, null);

    private async Task<Guid> PendingDishAsync(string? nameAr = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dish = new Dish { NameAr = nameAr, NameEn = "Koshari", CuisineId = 52, CreatedAtUtc = DateTime.UtcNow };
        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        return dish.Id;
    }

    private async Task<string> SearchTextAsync(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Dishes.SingleAsync(d => d.Id == id)).SearchText;
    }

    private Task<HttpResponseMessage> PostAsync(Guid id, string action) =>
        _admin.PostAsync($"{Url}/{id}/{action}", null);

    private async Task<AdminDishDto> GetAsync(Guid id) =>
        (await _admin.GetFromJsonAsync<AdminDishDto>($"{Url}/{id}"))!;

    private async Task<PagedResult<AdminDishDto>> ListAsync(string query) =>
        (await _admin.GetFromJsonAsync<PagedResult<AdminDishDto>>(Url + query))!;
}
