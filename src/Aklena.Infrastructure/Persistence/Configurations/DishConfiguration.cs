using Aklena.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

public class DishConfiguration : IEntityTypeConfiguration<Dish>
{
    public void Configure(EntityTypeBuilder<Dish> builder)
    {
        builder.Property(d => d.NameAr).HasMaxLength(200);
        builder.Property(d => d.NameEn).HasMaxLength(200);
        builder.Property(d => d.VideoUrl).HasMaxLength(2048);
        builder.Property(d => d.ImageUrl).HasMaxLength(2048);
        builder.Property(d => d.ExternalId).HasMaxLength(50);
        builder.Property(d => d.SearchText).HasMaxLength(500);

        builder.Property(d => d.Effort).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Source).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(d => d.SearchText);

        // Blocks importing the same meal twice, while admin dishes (null) stay unlimited.
        builder.HasIndex(d => d.ExternalId).IsUnique().HasFilter("[ExternalId] IS NOT NULL");

        builder.HasOne<Cuisine>()
            .WithMany()
            .HasForeignKey(d => d.CuisineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
