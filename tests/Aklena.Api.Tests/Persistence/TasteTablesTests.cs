using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Persistence;

[Collection(ApiCollection.Name)]
public class TasteTablesTests(ApiFactory factory)
{
    private static readonly DateTime Now = new(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task TasteEntities_CanSaveAndLoad()
    {
        var userId = await NewUserAsync();
        var dishId = await NewDishAsync();
        var otherDishId = await NewDishAsync();
        var mealId = Guid.NewGuid();

        await QueryAsync(db =>
        {
            db.DishReactions.Add(new DishReaction { UserId = userId, DishId = dishId, Liked = true, UpdatedAtUtc = Now });
            db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = Now });
            db.MealLogs.Add(new MealLog
            {
                Id = mealId, UserId = userId, DishId = dishId, EatenAtUtc = Now,
                Source = MealLogSource.Cart, ClearedCart = [dishId, otherDishId]
            });
            db.DishInterests.Add(new DishInterest { UserId = userId, DishId = dishId, Count = 2, LastCountedAtUtc = Now });
            db.UserSettings.Add(new UserSettings { UserId = userId, CooldownDays = 3 });
            return db.SaveChangesAsync();
        });

        var reaction = await QueryAsync(db => db.DishReactions.SingleAsync(r => r.UserId == userId));
        var cart = await QueryAsync(db => db.CartItems.Include(c => c.Dish).SingleAsync(c => c.UserId == userId));
        var meal = await QueryAsync(db => db.MealLogs.Include(m => m.Dish).SingleAsync(m => m.Id == mealId));
        var interest = await QueryAsync(db => db.DishInterests.SingleAsync(i => i.UserId == userId));
        var settings = await QueryAsync(db => db.UserSettings.SingleAsync(s => s.UserId == userId));

        Assert.True(reaction.Liked);
        Assert.Equal(Now, reaction.UpdatedAtUtc);
        Assert.Equal(dishId, cart.Dish!.Id);
        Assert.Equal(Now, cart.AddedAtUtc);
        Assert.Equal(MealLogSource.Cart, meal.Source);
        Assert.Equal([dishId, otherDishId], meal.ClearedCart);
        Assert.Equal(dishId, meal.Dish!.Id);
        Assert.Equal((2, Now), (interest.Count, interest.LastCountedAtUtc));
        Assert.Equal(3, settings.CooldownDays);
    }

    [Fact]
    public async Task CartItem_SameDishTwice_IsRejected()
    {
        var userId = await NewUserAsync();
        var dishId = await NewDishAsync();
        await QueryAsync(db =>
        {
            db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = Now });
            return db.SaveChangesAsync();
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => QueryAsync(db =>
        {
            db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = Now });
            return db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task DeletingUser_RemovesTheirTasteData()
    {
        var userId = await NewUserAsync();
        var dishId = await NewDishAsync();
        await QueryAsync(db =>
        {
            db.DishReactions.Add(new DishReaction { UserId = userId, DishId = dishId, Liked = false, UpdatedAtUtc = Now });
            db.CartItems.Add(new CartItem { UserId = userId, DishId = dishId, AddedAtUtc = Now });
            db.MealLogs.Add(new MealLog
            {
                Id = Guid.NewGuid(), UserId = userId, DishId = dishId, EatenAtUtc = Now, Source = MealLogSource.Cart
            });
            db.DishInterests.Add(new DishInterest { UserId = userId, DishId = dishId, Count = 1, LastCountedAtUtc = Now });
            db.UserSettings.Add(new UserSettings { UserId = userId });
            return db.SaveChangesAsync();
        });

        await QueryAsync(db => db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync());

        var left = await QueryAsync(async db =>
            await db.DishReactions.CountAsync(r => r.UserId == userId)
            + await db.CartItems.CountAsync(c => c.UserId == userId)
            + await db.MealLogs.CountAsync(m => m.UserId == userId)
            + await db.DishInterests.CountAsync(i => i.UserId == userId)
            + await db.UserSettings.CountAsync(s => s.UserId == userId));
        Assert.Equal(0, left);
        Assert.True(await QueryAsync(db => db.Dishes.AnyAsync(d => d.Id == dishId))); // the dish stays
    }

    private Task<Guid> NewUserAsync() => QueryAsync(async db =>
    {
        var id = Guid.NewGuid();
        db.Users.Add(new AppUser { Id = id, UserName = $"{id}@test.local", Email = $"{id}@test.local", DisplayName = "Test" });
        await db.SaveChangesAsync();
        return id;
    });

    private Task<Guid> NewDishAsync() => QueryAsync(async db =>
    {
        var dish = new Dish { NameEn = "Taste table test", CuisineId = 52, CreatedAtUtc = Now };
        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        return dish.Id;
    });

    /// <summary>Uses a fresh DbContext each time, so data really comes from the database.</summary>
    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
