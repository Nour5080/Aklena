namespace Aklena.Application.Catalog.Dtos;

/// <summary>A meal as it comes from the external source, before review.</summary>
public record MealDto(
    string Id,
    string Name,
    string Area,
    string? Instructions,
    string? ImageUrl,
    string? YoutubeUrl);
