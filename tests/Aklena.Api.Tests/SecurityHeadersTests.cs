using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;

namespace Aklena.Api.Tests;

/// <summary>What every answer tells the browser, and which names the API answers to (D-107).</summary>
[Collection(ApiCollection.Name)]
public class SecurityHeadersTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/api/cuisines", HttpStatusCode.OK)]
    [InlineData("/api/cart", HttpStatusCode.Unauthorized)]
    [InlineData("/no-such-page", HttpStatusCode.NotFound)]
    public async Task EveryAnswer_HasTheHeaders(string url, HttpStatusCode expected)
    {
        var response = await factory.CreateClient().GetAsync(url);

        Assert.Equal(expected, response.StatusCode);
        AssertHeaders(response);
    }

    [Fact] // The error handler empties the answer first, headers too.
    public async Task ServerError_HasTheHeaders()
    {
        using var api = factory.WithBeforeSave(_ => throw new InvalidOperationException("broken on purpose"));

        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = $"{Guid.NewGuid():N}@test.local", password = "a-good-password", displayName = "Test" });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        AssertHeaders(response);
    }

    [Theory]
    [InlineData("localhost", HttpStatusCode.OK)]
    [InlineData("127.0.0.1", HttpStatusCode.OK)]
    [InlineData("evil.example", HttpStatusCode.BadRequest)]
    public async Task HostName_ByDefault_IsThisComputerOnly(string host, HttpStatusCode expected) =>
        Assert.Equal(expected, await GetFromAsync(factory.CreateClient(), host));

    [Fact]
    public async Task HostName_FromTheSetting_IsTheOnlyOne()
    {
        using var api = factory.WithWebHostBuilder(builder => builder.UseSetting("AllowedHosts", "aklena.example"));

        Assert.Equal(HttpStatusCode.OK, await GetFromAsync(api.CreateClient(), "aklena.example"));
        Assert.Equal(HttpStatusCode.BadRequest, await GetFromAsync(api.CreateClient(), "evil.example"));
        Assert.Equal(HttpStatusCode.BadRequest, await GetFromAsync(api.CreateClient(), "aklena.example.evil.example"));
    }

    private static async Task<HttpStatusCode> GetFromAsync(HttpClient client, string host)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/cuisines");
        request.Headers.Host = host;
        return (await client.SendAsync(request)).StatusCode;
    }

    private static void AssertHeaders(HttpResponseMessage response)
    {
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'",
            Assert.Single(response.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }
}
