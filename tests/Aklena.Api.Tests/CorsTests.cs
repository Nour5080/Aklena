using System.Net;
using Aklena.Api.Tests.Infrastructure;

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

    private Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string url, string origin, Action<HttpRequestMessage>? change = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Origin", origin);
        change?.Invoke(request);
        return factory.CreateClient().SendAsync(request);
    }
}
