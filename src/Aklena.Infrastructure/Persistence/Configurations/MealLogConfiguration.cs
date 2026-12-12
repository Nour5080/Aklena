using Aklena.Domain.Catalog;
using Aklena.Domain.Taste;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the user deletes their rows. Dishes are never deleted, so Restrict protects them.
public class MealLogConfiguration : IEntityTypeConfiguration<MealLog>
{
    public void Configure(EntityTypeBuilder<MealLog> builder)
    {
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Source).HasConversion<string>().HasMaxLength(20);

        // Stored as a JSON array in one column.
        builder.PrimitiveCollection(m => m.ClearedCart);

        builder.HasIndex(m => new { m.UserId, m.EatenAtUtc }); // history, newest first
        builder.HasIndex(m => new { m.UserId, m.DishId });     // times eaten and last eaten, per dish

        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.Dish).WithMany().HasForeignKey(m => m.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
