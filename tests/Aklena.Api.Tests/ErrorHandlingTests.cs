using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class ErrorHandlingTests(ApiFactory factory) : IDisposable
{
    private readonly WebApplicationFactory<Program> _api = factory.WithWebHostBuilder(builder =>
        builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ErrorsController).Assembly)));

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task DomainException_MapsTo400ProblemDetails() =>
        await AssertProblemAsync("/test-errors/domain", HttpStatusCode.BadRequest, "A rule was broken.");

    [Fact]
    public async Task NotFoundException_MapsTo404ProblemDetails() =>
        await AssertProblemAsync("/test-errors/not-found", HttpStatusCode.NotFound, "Dish not found.");

    [Fact]
    public async Task UpstreamUnavailable_MapsTo502WithoutInnerDetails()
    {
        var body = await AssertProblemAsync(
            "/test-errors/upstream", HttpStatusCode.BadGateway, "TheMealDB is not available.");

        Assert.DoesNotContain("secret", body);
    }

    [Fact]
    public async Task Unhandled_MapsTo500WithoutDetails()
    {
        var body = await AssertProblemAsync("/test-errors/unhandled", HttpStatusCode.InternalServerError, null);

        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
    }

    [Fact]
    public async Task UnknownRoute_Returns404ProblemDetails() =>
        await AssertProblemAsync("/no-such-route", HttpStatusCode.NotFound, null);

    [Fact]
    public async Task AdminOnly_WithoutToken_Returns401ProblemDetails() =>
        await AssertProblemAsync("/test-errors/admin-only", HttpStatusCode.Unauthorized, null);

    [Fact]
    public async Task AdminOnly_WithUserToken_Returns403ProblemDetails() =>
        await AssertProblemAsync("/test-errors/admin-only", HttpStatusCode.Forbidden, null, Roles.User);

    [Fact]
    public async Task AdminOnly_WithAdminToken_IsAllowed()
    {
        var response = await GetAsync("/test-errors/admin-only", Roles.Admin);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task<string> AssertProblemAsync(
        string url, HttpStatusCode status, string? detail, string? role = null)
    {
        var response = await GetAsync(url, role);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)status, problem!.Status);
        Assert.False(string.IsNullOrEmpty(problem.Title));
        Assert.Equal(detail, problem.Detail);
        return await response.Content.ReadAsStringAsync();
    }

    private async Task<HttpResponseMessage> GetAsync(string url, string? role)
    {
        var client = _api.CreateClient();
        if (role is not null)
        {
            var token = _api.Services.GetRequiredService<JwtTokenService>().Create(Guid.NewGuid(), [role]);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        }

        return await client.GetAsync(url);
    }
}
