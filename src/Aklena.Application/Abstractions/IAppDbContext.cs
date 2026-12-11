using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Aklena.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Dish> Dishes { get; }
    DbSet<Cuisine> Cuisines { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
