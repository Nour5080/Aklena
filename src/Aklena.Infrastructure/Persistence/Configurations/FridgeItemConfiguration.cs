using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their rows. Nothing deletes ingredients, so Restrict protects them.
public class FridgeItemConfiguration : IEntityTypeConfiguration<FridgeItem>
{
    public void Configure(EntityTypeBuilder<FridgeItem> builder)
    {
        builder.HasKey(f => new { f.UserId, f.IngredientId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(f => f.Ingredient).WithMany().HasForeignKey(f => f.IngredientId).OnDelete(DeleteBehavior.Restrict);
    }
}
