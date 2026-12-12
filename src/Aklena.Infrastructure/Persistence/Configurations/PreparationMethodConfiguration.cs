using Aklena.Domain.Catalog;
using Aklena.Domain.Content;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their methods (D-52). Dishes are never deleted, so Restrict protects them.
public class PreparationMethodConfiguration : IEntityTypeConfiguration<PreparationMethod>
{
    public void Configure(EntityTypeBuilder<PreparationMethod> builder)
    {
        builder.Property(m => m.Title).HasMaxLength(PreparationMethod.MaxTitleLength);
        builder.Property(m => m.Instructions).HasMaxLength(PreparationMethod.MaxInstructionsLength);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Dish>().WithMany().HasForeignKey(m => m.DishId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.DishId, m.Status });   // the dish page
        builder.HasIndex(m => new { m.UserId, m.Status });   // the pending limit
        builder.HasIndex(m => new { m.Status, m.CreatedAtUtc }); // the admin queue
    }
}
