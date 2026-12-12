using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their rows. Dishes are never deleted, so Restrict protects them.
public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.HasKey(c => new { c.UserId, c.DishId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.Dish).WithMany().HasForeignKey(c => c.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
