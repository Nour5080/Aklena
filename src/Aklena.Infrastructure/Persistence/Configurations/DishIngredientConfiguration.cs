using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

public class DishIngredientConfiguration : IEntityTypeConfiguration<DishIngredient>
{
    public void Configure(EntityTypeBuilder<DishIngredient> builder)
    {
        builder.HasKey(i => new { i.DishId, i.Position });

        builder.Property(i => i.QuantityEn).HasMaxLength(DishIngredient.MaxQuantityLength);
        builder.Property(i => i.QuantityAr).HasMaxLength(DishIngredient.MaxQuantityLength);

        // Deleting a dish deletes its list.
        builder.HasOne<Dish>()
            .WithMany(d => d.Ingredients)
            .HasForeignKey(i => i.DishId)
            .OnDelete(DeleteBehavior.Cascade);

        // An ingredient used by a dish cannot be deleted. The FK index also serves the fridge filter.
        builder.HasOne(i => i.Ingredient)
            .WithMany()
            .HasForeignKey(i => i.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
