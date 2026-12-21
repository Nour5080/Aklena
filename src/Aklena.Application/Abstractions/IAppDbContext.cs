using Aklena.Domain.Catalog;
using Aklena.Domain.Content;
using Aklena.Domain.Parties;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

namespace Aklena.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Dish> Dishes { get; }
    DbSet<Cuisine> Cuisines { get; }
    DbSet<Ingredient> Ingredients { get; }
    DbSet<DishIngredient> DishIngredients { get; }
    DbSet<DishReaction> DishReactions { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<FridgeItem> FridgeItems { get; }
    DbSet<MealLog> MealLogs { get; }
    DbSet<DishInterest> DishInterests { get; }
    DbSet<UserSettings> UserSettings { get; }
    DbSet<PreparationMethod> PreparationMethods { get; }
    DbSet<Party> Parties { get; }
    DbSet<PartyParticipant> PartyParticipants { get; }
    DbSet<PartyCartItem> PartyCartItems { get; }

    /// <summary>Only to forget a failed change before repeating it on fresh data (ConflictRetry).</summary>
    ChangeTracker ChangeTracker { get; }

    /// <summary>
    /// Whether the save failed because someone else changed the same row or stored the same one first, so repeating
    /// it on fresh data can work. Asked here because the error numbers belong to SQL Server.
    /// </summary>
    bool IsConflict(DbUpdateException exception);

    /// <summary>
    /// Starts a transaction that only one request of this user can be in; the others wait for it to end (D-74).
    /// For "count, then add" limits: without it, requests sent at once all count before any of them adds.
    /// Commit it after saving; disposing it without a commit undoes everything.
    /// </summary>
    Task<IDbContextTransaction> BeginForUserAsync(Guid userId, CancellationToken ct);

    /// <summary>For a change that needs more than one save. Disposing it without a commit undoes everything.</summary>
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
