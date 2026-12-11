namespace Aklena.Domain.Catalog;

/// <summary>A cuisine is a country, and belongs to a region (D-22).</summary>
public class Cuisine
{
    public int Id { get; set; }
    public required string NameAr { get; set; }
    public required string NameEn { get; set; }
    public Region Region { get; set; }

    /// <summary>The area name TheMealDB uses for this country; null if it has none.</summary>
    public string? MealDbArea { get; set; }
}
