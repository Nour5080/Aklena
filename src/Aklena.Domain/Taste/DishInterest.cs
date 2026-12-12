namespace Aklena.Domain.Taste;

/// <summary>How often a user showed interest in a dish, counted at most once a day (D-43).</summary>
public class DishInterest
{
    public required Guid UserId { get; init; }
    public required Guid DishId { get; init; }
    public int Count { get; set; }
    public DateTime LastCountedAtUtc { get; set; }
}
