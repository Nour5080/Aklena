using System.Net;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests;

/// <summary>What is repeated after a failed save (D-74). That real conflicts are repeated is in the "AtOnce" tests.</summary>
[Collection(ApiCollection.Name)]
public class ConflictRetryTests(ApiFactory factory)
{
    /// <summary>The account is deleted just before the save: the party can never be saved.</summary>
    [Fact]
    public async Task Save_ThatCanNeverWork_IsTriedOnce()
    {
        var (userId, client) = await factory.CreateUserClientAsync();
        using var racing = factory.WithBeforeSave(_ =>
            factory.QueryAsync(db => db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync()));
        var failures = new SaveFailures();
        using var api = racing.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(failures))));

        var response = await api.SameCaller(client).PostAsync("/api/parties", null);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(1, failures.Count);
    }

    private sealed class SaveFailures : SaveChangesInterceptor
    {
        private int _count;

        public int Count => _count;

        public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _count);
            return Task.CompletedTask;
        }
    }
}
