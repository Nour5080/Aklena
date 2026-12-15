using Aklena.Domain.Catalog;
using Aklena.Domain.Content;
using Aklena.Domain.Parties;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Aklena.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Dish> Dishes { get; }
    DbSet<Cuisine> Cuisines { get; }
    DbSet<Ingredient> Ingredients { get; }
    DbSet<DishIngredient> DishIngredients { get; }
    DbSet<DishReaction> DishReactions { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<MealLog> MealLogs { get; }
    DbSet<DishInterest> DishInterests { get; }
    DbSet<UserSettings> UserSettings { get; }
    DbSet<PreparationMethod> PreparationMethods { get; }
    DbSet<Party> Parties { get; }
    DbSet<PartyParticipant> PartyParticipants { get; }
    DbSet<PartyCartItem> PartyCartItems { get; }

    /// <summary>Only to forget a failed change before repeating it on fresh data (ConflictRetry).</summary>
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
