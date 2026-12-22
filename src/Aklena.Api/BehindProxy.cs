using Microsoft.AspNetCore.HttpOverrides;

namespace Aklena.Api;

/// <summary>
/// In production a proxy takes the https request and passes it on as http. It writes the visitor's address and
/// "https" in headers, and those are believed only when they come from the proxy (D-96).
/// </summary>
public static class BehindProxy
{
    public static IServiceCollection AddProxyHeaders(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // This machine is trusted by default. A wrong text here stops the API when it starts.
            foreach (var network in configuration.GetSection("Proxy:Networks").Get<string[]>() ?? [])
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

    public static void UseProxyHeaders(this WebApplication app)
    {
        // With ASPNETCORE_FORWARDEDHEADERS_ENABLED, ASP.NET Core has already read them. A second reading would take
        // the next address in the header, and that one is written by the visitor.
        if (!app.Configuration.GetValue<bool>("ForwardedHeaders_Enabled"))
            app.UseForwardedHeaders();
    }

    /// <summary>Everything but /health: the host asks it over http, from inside.</summary>
    public static void UseHttpsOnly(this WebApplication app)
    {
        app.UseHsts();
        app.UseWhen(context => !context.Request.Path.StartsWithSegments("/health"), api => api.UseHttpsRedirection());
    }
}
