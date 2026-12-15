using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Aklena.Api.Controllers;
using Aklena.Api.Tests.Infrastructure;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static Aklena.Api.Tests.Infrastructure.TestAddress;

namespace Aklena.Api.Tests;

/// <summary>
/// A refused password tells the caller nothing about the account, and tells us who tried (D-79).
/// Hashing is nearly all the time a login takes, so the tests count it: a stopwatch gives another answer every time.
/// </summary>
[Collection(ApiCollection.Name)]
public class RefusedPasswordTests(ApiFactory factory)
{
    private const string Right = "the-right-password";
    private const string Wrong = "some-wrong-password";

    private record Registered(Guid UserId);
    private record LoggedIn(string AccessToken);

    [Fact]
    public async Task Login_EmailWithoutAccount_TakesTheSameWork()
    {
        var hasher = new CountingHasher();
        using var api = With<IPasswordHasher<AppUser>>(hasher);
        var client = api.CreateClient();
        var (email, _) = await RegisterAsync(client);

        var withAccount = await HashesPerTryAsync(client, hasher, email);
        var without = await HashesPerTryAsync(client, hasher, NewEmail());

        Assert.Equal([1, 1, 1, 1, 1, 0], withAccount); // the sixth is stopped at the gate (D-73)
        Assert.Equal(withAccount, without);
    }

    [Fact] // An account's checks wait for each other (D-72), so without this two tries at once would tell.
    public async Task Login_EmailWithoutAccount_IsCheckedOneAtATime()
    {
        var hasher = new CountingHasher { Pause = TimeSpan.FromMilliseconds(200) };
        using var api = With<IPasswordHasher<AppUser>>(hasher);
        var client = api.CreateClient();
        var email = NewEmail();

        await Task.WhenAll(LoginAsync(client, email, Wrong), LoginAsync(client, email, Wrong));

        Assert.Equal(2, hasher.Count);
        Assert.Equal(1, hasher.MostAtOnce);
    }

    [Fact]
    public async Task Login_LockedAccount_TakesTheSameWork()
    {
        var hasher = new CountingHasher();
        using var api = With<IPasswordHasher<AppUser>>(hasher);
        var client = api.CreateClient();
        var (email, _) = await RegisterAsync(client);
        await LockAsync(email);
        var before = hasher.Count;

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Right)).StatusCode);

        Assert.Equal(1, hasher.Count - before);
    }

    [Theory] // SQL Server finds the account for these too, and each one must not give five new tries.
    [InlineData("{0} ")]
    [InlineData("{0}\U0001F600")] // an emoji
    [InlineData("\u200D{0}")] // an invisible character
    public async Task Login_AnotherSpellingOfTheEmail_GivesNoNewTries(string spelling)
    {
        var client = factory.CreateClient();
        var (email, _) = await RegisterAsync(client);
        for (var i = 0; i < 5; i++)
            await LoginAsync(client, email, Wrong);

        var response = await LoginAsync(client, string.Format(spelling, email), Right);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_EmailInCapitalsWithASpaceAfterIt_Works()
    {
        var client = factory.CreateClient();
        var (email, _) = await RegisterAsync(client);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, $"{email.ToUpperInvariant()} ", Right)).StatusCode);
    }

    [Fact]
    public async Task Login_Refused_IsLoggedWithTheReason_TheAddress_AndTheAccount()
    {
        var log = new TestLog();
        using var api = With<ILoggerProvider>(log);
        var client = From(api, "203.0.113.7");
        var (email, userId) = await RegisterAsync(client);
        var unknown = NewEmail();

        await LoginAsync(client, unknown, Wrong);
        for (var i = 0; i < 5; i++)
            await LoginAsync(client, email, Wrong);
        await LoginAsync(client, email, Right);
        await LockAsync(email);
        await LoginAsync(From(api, "203.0.113.8"), email, Right);

        Assert.Equal(
        [
            "Password refused: no account has this email. Address 203.0.113.7, account none.",
            .. Enumerable.Repeat($"Password refused: wrong password. Address 203.0.113.7, account {userId}.", 5),
            $"Password refused: the address is blocked. Address 203.0.113.7, account {userId}.",
            $"Password refused: the account is locked. Address 203.0.113.8, account {userId}."
        ], Refusals(log));
        string[] secrets = [Right, Wrong, email, unknown];
        Assert.DoesNotContain(log.Lines, line => secrets.Any(s => line.Text.Contains(s, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task Login_TheWrongPasswordThatLocksTheAccount_SaysSoInTheLog()
    {
        var log = new TestLog();
        using var api = With<ILoggerProvider>(log);
        var client = From(api, "203.0.113.7");
        var (email, userId) = await RegisterAsync(client);
        await factory.QueryAsync(db => db.Users.Where(u => u.Email == email)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AccessFailedCount, 49)));

        await LoginAsync(client, email, Wrong);

        Assert.Equal(
            [$"Password refused: wrong password, the account is locked now. Address 203.0.113.7, account {userId}."],
            Refusals(log));
    }

    [Fact]
    public async Task RightPassword_WritesNoWarning()
    {
        var log = new TestLog();
        using var api = With<ILoggerProvider>(log);
        var client = api.CreateClient();
        var (email, _) = await RegisterAsync(client);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email, Right)).StatusCode);

        Assert.Empty(Refusals(log));
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentOne_IsLogged()
    {
        var log = new TestLog();
        using var api = With<ILoggerProvider>(log);
        var client = From(api, "203.0.113.7");
        var (email, userId) = await RegisterAsync(client);
        var login = await (await LoginAsync(client, email, Right)).Content.ReadFromJsonAsync<LoggedIn>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        await client.PostAsJsonAsync("/api/auth/change-password", new { currentPassword = Wrong, newPassword = "another-password" });

        Assert.Equal([$"Password refused: wrong password. Address 203.0.113.7, account {userId}."], Refusals(log));
    }

    private WebApplicationFactory<Program> With<TService>(TService service) where TService : class =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services
            .AddSingleton<IStartupFilter, AddressFromHeader>()
            .AddSingleton(service)));

    private static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    private static async Task<(string Email, Guid UserId)> RegisterAsync(HttpClient client)
    {
        var email = NewEmail();
        var response = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Right, displayName = "Test" });
        response.EnsureSuccessStatusCode();
        return (email, (await response.Content.ReadFromJsonAsync<Registered>())!.UserId);
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private Task<int> LockAsync(string email) => factory.QueryAsync(db => db.Users.Where(u => u.Email == email)
        .ExecuteUpdateAsync(set => set.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddMinutes(5))));

    private static async Task<List<int>> HashesPerTryAsync(HttpClient client, CountingHasher hasher, string email)
    {
        var hashes = new List<int>();
        for (var i = 0; i < 6; i++)
        {
            var before = hasher.Count;
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, email, Wrong)).StatusCode);
            hashes.Add(hasher.Count - before);
        }
        return hashes;
    }

    private static List<string> Refusals(TestLog log) => log.Lines
        .Where(line => line.Category == typeof(AuthController).FullName && line.Level == LogLevel.Warning)
        .Select(line => line.Text).ToList();

    /// <summary>The real hasher, which also counts its work, and how much of it ran at the same moment.</summary>
    private class CountingHasher : PasswordHasher<AppUser>
    {
        private readonly Lock _lock = new();
        private int _running;

        public TimeSpan Pause { get; init; }
        public int Count { get; private set; }
        public int MostAtOnce { get; private set; }

        public override string HashPassword(AppUser user, string password)
        {
            Start();
            try { return base.HashPassword(user, password); }
            finally { End(); }
        }

        public override PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        {
            Start();
            try { return base.VerifyHashedPassword(user, hashedPassword, providedPassword); }
            finally { End(); }
        }

        private void Start()
        {
            lock (_lock)
            {
                Count++;
                MostAtOnce = Math.Max(MostAtOnce, ++_running);
            }
            Thread.Sleep(Pause);
        }

        private void End()
        {
            lock (_lock)
                _running--;
        }
    }
}
