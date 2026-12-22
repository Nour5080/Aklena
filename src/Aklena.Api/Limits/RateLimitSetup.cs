using System.Globalization;
using System.Threading.RateLimiting;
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
    private static readonly object OwnerKey = new();

    public static IServiceCollection AddRateLimits(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.Section));
        services.AddSingleton<LoginGate>();
        services.AddSingleton<RequestOwner>();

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
                PerMinute((string)context.Items[OwnerKey]!, Options(context).PerMinute));
            limiter.AddPolicy(AuthPolicy, context => PerMinute(ClientAddress.Of(context), Options(context).AuthPerMinute));
            limiter.AddPolicy(JoinPolicy, context => PerMinute(ClientAddress.Of(context), Options(context).JoinPerMinute));
        });
    }

    /// <summary>
    /// A family shares one address, so people with a token are counted by who they are. The limiter cannot wait
    /// for the token check itself, so it is done just before.
    /// </summary>
    public static void UseRateLimits(this WebApplication app)
    {
        var owner = app.Services.GetRequiredService<RequestOwner>();
        app.Use(async (context, next) =>
        {
            context.Items[OwnerKey] = await owner.OfAsync(context);
            await next(context);
        });
        app.UseRateLimiter();
    }

    private static RateLimitOptions Options(HttpContext context) =>
        context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

    private static RateLimitPartition<string> PerMinute(string key, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1)
        });
}
