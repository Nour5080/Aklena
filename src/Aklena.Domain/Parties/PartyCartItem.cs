namespace Aklena.Domain.Parties;

/// <summary>
/// One person's line in the shared cart (D-56): who added which dish. The live count of a dish is the
/// number of its lines.
/// </summary>
public class PartyCartItem
{
    /// <summary>Different dishes in one party cart, like the personal cart (D-56).</summary>
    public const int MaxDishes = 30;

    public required Guid PartyId { get; init; }
    public required Guid DishId { get; init; }
    public required Guid ParticipantId { get; init; }
    public DateTime AddedAtUtc { get; set; }
}
