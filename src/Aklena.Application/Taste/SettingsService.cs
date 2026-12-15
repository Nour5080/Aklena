using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Application.Taste.Dtos;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

public class SettingsService(IAppDbContext db)
{
    /// <summary>A user who never saved settings gets the defaults.</summary>
    public async Task<SettingsDto> GetAsync(Guid userId, CancellationToken ct) =>
        new(await CooldownDaysAsync(userId, ct));

    /// <summary>The cooldown used for ranking; also used by the catalog in Task 2.5.</summary>
    public async Task<int> CooldownDaysAsync(Guid userId, CancellationToken ct) =>
        await db.UserSettings.Where(s => s.UserId == userId).Select(s => (int?)s.CooldownDays).SingleOrDefaultAsync(ct)
        ?? UserSettings.DefaultCooldownDays;

    public Task UpdateAsync(Guid userId, int cooldownDays, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        var settings = await db.UserSettings.SingleOrDefaultAsync(s => s.UserId == userId, ct);
        if (settings is null)
        {
            settings = new UserSettings { UserId = userId };
            db.UserSettings.Add(settings);
        }

        settings.CooldownDays = cooldownDays;
        await db.SaveChangesAsync(ct);
    });
}
