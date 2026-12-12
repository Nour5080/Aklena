using System.Net;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Aklena.Api.Tests;

[Collection(ApiCollection.Name)]
public class CorsTests(ApiFactory factory)
{
    private const string ClientOrigin = "http://localhost:5173"; // from appsettings.Development.json

    [Theory]
    [InlineData("/api/dishes", HttpStatusCode.OK)]
    [InlineData("/api/dishes/00000000-0000-0000-0000-000000000000", HttpStatusCode.NotFound)] // thrown error
    [InlineData("/api/admin/dishes", HttpStatusCode.Unauthorized)]
    public async Task ClientOrigin_CanReadResponses_AndErrors(string url, HttpStatusCode status)
    {
        var response = await SendAsync(HttpMethod.Get, url, ClientOrigin);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(ClientOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task OtherOrigin_IsNotAllowed()
    {
        var response = await SendAsync(HttpMethod.Get, "/api/dishes", "https://evil.com");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_AllowsAuthorizationHeader()
    {
        var response = await SendAsync(HttpMethod.Options, "/api/admin/dishes", ClientOrigin, request =>
        {
            request.Headers.Add("Access-Control-Request-Method", "PUT");
            request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single());
    }

    [Fact]
    public async Task Development_DoesNotRedirectToHttps()
    {
        // The client calls the http address. A redirect would break CORS, so the https profile
        // (which knows the https port) must still answer on http in Development.
        using var api = factory.WithWebHostBuilder(builder => builder.UseSetting("https_port", "7264"));
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/admin/dishes");
        request.Headers.Add("Origin", ClientOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        var response = await api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false })
            .SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, string origin, Action<HttpRequestMessage>? change = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Origin", origin);
        change?.Invoke(request);
        return factory.CreateClient().SendAsync(request);
    }
}
