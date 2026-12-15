using Aklena.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Common;

internal static class ConflictRetry
{
    private const int MaxAttempts = 15; // enough for a full party (20) acting at once; normally 1 or 2

    /// <summary>
    /// When someone else changed the same data (or stored the same row) between our read and our save, nothing of
    /// ours was saved. Read again and repeat, so the normal rules answer on the new data: 409 party full or closed,
    /// 204 already added (D-65). A different database problem would fail every time, so it is not repeated (D-74).
    /// <paramref name="change"/> must read everything it needs itself, because it can run more than once.
    /// </summary>
    public static async Task<T> RepeatOnConflictAsync<T>(this IAppDbContext db, Func<Task<T>> change)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await change();
            }
            catch (DbUpdateException e) when (attempt < MaxAttempts && db.IsConflict(e))
            {
                db.ChangeTracker.Clear(); // forget the failed change and the old data
                await Task.Delay(Random.Shared.Next(10 * attempt)); // so the same requests do not clash again
            }
        }
    }

    public static Task RepeatOnConflictAsync(this IAppDbContext db, Func<Task> change) => db.RepeatOnConflictAsync(async () =>
    {
        await change();
        return true;
    });
}
