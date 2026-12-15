using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Two requests at the same instant, without depending on timing.</summary>
public static class RacingSave
{
    /// <summary>The API, with <paramref name="action"/> run once just before its next save: a request racing this one.</summary>
    public static WebApplicationFactory<Program> WithBeforeSave(
        this WebApplicationFactory<Program> source, Func<WebApplicationFactory<Program>, Task> action)
    {
        WebApplicationFactory<Program>? api = null;
        var interceptor = new BeforeSave(() => action(api!));
        api = source.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(interceptor))));
        return api;
    }

    /// <summary>A client of the racing API with the same token as <paramref name="client"/>.</summary>
    public static HttpClient SameCaller(this WebApplicationFactory<Program> api, HttpClient client)
    {
        var same = api.CreateClient();
        same.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        return same;
    }

    private sealed class BeforeSave(Func<Task> action) : SaveChangesInterceptor
    {
        private Func<Task>? _action = action;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            // Once only: the racing save itself goes through this interceptor too.
            if (Interlocked.Exchange(ref _action, null) is { } run)
                await run();
            return result;
        }
    }
}
