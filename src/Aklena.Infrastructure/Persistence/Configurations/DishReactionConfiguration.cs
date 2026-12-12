using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their rows. Dishes are never deleted, so Restrict protects them.
public class DishReactionConfiguration : IEntityTypeConfiguration<DishReaction>
{
    public void Configure(EntityTypeBuilder<DishReaction> builder)
    {
        builder.HasKey(r => new { r.UserId, r.DishId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Dish>().WithMany().HasForeignKey(r => r.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
