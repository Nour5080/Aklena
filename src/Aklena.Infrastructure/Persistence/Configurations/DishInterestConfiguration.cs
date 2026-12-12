using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their rows. Dishes are never deleted, so Restrict protects them.
public class DishInterestConfiguration : IEntityTypeConfiguration<DishInterest>
{
    public void Configure(EntityTypeBuilder<DishInterest> builder)
    {
        builder.HasKey(i => new { i.UserId, i.DishId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Dish>().WithMany().HasForeignKey(i => i.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
