namespace Aklena.Application.Taste.Dtos;

public record CartItemDto(Guid DishId, string NameAr, string? ImageUrl, DateTime AddedAtUtc);

/// <param name="UndoUntilUtc">Server time; after it, undo is refused (D-44).</param>
public record EatResultDto(Guid MealLogId, DateTime UndoUntilUtc);

/// <remarks>Not "MealDto": that name is the TheMealDB shape.</remarks>
public record MealLogDto(Guid Id, Guid DishId, string DishNameAr, DateTime EatenAtUtc, string Source);
