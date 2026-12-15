using System.Net.Http.Headers;
using Aklena.Domain.Catalog;
using Aklena.Infrastructure.Identity;
using Aklena.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Aklena.Api.Tests.Infrastructure;

/// <summary>Creates real rows in the test database. All tests share it, so every row is new and unique.</summary>
public static class TestData
{
    public const int Egypt = 52; // from CuisineSeed

    public static AppUser NewUser()
    {
        var id = Guid.NewGuid();
        return new AppUser
        {
            Id = id, UserName = $"{id}@test.local", Email = $"{id}@test.local", DisplayName = "Test",
            SecurityStamp = Guid.NewGuid().ToString() // UserManager sets it for real users
        };
    }

    /// <summary>
    /// A user that exists in the database, and a client logged in as them.
    /// Taste tables point at AspNetUsers, so a token for a random id is not enough.
    /// </summary>
    public static async Task<(Guid UserId, HttpClient Client)> CreateUserClientAsync(
        this WebApplicationFactory<Program> api, string role = Roles.User)
    {
        var user = NewUser();
        using (var scope = api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var client = api.CreateClient();
        var token = api.Services.GetRequiredService<JwtTokenService>().Create(user, [role]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        return (user.Id, client);
    }

    public static async Task<Guid> AddDishAsync(
        this WebApplicationFactory<Program> api,
        string nameAr = "طبق تجربة",
        DishStatus status = DishStatus.Published,
        int cuisineId = Egypt,
        string nameEn = "Test dish")
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dish = new Dish { NameAr = nameAr, NameEn = nameEn, CuisineId = cuisineId, CreatedAtUtc = DateTime.UtcNow };
        if (status == DishStatus.Published)
            dish.Publish(DateTime.UtcNow);
        if (status == DishStatus.Rejected)
            dish.Reject();

        db.Dishes.Add(dish);
        await db.SaveChangesAsync();
        return dish.Id;
    }

    /// <summary>Runs a query on a fresh DbContext, so the data really comes from the database.</summary>
    public static async Task<T> QueryAsync<T>(this WebApplicationFactory<Program> api, Func<AppDbContext, Task<T>> query)
    {
        using var scope = api.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
