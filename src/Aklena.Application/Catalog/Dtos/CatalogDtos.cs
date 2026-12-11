namespace Aklena.Application.Catalog.Dtos;

public record CuisineDto(int Id, string NameAr, string NameEn, string Region);

public record DishSummaryDto(
    Guid Id,
    string NameAr,
    string NameEn,
    string CuisineNameAr,
    string? ImageUrl,
    int? PrepMinutes,
    string? Effort);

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
    string? Effort);
