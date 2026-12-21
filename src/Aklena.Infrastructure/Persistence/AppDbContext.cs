using Aklena.Application.Abstractions;
using Aklena.Domain.Catalog;
using Aklena.Domain.Content;
using Aklena.Domain.Parties;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Aklena.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IAppDbContext
{
    public DbSet<Dish> Dishes => Set<Dish>();
    public DbSet<Cuisine> Cuisines => Set<Cuisine>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<DishIngredient> DishIngredients => Set<DishIngredient>();
    public DbSet<DishReaction> DishReactions => Set<DishReaction>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<FridgeItem> FridgeItems => Set<FridgeItem>();
    public DbSet<MealLog> MealLogs => Set<MealLog>();
    public DbSet<DishInterest> DishInterests => Set<DishInterest>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<PreparationMethod> PreparationMethods => Set<PreparationMethod>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<PartyParticipant> PartyParticipants => Set<PartyParticipant>();
    public DbSet<PartyCartItem> PartyCartItems => Set<PartyCartItem>();

    // 2601 and 2627: a duplicate in a unique index or key.
    public bool IsConflict(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException || exception.InnerException is SqlException { Number: 2601 or 2627 };

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct) => Database.BeginTransactionAsync(ct);

    public async Task<IDbContextTransaction> BeginForUserAsync(Guid userId, CancellationToken ct)
    {
        var transaction = await Database.BeginTransactionAsync(ct);
        try
        {
            // UPDLOCK: one holder at a time, kept until the transaction ends. Others can still read the row.
            await Database.ExecuteSqlAsync($"SELECT Id FROM AspNetUsers WITH (UPDLOCK) WHERE Id = {userId}", ct);
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RefreshSearchTexts();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        RefreshSearchTexts();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(100);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Done here so no caller can save a new name and forget the search text.
    private void RefreshSearchTexts()
    {
        foreach (var entry in ChangeTracker.Entries<Dish>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.RefreshSearchText();
        }
    }
}
