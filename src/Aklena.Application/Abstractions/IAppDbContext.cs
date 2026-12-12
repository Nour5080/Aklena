using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Microsoft.EntityFrameworkCore;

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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
