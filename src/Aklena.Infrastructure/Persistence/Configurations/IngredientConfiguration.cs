using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

public class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.Property(i => i.NameAr).HasMaxLength(Ingredient.MaxNameLength);
        builder.Property(i => i.NameEn).HasMaxLength(Ingredient.MaxNameLength);
        builder.Property(i => i.SearchText).HasMaxLength(Ingredient.MaxNameLength * 2 + 1);

        // TheMealDB names are matched by English name, so it is unique (the database ignores case).
        // Arabic-only ingredients (null English name) stay unlimited. NameAr is not unique (D-46).
        builder.HasIndex(i => i.NameEn).IsUnique().HasFilter("[NameEn] IS NOT NULL");
        builder.HasIndex(i => i.SearchText);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Ingredients_HasName", "[NameAr] IS NOT NULL OR [NameEn] IS NOT NULL"));

        // D-54. Restrict: a main ingredient cannot be deleted while others count as it.
        builder.HasOne(i => i.MainIngredient)
            .WithMany()
            .HasForeignKey(i => i.MainIngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
