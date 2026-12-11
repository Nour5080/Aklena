using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

public class CuisineConfiguration : IEntityTypeConfiguration<Cuisine>
{
    public void Configure(EntityTypeBuilder<Cuisine> builder)
    {
        builder.Property(c => c.NameAr).HasMaxLength(100);
        builder.Property(c => c.NameEn).HasMaxLength(100);
        builder.Property(c => c.MealDbArea).HasMaxLength(100);
        builder.Property(c => c.Region).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(c => c.MealDbArea).IsUnique().HasFilter("[MealDbArea] IS NOT NULL");

        builder.HasData(CuisineSeed.All);
    }
}
