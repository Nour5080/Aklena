using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Application.Catalog.Dtos;
using Aklena.Application.Common;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class PublicCatalogTests(ApiFactory factory)
{
    // Ids from CuisineSeed.
    private const int Egypt = 52;
    private const int Japan = 92;

    private readonly HttpClient _client = factory.CreateClient();

    /// <summary>Marks this test's dishes, because all tests share one database.</summary>
    private readonly string _mark = Guid.NewGuid().ToString("N")[..12];

    [Fact]
    public async Task List_OnlyPublished()
    {
        var published = await DishAsync("منشور");
        await DishAsync("منتظر", status: DishStatus.PendingReview);
        await DishAsync("مرفوض", status: DishStatus.Rejected);

        var result = await ListAsync($"?search={_mark}");

        Assert.Equal(published, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task Publish_ThenVisibleInPublicList()
    {
        var id = await DishAsync("كشري", status: DishStatus.PendingReview);
        Assert.Empty((await ListAsync($"?search={_mark}")).Items);

        var response = await factory.CreateClientAs(Roles.Admin).PostAsync($"/api/admin/dishes/{id}/publish", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(id, Assert.Single((await ListAsync($"?search={_mark}")).Items).Id);
    }

    [Fact]
    public async Task List_IsOrderedByArabicName()
    {
        await DishAsync("ملوخية");
        await DishAsync("بصارة");
        await DishAsync("كشري");

        var names = (await ListAsync($"?search={_mark}")).Items.Select(d => d.NameAr);

        Assert.Equal(["بصارة", "كشري", "ملوخية"], names);
    }

    [Fact]
    public async Task Filter_ByRegion_Asian()
    {
        await DishAsync("كشري", Egypt);
        var sushi = await DishAsync("سوشي", Japan);

        var result = await ListAsync($"?search={_mark}&region=Asian");

        var dish = Assert.Single(result.Items);
        Assert.Equal(sushi, dish.Id);
        Assert.Equal("اليابان", dish.CuisineNameAr);
    }

    [Fact]
    public async Task Filter_ByCuisine()
    {
        var koshari = await DishAsync("كشري", Egypt);
        await DishAsync("سوشي", Japan);

        var result = await ListAsync($"?search={_mark}&cuisineId={Egypt}");

        Assert.Equal(koshari, Assert.Single(result.Items).Id);
    }

    [Theory]
    [InlineData("مكرونه")]
    [InlineData("مَكرونة")]
    [InlineData("اسكندراني")]
    [InlineData("أسكندرانى")]
    public async Task Search_IgnoresTaMarbutaAndHamza(string search)
    {
        var id = await DishAsync("مكرونة إسكندراني");

        var result = await ListAsync($"?search={Uri.EscapeDataString(search)}&pageSize=50");

        Assert.Contains(result.Items, d => d.Id == id);
    }

    [Fact]
    public async Task Search_English_CaseInsensitive()
    {
        var id = await DishAsync("كشري");

        var result = await ListAsync($"?search=DISH%20{_mark.ToUpperInvariant()}");

        Assert.Equal(id, Assert.Single(result.Items).Id);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("[a-z]")]
    public async Task Search_WildcardCharacters_AreLiteral(string search)
    {
        await DishAsync("كشري");

        Assert.Empty((await ListAsync($"?search={Uri.EscapeDataString(search)}")).Items);
    }

    [Fact]
    public async Task Details_Published_ReturnsDish()
    {
        var id = await DishAsync("سوشي", Japan);

        var dish = (await _client.GetFromJsonAsync<DishDetailsDto>($"/api/dishes/{id}"))!;

        Assert.Equal(("سوشي", "اليابان", "Asian"), (dish.NameAr, dish.CuisineNameAr, dish.Region));
    }

    [Theory]
    [InlineData(DishStatus.PendingReview)]
    [InlineData(DishStatus.Rejected)]
    public async Task Details_PendingDish_Returns404(DishStatus status)
    {
        var id = await DishAsync("كشري", status: status);

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/dishes/{id}")).StatusCode);
    }

    [Fact]
    public async Task PageSize_Over50_Clamped() => Assert.Equal(50, (await ListAsync("?pageSize=1000")).PageSize);

    [Fact]
    public async Task Page_PastTheEnd_ReturnsLastPage()
    {
        await DishAsync("أ");
        await DishAsync("ب");
        await DishAsync("ت");

        var result = await ListAsync($"?search={_mark}&pageSize=2&page=5");

        Assert.Equal(2, result.Page);
        Assert.Equal("ت", Assert.Single(result.Items).NameAr);
    }

    [Fact]
    public async Task Page_WhenNothingMatches_IsOne() =>
        Assert.Equal(1, (await ListAsync($"?search={_mark}&page=3")).Page);

    [Theory]
    [InlineData("?region=Mars")]
    [InlineData("?cuisineId=abc")]
    public async Task List_InvalidFilter_Returns400(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/api/dishes" + query)).StatusCode);

    [Fact]
    public async Task Cuisines_ReturnsAll()
    {
        var cuisines = (await _client.GetFromJsonAsync<List<CuisineDto>>("/api/cuisines"))!;

        Assert.Equal(195, cuisines.Count);
        Assert.Contains(new CuisineDto(Egypt, "مصر", "Egypt", "MiddleEastern"), cuisines);
    }

    [Fact]
    public async Task Cuisines_OnlyWithDishes_HidesEmptyOnes()
    {
        const int nepal = 124, niger = 128;
        await DishAsync("مومو", nepal);
        await DishAsync("منتظر", niger, DishStatus.PendingReview);

        var cuisines = (await _client.GetFromJsonAsync<List<CuisineDto>>("/api/cuisines?onlyWithDishes=true"))!;

        Assert.Contains(cuisines, c => c.Id == nepal);
        Assert.DoesNotContain(cuisines, c => c.Id == niger);
    }

    private async Task<Guid> DishAsync(
        string nameAr, int cuisineId = Egypt, DishStatus status = DishStatus.Published)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dish = new Dish
        {
            NameAr = nameAr, NameEn = $"Dish {_mark}", CuisineId = cuisineId, CreatedAtUtc = DateTime.UtcNow
        };
        if (status == DishStatus.Published)
            dish.Publish(DateTime.UtcNow);
        if (status == DishStatus.Rejected)
            dish.Reject();

        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        return dish.Id;
    }

    private async Task<PagedResult<DishSummaryDto>> ListAsync(string query) =>
        (await _client.GetFromJsonAsync<PagedResult<DishSummaryDto>>("/api/dishes" + query))!;
}
