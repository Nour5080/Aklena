using Aklena.Domain.Catalog;

namespace Aklena.Domain.Taste;

/// <summary>A dish the user is considering. One row per user and dish.</summary>
public class CartItem
{
    public const int MaxPerUser = 30; // D-45

    public required Guid UserId { get; init; }
    public required Guid DishId { get; init; }
    public Dish? Dish { get; private set; }
    public DateTime AddedAtUtc { get; set; }
}
