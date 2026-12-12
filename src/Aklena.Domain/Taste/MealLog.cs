using Aklena.Domain.Catalog;

namespace Aklena.Domain.Taste;

/// <summary>One "we'll eat it": the user's history and the input for times eaten and recency.</summary>
public class MealLog
{
    /// <summary>How long "we'll eat it" can be undone, by the server clock (D-20, D-44).</summary>
    public static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(30);

    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required Guid DishId { get; init; }
    public Dish? Dish { get; private set; }
    public DateTime EatenAtUtc { get; set; }
    public MealLogSource Source { get; set; }

    /// <summary>The cart as it was before it was cleared, so undo can put it back (D-44).</summary>
    public List<Guid> ClearedCart { get; set; } = [];

    public DateTime UndoUntilUtc => EatenAtUtc + UndoWindow;

    public bool CanUndo(DateTime nowUtc) => nowUtc <= UndoUntilUtc;
}
