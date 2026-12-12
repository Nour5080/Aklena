using Aklena.Application.Abstractions;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>Loads one user's ranking inputs. Only that user's rows are read.</summary>
public class TasteSignals(IAppDbContext db, SettingsService settings)
{
    public record UserTaste(IReadOnlyDictionary<Guid, DishSignals> Signals, int CooldownDays)
    {
        public DishSignals For(Guid dishId) => Signals.GetValueOrDefault(dishId, DishSignals.None);
    }

    /// <summary>Three small queries over the user's own rows; dishes with no data use DishSignals.None.</summary>
    public async Task<UserTaste> LoadAsync(Guid userId, CancellationToken ct)
    {
        var reactions = await db.DishReactions
            .Where(r => r.UserId == userId)
            .ToDictionaryAsync(r => r.DishId, r => r.Liked, ct);
        var meals = await db.MealLogs
            .Where(m => m.UserId == userId)
            .GroupBy(m => m.DishId)
            .Select(g => new { DishId = g.Key, Count = g.Count(), Last = g.Max(m => m.EatenAtUtc) })
            .ToDictionaryAsync(m => m.DishId, ct);
        var interest = await db.DishInterests
            .Where(i => i.UserId == userId)
            .ToDictionaryAsync(i => i.DishId, i => i.Count, ct);

        var signals = reactions.Keys.Concat(meals.Keys).Concat(interest.Keys).Distinct().ToDictionary(
            id => id,
            id => new DishSignals(
                reactions.TryGetValue(id, out var liked) ? liked : null,
                meals.TryGetValue(id, out var meal) ? meal.Count : 0,
                interest.GetValueOrDefault(id),
                meal?.Last));

        return new UserTaste(signals, await settings.CooldownDaysAsync(userId, ct));
    }
}
