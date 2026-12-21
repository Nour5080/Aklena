using Aklena.Domain.Catalog;

namespace Aklena.Domain.Taste;

/// <summary>An ingredient the user has at home. One row per user and ingredient.</summary>
public class FridgeItem
{
    public const int MaxPerUser = 50; // D-49, D-82

    public required Guid UserId { get; init; }
    public required int IngredientId { get; init; }
    public Ingredient? Ingredient { get; private set; }
    public DateTime AddedAtUtc { get; set; }
}
