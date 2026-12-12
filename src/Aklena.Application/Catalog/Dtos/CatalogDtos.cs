namespace Aklena.Application.Catalog.Dtos;

public record CuisineDto(int Id, string NameAr, string NameEn, string Region);

/// <param name="MatchPercent">With the fridge filter: % of the dish's non-staple ingredients you have (D-49).</param>
public record DishSummaryDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string CuisineNameAr,
    string? ImageUrl,
    int? PrepMinutes,
    string? Effort,
    int? MatchPercent = null);

/// <param name="MyLiked">The caller's reaction; null for visitors and for no reaction.</param>
/// <param name="InCart">Whether the dish is in the caller's cart; false for visitors.</param>
/// <param name="Ingredients">In the dish's order; empty when the dish has none yet.</param>
public record DishDetailsDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string? DescriptionAr,
    string? DescriptionEn,
    string? InstructionsAr,
    string? InstructionsEn,
    int CuisineId,
    string CuisineNameAr,
    string Region,
    string? VideoUrl,
    string? ImageUrl,
    int? PrepMinutes,
    string? Effort,
    bool? MyLiked = null,
    bool InCart = false,
    IReadOnlyList<DishIngredientDto>? Ingredients = null);
