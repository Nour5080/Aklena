using System.Text.Json.Serialization;

namespace Aklena.Infrastructure.MealDb;

// Field names are TheMealDB's own. "meals" is null when nothing matches.
internal record MealDbResponse([property: JsonPropertyName("meals")] List<MealDbMeal>? Meals);

internal record MealDbMeal(
    [property: JsonPropertyName("idMeal")] string? Id,
    [property: JsonPropertyName("strMeal")] string? Name,
    [property: JsonPropertyName("strCountry")] string? Country,
    [property: JsonPropertyName("strInstructions")] string? Instructions,
    [property: JsonPropertyName("strMealThumb")] string? ImageUrl,
    [property: JsonPropertyName("strYoutube")] string? YoutubeUrl);
