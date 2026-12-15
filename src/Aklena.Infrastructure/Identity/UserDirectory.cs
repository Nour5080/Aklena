using Aklena.Application.Abstractions;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Infrastructure.Identity;

public class UserDirectory(AppDbContext db) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, string>> DisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0)
            return new Dictionary<Guid, string>();

        var ids = userIds.Distinct().ToList();
        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
    }

    public Task<bool> AnyHasNameAsync(IReadOnlyCollection<Guid> userIds, string displayName, CancellationToken ct) =>
        db.Users.AnyAsync(u => userIds.Contains(u.Id) && u.DisplayName == displayName, ct);
}
