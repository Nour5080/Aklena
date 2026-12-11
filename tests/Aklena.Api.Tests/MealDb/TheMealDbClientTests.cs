using System.Net;
using System.Text;
using Aklena.Application.Common;
using Aklena.Infrastructure.MealDb;

namespace Aklena.Api.Tests.MealDb;

public class TheMealDbClientTests
{
    [Fact]
    public async Task GetMealIds_ParsesList()
    {
        var handler = new FakeHandler("""{"meals":[{"strMeal":"A","idMeal":"1"},{"strMeal":"B","idMeal":"2"}]}""");

        var ids = await Client(handler).GetMealIdsByAreaAsync("Saudi Arabia", default);

        Assert.Equal(["1", "2"], ids);
        Assert.Equal("https://meals.test/api/filter.php?a=Saudi%20Arabia", handler.RequestedUrl);
    }

    [Fact]
    public async Task GetMealIds_NullMeals_ReturnsEmpty()
    {
        var ids = await Client(new FakeHandler("""{"meals":null}""")).GetMealIdsByAreaAsync("Nowhere", default);

        Assert.Empty(ids);
    }

    [Fact]
    public async Task GetMeal_MapsFields()
    {
        var handler = new FakeHandler("""
            {"meals":[{"idMeal":"53031","strMeal":"Egyptian Fatteh","strArea":null,"strCountry":"Egypt",
            "strInstructions":"Take pita bread.","strMealThumb":"https://img.test/1.jpg",
            "strYoutube":"https://www.youtube.com/watch?v=abc"}]}
            """);

        var meal = await Client(handler).GetMealAsync("53031", default);

        Assert.Equal("https://meals.test/api/lookup.php?i=53031", handler.RequestedUrl);
        Assert.NotNull(meal);
        Assert.Equal("53031", meal.Id);
        Assert.Equal("Egyptian Fatteh", meal.Name);
        Assert.Equal("Egypt", meal.Area);
        Assert.Equal("Take pita bread.", meal.Instructions);
        Assert.Equal("https://img.test/1.jpg", meal.ImageUrl);
        Assert.Equal("https://www.youtube.com/watch?v=abc", meal.YoutubeUrl);
    }

    [Fact]
    public async Task GetMeal_BlankFields_BecomeNull()
    {
        var handler = new FakeHandler("""
            {"meals":[{"idMeal":"1","strMeal":"A","strCountry":"Egypt","strInstructions":"","strMealThumb":" ","strYoutube":""}]}
            """);

        var meal = await Client(handler).GetMealAsync("1", default);

        Assert.Null(meal!.Instructions);
        Assert.Null(meal.ImageUrl);
        Assert.Null(meal.YoutubeUrl);
    }

    [Fact]
    public async Task GetMeal_NotFound_ReturnsNull()
    {
        Assert.Null(await Client(new FakeHandler("""{"meals":null}""")).GetMealAsync("1", default));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task ServerError_ThrowsUpstreamUnavailable(HttpStatusCode status)
    {
        var client = Client(new FakeHandler("", status));

        await Assert.ThrowsAsync<UpstreamUnavailableException>(() => client.GetMealIdsByAreaAsync("Egypt", default));
    }

    [Theory]
    [InlineData("<html>Maintenance</html>")]
    [InlineData("""{"meals":"no data found"}""")]
    [InlineData("""{"meals":[{"idMeal":"1","strMeal":null}]}""")]
    public async Task UnexpectedBody_ThrowsUpstreamUnavailable(string body)
    {
        await Assert.ThrowsAsync<UpstreamUnavailableException>(
            () => Client(new FakeHandler(body)).GetMealAsync("1", default));
    }

    [Fact]
    public async Task NetworkError_ThrowsUpstreamUnavailable()
    {
        var client = Client(new FakeHandler(new HttpRequestException("connection refused")));

        await Assert.ThrowsAsync<UpstreamUnavailableException>(() => client.GetMealAsync("1", default));
    }

    [Fact]
    public async Task Timeout_ThrowsUpstreamUnavailable()
    {
        // HttpClient reports its own timeout as a cancellation.
        var client = Client(new FakeHandler(new TaskCanceledException("timeout", new TimeoutException())));

        await Assert.ThrowsAsync<UpstreamUnavailableException>(() => client.GetMealAsync("1", default));
    }

    [Fact]
    public async Task CallerCancels_StaysACancellation()
    {
        var client = Client(new FakeHandler("""{"meals":null}"""));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetMealAsync("1", new CancellationToken(canceled: true)));
    }

    private static TheMealDbClient Client(FakeHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://meals.test/api/") });

    private class FakeHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        private readonly Exception? _error;

        public FakeHandler(Exception error) : this("") => _error = error;

        public string? RequestedUrl { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            RequestedUrl = request.RequestUri!.AbsoluteUri;
            return _error is null
                ? Task.FromResult(new HttpResponseMessage(status)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                })
                : Task.FromException<HttpResponseMessage>(_error);
        }
    }
}
