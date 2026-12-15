using System.Threading.RateLimiting;
using Microsoft.Extensions.Caching.Memory;

namespace Aklena.Api.Limits;

/// <summary>
/// Guards the password checks of one email. Only one check runs at a time (D-72): checks running together read the
/// same count of wrong passwords and lose each other's. And an address with 5 wrong passwords for an email cannot
/// try it for 5 minutes (D-73): blocking the address, not the account, so nobody can keep the owner out.
/// It does not know whether the email has an account, so it cannot give that away (D-79).
/// </summary>
/// <remarks>Emails are compared as they are: give every method the normalized one.</remarks>
public sealed class LoginGate(TimeProvider time) : IDisposable
{
    private const int MaxWaiting = 10;
    private const int MaxWrong = 5;
    private static readonly TimeSpan BlockedFor = TimeSpan.FromMinutes(5);

    private record WrongTries(int Count, DateTimeOffset Until);

    private readonly MemoryCache _wrong = new(new MemoryCacheOptions());

    private readonly PartitionedRateLimiter<string> _turns = PartitionedRateLimiter.Create<string, string>(email =>
        RateLimitPartition.GetConcurrencyLimiter(email, _ => new ConcurrencyLimiterOptions
        {
            PermitLimit = 1,
            QueueLimit = MaxWaiting
        }));

    /// <summary>
    /// Waits for the turn; dispose the lease to let the next one in. Not acquired = too many are waiting.
    /// The other methods are for the one who has the turn.
    /// </summary>
    public ValueTask<RateLimitLease> EnterAsync(string email, CancellationToken ct) =>
        _turns.AcquireAsync(email, cancellationToken: ct);

    public bool IsBlocked(string email, string address) => CountOf(email, address) >= MaxWrong;

    public void CountWrong(string email, string address) =>
        _wrong.Set(
            (email, address),
            new WrongTries(CountOf(email, address) + 1, time.GetUtcNow() + BlockedFor),
            BlockedFor); // the cache drops it by itself, so old ones do not pile up

    public void Forget(string email, string address) => _wrong.Remove((email, address));

    private int CountOf(string email, string address) =>
        _wrong.Get<WrongTries>((email, address)) is { } tries && tries.Until > time.GetUtcNow() ? tries.Count : 0;

    public void Dispose()
    {
        _turns.Dispose();
        _wrong.Dispose();
    }
}
