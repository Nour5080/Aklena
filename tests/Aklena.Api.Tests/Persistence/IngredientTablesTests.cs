using Aklena.Api.Tests.Infrastructure;
using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Api.Tests.Persistence;

[Collection(ApiCollection.Name)]
public class IngredientTablesTests(ApiFactory factory)
{
    [Fact]
    public async Task Ingredients_CanSaveAndLoad()
    {
        var dishId = await factory.AddDishAsync();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var onion = new Ingredient("بصل", $"Onion {tag}");
        var redOnions = new Ingredient("بصل أحمر", $"Red Onions {tag}");
        var salt = new Ingredient("ملح", null) { IsStaple = true }; // Arabic only: English name is optional
        redOnions.CountAs(onion);

        await factory.QueryAsync(async db =>
        {
            var dish = await db.Dishes.SingleAsync(d => d.Id == dishId);
            dish.Ingredients.Add(new DishIngredient { Position = 1, Ingredient = redOnions, QuantityEn = "2", QuantityAr = "٢" });
            dish.Ingredients.Add(new DishIngredient { Position = 2, Ingredient = salt, QuantityEn = "To taste" });
            dish.Ingredients.Add(new DishIngredient { Position = 3, Ingredient = onion });
            return await db.SaveChangesAsync();
        });

        var rows = await factory.QueryAsync(db => db.Dishes
            .Where(d => d.Id == dishId)
            .SelectMany(d => d.Ingredients)
            .Include(i => i.Ingredient).ThenInclude(i => i!.MainIngredient)
            .OrderBy(i => i.Position)
            .ToListAsync());

        Assert.Equal([1, 2, 3], rows.Select(r => r.Position));
        Assert.Equal(("بصل أحمر", "2", "٢"), (rows[0].Ingredient!.NameAr, rows[0].QuantityEn, rows[0].QuantityAr));
        Assert.Equal(onion.Id, rows[0].Ingredient!.MainIngredientId);
        Assert.Equal(onion.Id, rows[0].Ingredient!.MainId);
        Assert.True(rows[1].Ingredient!.IsStaple);
        Assert.Null(rows[1].Ingredient!.NameEn);
        Assert.Null(rows[1].QuantityAr);
        Assert.Equal(rows[2].Ingredient!.Id, rows[2].Ingredient!.MainId);
    }

    [Fact]
    public async Task Ingredient_SameEnglishNameTwice_IsRejected()
    {
        var name = $"Garlic {Guid.NewGuid():N}";
        await factory.QueryAsync(db =>
        {
            db.Ingredients.Add(new Ingredient("ثوم", name));
            return db.SaveChangesAsync();
        });

        // Different case is still the same name: SQL Server compares names without case.
        await Assert.ThrowsAsync<DbUpdateException>(() => factory.QueryAsync(db =>
        {
            db.Ingredients.Add(new Ingredient(null, name.ToUpperInvariant()));
            return db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task Ingredient_SameArabicName_IsAllowed()
    {
        // Onion and Onions are both "بصل" (D-46).
        var tag = Guid.NewGuid().ToString("N")[..8];
        await factory.QueryAsync(db =>
        {
            db.Ingredients.AddRange(new Ingredient("بصل", $"Onion {tag}"), new Ingredient("بصل", $"Onions {tag}"));
            return db.SaveChangesAsync();
        });
    }

    [Fact]
    public async Task Ingredient_UsedByADish_CannotBeDeleted()
    {
        var dishId = await factory.AddDishAsync();
        var ingredient = new Ingredient("كمون", $"Cumin {Guid.NewGuid():N}");
        await factory.QueryAsync(async db =>
        {
            (await db.Dishes.SingleAsync(d => d.Id == dishId)).Ingredients.Add(new DishIngredient { Position = 1, Ingredient = ingredient });
            return await db.SaveChangesAsync();
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => factory.QueryAsync(async db =>
        {
            db.Ingredients.Remove(await db.Ingredients.SingleAsync(i => i.Id == ingredient.Id));
            return await db.SaveChangesAsync();
        }));
    }
}
