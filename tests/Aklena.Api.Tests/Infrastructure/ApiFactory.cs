using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Runs the API against the test database, which is recreated once per test run (D-25).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Test-only values. Real ones live in user-secrets.
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "test-admin-password";
    private const string JwtKey = "test-only-signing-key-not-used-anywhere-else";

    private const string TestDatabase = "Aklena_Tests";
    private const string ConnectionString =
        $@"Server=(localdb)\MSSQLLocalDB;Database={TestDatabase};Trusted_Connection=True;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("Admin:Email", AdminEmail);
        builder.UseSetting("Admin:Password", AdminPassword);

        // Every test comes from the same "address", so the real limits would stop them. AbuseLimitsTests sets its own.
        builder.UseSetting("RateLimits:AuthPerMinute", "1000000");
        builder.UseSetting("RateLimits:JoinPerMinute", "1000000");
        builder.UseSetting("RateLimits:PerMinute", "1000000");
    }

    public async Task InitializeAsync()
    {
        // The API creates the admin when it starts, so the database must be ready before that.
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
        await using (var db = new AppDbContext(options))
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        // Safety: the API under test must never point at another database.
        using var scope = Services.CreateScope();
        var apiDatabase = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetDbConnection().Database;
        if (apiDatabase != TestDatabase)
            throw new InvalidOperationException($"Tests are pointing at database '{apiDatabase}'.");
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

/// <summary>Test classes in this collection share one ApiFactory and never run in parallel.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
