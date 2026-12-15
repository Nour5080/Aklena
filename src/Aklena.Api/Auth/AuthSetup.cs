using Aklena.Api.Hubs;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aklena.Api.Auth;

public static class AuthSetup
{
    public const int MinPasswordLength = 8;

    /// <summary>The scheme for party guest tokens (D-58). Only the PartyMember policy uses it.</summary>
    public const string GuestScheme = "PartyGuest";

    /// <summary>The scheme for hub tokens (D-75). Only the PartyHub policy uses it.</summary>
    public const string HubScheme = "PartyHub";

    /// <summary>Party endpoints: a user token or a guest token (D-58).</summary>
    public const string PartyMemberPolicy = "PartyMember";

    /// <summary>The hub: a hub token only, because it arrives in the URL (D-75).</summary>
    public const string PartyHubPolicy = "PartyHub";

    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.Section))
            .Validate(jwt => jwt.HasStrongKey, "Jwt:Key must be at least 32 bytes. Set it with: dotnet user-secrets.")
            .ValidateOnStart();
        services.AddSingleton<JwtTokenService>();
        services.AddSingleton<GuestTokenService>();
        services.AddSingleton<HubTokenService>();

        services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.Section));
        services.AddScoped<AdminSeeder>();

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // Length matters more than symbols (D-36).
                options.Password.RequiredLength = MinPasswordLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // All addresses together. One address is stopped after 5 by LoginGate (D-73).
                options.Lockout.MaxFailedAccessAttempts = 50;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

        // The default scheme is the only one [Authorize] uses, so guest tokens never reach user endpoints.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer().AddJwtBearer(GuestScheme).AddJwtBearer(HubScheme);
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Keep the claim names as they are in the token: "sub" and "role".
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtOptions.Issuer,
                    ValidAudience = JwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.Value.KeyBytes),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = JwtOptions.RoleClaim
                };
                bearer.Events = new JwtBearerEvents { OnTokenValidated = RejectCancelledTokenAsync };
            });
        services.AddOptions<JwtBearerOptions>(GuestScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtOptions.Issuer,
                    ValidAudience = GuestTokenService.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.Value.KeyBytes),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    // Guests have no "sub": User.Id() fails loudly for them instead of reading another claim.
                    NameClaimType = JwtRegisteredClaimNames.Sub
                };
            });
        services.AddOptions<JwtBearerOptions>(HubScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtOptions.Issuer,
                    ValidAudience = HubTokenService.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.Value.KeyBytes),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    ClockSkew = TimeSpan.Zero // the default adds 5 minutes to a token of one minute
                };
                bearer.Events = new JwtBearerEvents { OnMessageReceived = ReadHubTokenFromQuery };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(PartyMemberPolicy, policy => policy
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, GuestScheme)
                .RequireAuthenticatedUser())
            .AddPolicy(PartyHubPolicy, policy => policy
                .AddAuthenticationSchemes(HubScheme)
                .RequireAuthenticatedUser());

        return services;
    }

    /// <summary>
    /// The signature and the date are right, but the user may have logged out of all devices since, or the account
    /// may be gone (D-75). A database error is not caught: it is a 500, not a reason to log everyone out.
    /// </summary>
    private static async Task RejectCancelledTokenAsync(TokenValidatedContext context)
    {
        var userId = context.Principal!.Id();
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        // Not cancelled when the browser leaves: it is one row by its key, and JwtBearer logs a cancelled query as an error.
        var stamp = await db.Users.Where(u => u.Id == userId).Select(u => u.SecurityStamp)
            .SingleOrDefaultAsync(CancellationToken.None);

        if (stamp is null || context.Principal!.FindFirst(JwtTokenService.StampClaim)?.Value != JwtTokenService.HashOf(stamp))
            context.Fail("The token was cancelled.");
    }

    /// <summary>
    /// Browsers cannot send headers on a WebSocket, so the party hub, and only the hub, reads its token from
    /// the query string (D-62, D-75). Every other path ignores access_token: query strings end up in logs.
    /// </summary>
    private static Task ReadHubTokenFromQuery(MessageReceivedContext context)
    {
        if (context.Request.Path.StartsWithSegments(PartyHub.Path) &&
            context.Request.Query.TryGetValue("access_token", out var token))
            context.Token = token;

        return Task.CompletedTask;
    }
}
