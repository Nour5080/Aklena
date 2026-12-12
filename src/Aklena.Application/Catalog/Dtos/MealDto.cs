namespace Aklena.Application.Catalog.Dtos;

/// <summary>A meal as it comes from the external source, before review.</summary>
public record MealDto(
    string Id,
    string Name,
    string Area,
    string? Instructions,
    string? ImageUrl,
    string? YoutubeUrl,
    IReadOnlyList<MealIngredientDto> Ingredients);

/// <summary>One ingredient line, in the source's order and language. Measure is free text ("1/4 cup").</summary>
public record MealIngredientDto(string Name, string? Measure);
