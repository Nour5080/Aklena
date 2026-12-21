using System.ComponentModel.DataAnnotations;
using Aklena.Domain.Catalog;

namespace Aklena.Application.Catalog.Dtos;

/// <param name="Meals">"Breakfast, Dinner", or "None".</param>
public record AdminDishDto(
    Guid Id,
    string? NameAr,
    string NameEn,
    string? DescriptionAr,
    string? DescriptionEn,
    string? InstructionsAr,
    string? InstructionsEn,
    int CuisineId,
    string CuisineNameAr,
    string? VideoUrl,
    string? ImageUrl,
    int? PrepMinutes,
    string? Effort,
    string Meals,
    string Status,
    string Source,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc);

public record UpsertDishRequest(
    [MaxLength(Dish.MaxNameLength)] string? NameAr,
    [Required, MaxLength(Dish.MaxNameLength)] string NameEn,
    [MaxLength(UpsertDishRequest.MaxTextLength)] string? DescriptionAr,
    [MaxLength(UpsertDishRequest.MaxTextLength)] string? DescriptionEn,
    [MaxLength(UpsertDishRequest.MaxTextLength)] string? InstructionsAr,
    [MaxLength(UpsertDishRequest.MaxTextLength)] string? InstructionsEn,
    int CuisineId,
    [MaxLength(Dish.MaxUrlLength)] string? VideoUrl,
    [MaxLength(Dish.MaxUrlLength)] string? ImageUrl,
    [Range(1, 1440)] int? PrepMinutes,
    Effort? Effort,
    MealTimes Meals = MealTimes.None)
{
    public const int MaxTextLength = 8000;
}
