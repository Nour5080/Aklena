namespace Aklena.Domain.Catalog;

/// <summary>One row of a dish's ingredient list. Quantity is free text, as written ("1/4 cup", "To taste").</summary>
public class DishIngredient
{
    public const int MaxQuantityLength = 100;

    public Guid DishId { get; set; }

    /// <summary>Order in the list, starting at 1. Part of the key with DishId.</summary>
    public required int Position { get; init; }

    public int IngredientId { get; set; }
    public Ingredient? Ingredient { get; set; }
    public string? QuantityEn { get; set; }
    public string? QuantityAr { get; set; }
}
