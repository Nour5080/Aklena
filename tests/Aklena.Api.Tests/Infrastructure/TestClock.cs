using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>
/// A clock the test can move forward. It starts at the real time, so tokens and timestamps stay realistic.
/// Only for short moves (the 30 s undo): token checks still use the real clock.
/// </summary>
public class TestClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}

public static class TestClockExtensions
{
    /// <summary>
    /// A second API host on the same test database that uses <paramref name="clock"/>.
    /// The shared ApiFactory keeps the real clock, so other tests are not affected.
    /// </summary>
    public static WebApplicationFactory<Program> WithClock(this ApiFactory factory, TestClock clock) =>
        factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
}
