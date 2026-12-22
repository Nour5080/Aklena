using System.Net;
using System.Net.Http.Json;
using Aklena.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using static Aklena.Api.Tests.Infrastructure.TestAddress;

namespace Aklena.Api.Tests;

/// <summary>In production a proxy takes the https request and passes it on as http, with the real address in a header (D-96).</summary>
[Collection(ApiCollection.Name)]
public class BehindProxyTests(ApiFactory factory)
{
    private const string Proxy = "10.9.0.1";
    private const string Stranger = "203.0.113.7";

    [Fact]
    public async Task TwoVisitorsBehindTheProxy_HaveTheirOwnCounts()
    {
        using var api = Production();
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(api, Proxy, "198.51.100.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await LoginAsync(api, Proxy, "198.51.100.1"));

        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(api, Proxy, "198.51.100.2"));
    }

    [Fact] // Otherwise a script writes a new address in each request and has no limit.
    public async Task HeaderFromAnyoneElse_IsIgnored()
    {
        using var api = Production(https: false);
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(api, Stranger, "198.51.100.1"));

        Assert.Equal(HttpStatusCode.TooManyRequests, await LoginAsync(api, Stranger, "198.51.100.2"));
    }

    [Theory] // The proxy adds the real address after whatever the visitor wrote.
    [InlineData(false)]
    [InlineData(true)] // the host turned on ASP.NET Core's own reading: reading twice would reach the visitor's text
    public async Task AddressWrittenByTheVisitor_IsNotUsed(bool hostReadsHeaders)
    {
        using var api = Production(hostReadsHeaders: hostReadsHeaders, network: "0.0.0.0/0");
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(api, Proxy, "1.1.1.1, 198.51.100.1"));

        Assert.Equal(HttpStatusCode.TooManyRequests, await LoginAsync(api, Proxy, "2.2.2.2, 198.51.100.1"));
    }

    [Fact]
    public async Task Http_IsRedirectedToHttps()
    {
        using var api = Production();

        var response = await SendAsync(api, Proxy, "http");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https://api.test/api/cuisines", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task HttpsAtTheProxy_IsAnswered_WithHsts()
    {
        using var api = Production();

        var response = await SendAsync(api, Proxy, "https");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("max-age=2592000", Assert.Single(response.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task HttpsWrittenByAnyoneElse_IsNotBelieved()
    {
        using var api = Production();

        Assert.Equal(HttpStatusCode.TemporaryRedirect, (await SendAsync(api, Stranger, "https")).StatusCode);
    }

    [Fact] // The host asks over http from inside; a redirect would look like a broken API.
    public async Task Health_IsNotRedirected()
    {
        using var api = Production();

        Assert.Equal(HttpStatusCode.OK, (await Client(api, Proxy).GetAsync("/health")).StatusCode);
    }

    /// <summary>One login a minute for each address. With https off it runs as Development, which has no redirect.</summary>
    private WebApplicationFactory<Program> Production(
        bool https = true, bool hostReadsHeaders = false, string network = "10.9.0.0/24") =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(https ? "Production" : "Development");
            builder.UseSetting("AllowedHosts", "api.test");
            builder.UseSetting("Proxy:Networks:0", network);
            builder.UseSetting("RateLimits:AuthPerMinute", "1");
            if (hostReadsHeaders)
                builder.UseSetting("ForwardedHeaders_Enabled", "true"); // ASPNETCORE_FORWARDEDHEADERS_ENABLED
            builder.ConfigureTestServices(services =>
                services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter, AddressFromHeader>())); // before the host's own
        });

    private static HttpClient Client(WebApplicationFactory<Program> api, string address)
    {
        // Not localhost: HSTS leaves it out.
        var client = api.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("http://api.test")
        });
        client.DefaultRequestHeaders.Add(Header, address);
        return client;
    }

    private static Task<HttpResponseMessage> SendAsync(WebApplicationFactory<Program> api, string address, string scheme)
    {
        var client = Client(api, address);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "198.51.100.1");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", scheme);
        return client.GetAsync("/api/cuisines");
    }

    private static async Task<HttpStatusCode> LoginAsync(WebApplicationFactory<Program> api, string address, string forwardedFor)
    {
        var client = Client(api, address);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        var login = new { email = "nobody@test.local", password = "a-good-password" };
        return (await client.PostAsJsonAsync("/api/auth/login", login)).StatusCode;
    }
}
