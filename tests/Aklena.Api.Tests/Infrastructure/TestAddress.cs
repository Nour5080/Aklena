using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>
/// The test server has no network, so requests have no address: the tests say which one. Only for an API that has
/// <see cref="AddressFromHeader"/> as an IStartupFilter.
/// </summary>
public static class TestAddress
{
    private const string Header = "X-Test-Address";

    public static HttpClient From(WebApplicationFactory<Program> api, string address)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add(Header, address);
        return client;
    }

    public class AddressFromHeader : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextStep) =>
            {
                if (context.Request.Headers.TryGetValue(Header, out var address))
                    context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
                return nextStep(context);
            });
            next(app);
        };
    }
}
