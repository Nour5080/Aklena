namespace Aklena.Application.Catalog.Dtos;

public record CuisineDto(int Id, string NameAr, string NameEn, string Region);

/// <param name="MatchPercent">With the fridge filter: % of the dish's non-staple ingredients you have (D-49).</param>
/// <param name="Missing">With the fridge filter: the first missing main ingredients, in the dish's order (D-68).</param>
/// <param name="MissingCount">With the fridge filter: how many are missing in all.</param>
public record DishSummaryDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string CuisineNameAr,
    string? ImageUrl,
    int? PrepMinutes,
    string? Effort,
    int? MatchPercent = null,
    IReadOnlyList<IngredientOptionDto>? Missing = null,
    int? MissingCount = null);

/// <param name="MyLiked">The caller's reaction; null for visitors and for no reaction.</param>
/// <param name="InCart">Whether the dish is in the caller's cart; false for visitors.</param>
/// <param name="Ingredients">In the dish's order; empty when the dish has none yet.</param>
/// <param name="PhotoCredit">Who took the photo, when its license asks for it (D-71); otherwise null.</param>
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
    IReadOnlyList<DishIngredientDto>? Ingredients = null,
    PhotoCreditDto? PhotoCredit = null);

public record PhotoCreditDto(string Creator, string SourceUrl, string License, string LicenseUrl);
