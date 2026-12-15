using System.Threading.RateLimiting;

namespace Aklena.Api.Limits;

/// <summary>
/// Lets one password check per account run at a time (D-72). Checks running together read the same count of wrong
/// passwords and lose each other's, so many guesses sent at once counted as one and the lockout (D-36) came late.
/// </summary>
public sealed class LoginGate : IDisposable
{
    private const int MaxWaiting = 10;

    private readonly PartitionedRateLimiter<Guid> _limiter = PartitionedRateLimiter.Create<Guid, Guid>(userId =>
        RateLimitPartition.GetConcurrencyLimiter(userId, _ => new ConcurrencyLimiterOptions
        {
            PermitLimit = 1,
            QueueLimit = MaxWaiting
        }));

    /// <summary>Waits for the turn; dispose the lease to let the next one in. Not acquired = too many are waiting.</summary>
    public ValueTask<RateLimitLease> EnterAsync(Guid userId, CancellationToken ct) =>
        _limiter.AcquireAsync(userId, cancellationToken: ct);

    public void Dispose() => _limiter.Dispose();
}
