namespace Aklena.Application.Taste.Dtos;

public record CartItemDto(Guid DishId, string NameAr, string? ImageUrl, DateTime AddedAtUtc);

/// <param name="UndoUntilUtc">Server time; after it, undo is refused (D-44).</param>
public record EatResultDto(Guid MealLogId, DateTime UndoUntilUtc);

/// <remarks>Not "MealDto": that name is the TheMealDB shape.</remarks>
public record MealLogDto(Guid Id, Guid DishId, string DishNameAr, string? ImageUrl, DateTime EatenAtUtc, string Source);

/// <summary>One line of the shopping list: a main ingredient (D-54) across the cart's dishes (D-51).</summary>
/// <param name="IngredientId">The main ingredient's id, the one the fridge filter uses.</param>
/// <param name="Have">In the fridge selection, or a staple (D-48: staples are never missing).</param>
/// <param name="Uses">Each dish line that needs it; quantities are text, so they are listed, not added up.</param>
public record ShoppingItemDto(
    int IngredientId,
    string Name,
    bool NameIsArabic,
    bool IsStaple,
    bool Have,
    IReadOnlyList<ShoppingUseDto> Uses);

/// <param name="IngredientName">The dish's own ingredient name, e.g. "بصل أحمر" under "بصل".</param>
public record ShoppingUseDto(Guid DishId, string DishNameAr, string IngredientName, string? Quantity);
