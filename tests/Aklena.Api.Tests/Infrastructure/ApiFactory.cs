using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Runs the API against the test database, which is recreated once per test run (D-25).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestDatabase = "Aklena_Tests";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting(
            "ConnectionStrings:Default",
            $@"Server=(localdb)\MSSQLLocalDB;Database={TestDatabase};Trusted_Connection=True;TrustServerCertificate=True");

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Safety: never drop anything but the test database.
        var database = db.Database.GetDbConnection().Database;
        if (database != TestDatabase)
            throw new InvalidOperationException($"Refusing to recreate database '{database}'.");

        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

/// <summary>Test classes in this collection share one ApiFactory and never run in parallel.</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
