using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Persistence;

[Collection(ApiCollection.Name)]
public class AppDbContextTests(ApiFactory factory)
{
    private static readonly DateTime Now = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task DbContext_CanSaveAndLoadDish()
    {
        var dish = await NewDishAsync("كشري", "Koshari");
        dish.Effort = Effort.Normal;
        dish.SetVideoUrl("https://youtu.be/abc");
        dish.Publish(Now);
        await SaveAsync(dish);

        var loaded = await QueryAsync(db => db.Dishes.SingleAsync(d => d.Id == dish.Id));

        Assert.Equal("كشري", loaded.NameAr);
        Assert.Equal(Effort.Normal, loaded.Effort);
        Assert.Equal("https://youtu.be/abc", loaded.VideoUrl);
        Assert.Equal(DishStatus.Published, loaded.Status);
        Assert.Equal(Now, loaded.PublishedAtUtc);
    }

    [Fact]
    public async Task SaveChanges_RefreshesSearchText_OnAddAndRename()
    {
        var dish = await NewDishAsync("مكرونة", "Pasta");
        await SaveAsync(dish);

        Assert.Equal("مكرونه pasta", await SearchTextAsync(dish.Id));

        await QueryAsync(async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == dish.Id)).NameAr = "مكرونة بالبشاميل";
            return await db.SaveChangesAsync();
        });

        Assert.Equal("مكرونه بالبشاميل pasta", await SearchTextAsync(dish.Id));
    }

    [Fact]
    public async Task ExternalId_Duplicate_IsRejected()
    {
        var first = await NewDishAsync(null, "First");
        first.ExternalId = "duplicate-test";
        await SaveAsync(first);

        var second = await NewDishAsync(null, "Second");
        second.ExternalId = "duplicate-test";

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(second));
    }

    [Fact]
    public async Task ExternalId_ManyNulls_AreAllowed()
    {
        await SaveAsync(await NewDishAsync(null, "No external id 1"));
        await SaveAsync(await NewDishAsync(null, "No external id 2"));
    }

    [Fact]
    public async Task Enums_AreStoredAsText()
    {
        var status = await QueryAsync(async db =>
        {
            var dish = await NewDishAsync(null, "Enum check");
            db.Dishes.Add(dish);
            await db.SaveChangesAsync();
            return await db.Database
                .SqlQuery<string>($"SELECT Status AS Value FROM Dishes WHERE Id = {dish.Id}")
                .SingleAsync();
        });

        Assert.Equal("PendingReview", status);
    }

    [Fact]
    public async Task Migration_SeedsCuisines()
    {
        var cuisines = await QueryAsync(db => db.Cuisines.AsNoTracking().ToListAsync());

        Assert.Equal(195, cuisines.Count);
        Assert.Equal(195, cuisines.Select(c => c.MealDbArea).Distinct().Count());
        Assert.All(cuisines, c => Assert.Matches(@"^[ء-ي -]+$", c.NameAr));

        var egypt = cuisines.Single(c => c.MealDbArea == "Egypt");
        Assert.Equal("مصر", egypt.NameAr);
        Assert.Equal(Region.MiddleEastern, egypt.Region);
    }

    private async Task<Dish> NewDishAsync(string? nameAr, string nameEn) => new()
    {
        NameAr = nameAr,
        NameEn = nameEn,
        CuisineId = await QueryAsync(db => db.Cuisines.Select(c => c.Id).FirstAsync()),
        CreatedAtUtc = Now
    };

    private Task<int> SaveAsync(Dish dish) => QueryAsync(db =>
    {
        db.Dishes.Add(dish);
        return db.SaveChangesAsync();
    });

    private Task<string> SearchTextAsync(Guid id) =>
        QueryAsync(db => db.Dishes.Where(d => d.Id == id).Select(d => d.SearchText).SingleAsync());

    /// <summary>Uses a fresh DbContext each time, so data really comes from the database.</summary>
    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
