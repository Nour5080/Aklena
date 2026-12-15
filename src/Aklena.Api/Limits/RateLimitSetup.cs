using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Aklena.Infrastructure.Identity;
using Microsoft.Extensions.Options;

namespace Aklena.Api.Limits;

/// <summary>
/// Limits how many requests one person can send in a minute (D-72); over the limit is a 429. The counts are in
/// memory, so they are right for one server. Behind a proxy, forwarded headers must be on, or everyone shares
/// the proxy's address.
/// </summary>
public static class RateLimitSetup
{
    public const string AuthPolicy = "Auth";
    public const string JoinPolicy = "Join";

    public static IServiceCollection AddRateLimits(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.Section));
        services.AddSingleton<LoginGate>();

        return services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };

            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                PerMinute(Person(context), Options(context).PerMinute));
            limiter.AddPolicy(AuthPolicy, context => PerMinute(Address(context), Options(context).AuthPerMinute));
            limiter.AddPolicy(JoinPolicy, context => PerMinute(Address(context), Options(context).JoinPerMinute));
        });
    }

    private static RateLimitOptions Options(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

    private static RateLimitPartition<string> PerMinute(string key, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1)
        });

    // A family shares one address, so people with a token are counted by who they are.
    private static string Person(HttpContext context) =>
        context.User.Identity?.Name is { } userId ? $"user:{userId}"
        : context.User.FindFirst(GuestTokenService.ParticipantClaim)?.Value is { } guestId ? $"guest:{guestId}"
        : $"address:{Address(context)}";

    private static string Address(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress;
        if (address is null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();

        // One home or server gets a whole /64 (the first 8 bytes) and can use any address in it.
        var network = address.GetAddressBytes();
        Array.Clear(network, 8, 8);
        return new IPAddress(network).ToString();
    }
}
