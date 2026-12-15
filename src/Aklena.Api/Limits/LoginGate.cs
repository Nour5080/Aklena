using System.Threading.RateLimiting;
using Microsoft.Extensions.Caching.Memory;

namespace Aklena.Api.Limits;

/// <summary>
/// Guards the password check of one account. Only one check runs at a time (D-72): checks running together read the
/// same count of wrong passwords and lose each other's. And an address with 5 wrong passwords for an account cannot
/// try it for 5 minutes (D-73): blocking the address, not the account, so nobody can keep the owner out.
/// </summary>
public sealed class LoginGate(TimeProvider time) : IDisposable
{
    private const int MaxWaiting = 10;
    private const int MaxWrong = 5;
    private static readonly TimeSpan BlockedFor = TimeSpan.FromMinutes(5);

    private record WrongTries(int Count, DateTimeOffset Until);

    private readonly MemoryCache _wrong = new(new MemoryCacheOptions());

    private readonly PartitionedRateLimiter<Guid> _turns = PartitionedRateLimiter.Create<Guid, Guid>(userId =>
        RateLimitPartition.GetConcurrencyLimiter(userId, _ => new ConcurrencyLimiterOptions
        {
            PermitLimit = 1,
            QueueLimit = MaxWaiting
        }));

    /// <summary>
    /// Waits for the turn; dispose the lease to let the next one in. Not acquired = too many are waiting.
    /// The other methods are for the one who has the turn.
    /// </summary>
    public ValueTask<RateLimitLease> EnterAsync(Guid userId, CancellationToken ct) =>
        _turns.AcquireAsync(userId, cancellationToken: ct);

    public bool IsBlocked(Guid userId, string address) => CountOf(userId, address) >= MaxWrong;

    public void CountWrong(Guid userId, string address) =>
        _wrong.Set(
            (userId, address),
            new WrongTries(CountOf(userId, address) + 1, time.GetUtcNow() + BlockedFor),
            BlockedFor); // the cache drops it by itself, so old ones do not pile up

    public void Forget(Guid userId, string address) => _wrong.Remove((userId, address));

    private int CountOf(Guid userId, string address) =>
        _wrong.Get<WrongTries>((userId, address)) is { } tries && tries.Until > time.GetUtcNow() ? tries.Count : 0;

    public void Dispose()
    {
        _turns.Dispose();
        _wrong.Dispose();
    }
}
