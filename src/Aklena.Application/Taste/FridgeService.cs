using Aklena.Application.Abstractions;
using Aklena.Application.Common;
using Aklena.Domain.Common;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Taste;

/// <summary>What the user has at home (D-49, D-82). Every query is limited to the caller's own rows.</summary>
public class FridgeService(IAppDbContext db, TimeProvider time)
{
    /// <summary>The ingredient ids as they were sent, oldest added first.</summary>
    public Task<List<int>> ListAsync(Guid userId, CancellationToken ct) => db.FridgeItems
        .Where(f => f.UserId == userId)
        .OrderBy(f => f.AddedAtUtc).ThenBy(f => f.IngredientId)
        .Select(f => f.IngredientId)
        .ToListAsync(ct);

    /// <summary>Adding twice is nothing, also when both requests come at once.</summary>
    public Task AddAsync(Guid userId, int ingredientId, CancellationToken ct) => db.RepeatOnConflictAsync(async () =>
    {
        if (!await db.Ingredients.AnyAsync(i => i.Id == ingredientId, ct))
            throw new NotFoundException("Ingredient not found.");

        await using var transaction = await db.BeginForUserAsync(userId, ct);

        // Already there: nothing to do, even when the fridge is full.
        if (await db.FridgeItems.AnyAsync(f => f.UserId == userId && f.IngredientId == ingredientId, ct))
            return;

        if (await db.FridgeItems.CountAsync(f => f.UserId == userId, ct) >= FridgeItem.MaxPerUser)
            throw new DomainException($"The fridge can hold at most {FridgeItem.MaxPerUser} ingredients.");

        db.FridgeItems.Add(new FridgeItem
        {
            UserId = userId, IngredientId = ingredientId, AddedAtUtc = time.GetUtcNow().UtcDateTime
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    });

    /// <summary>Not being in the fridge is not an error.</summary>
    public Task RemoveAsync(Guid userId, int ingredientId, CancellationToken ct) =>
        db.FridgeItems.Where(f => f.UserId == userId && f.IngredientId == ingredientId).ExecuteDeleteAsync(ct);

    public Task ClearAsync(Guid userId, CancellationToken ct) =>
        db.FridgeItems.Where(f => f.UserId == userId).ExecuteDeleteAsync(ct);
}
