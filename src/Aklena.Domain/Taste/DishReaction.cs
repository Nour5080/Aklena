namespace Aklena.Domain.Taste;

/// <summary>A user's like or dislike of a dish. No row = no reaction (neutral).</summary>
public class DishReaction
{
    public required Guid UserId { get; init; }
    public required Guid DishId { get; init; }
    public bool Liked { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
