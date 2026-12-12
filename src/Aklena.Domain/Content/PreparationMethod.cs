using Aklena.Domain.Common;

namespace Aklena.Domain.Content;

/// <summary>
/// A user's own way to make a dish (FR-14, D-52): plain text in the author's language, shown to others
/// only after the admin publishes it. No editing: the author deletes and submits again.
/// </summary>
public class PreparationMethod
{
    public const int MinTitleLength = 3;
    public const int MaxTitleLength = 100;
    public const int MinInstructionsLength = 20;
    public const int MaxInstructionsLength = 4000;
    public const int MaxPendingPerUser = 3;

    private PreparationMethod() { } // for EF Core

    public Guid Id { get; private set; }
    public Guid DishId { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = "";
    public string Instructions { get; private set; } = "";
    public MethodStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }

    /// <summary>Trims both texts and checks their lengths. The new method waits for review.</summary>
    public static PreparationMethod Submit(Guid dishId, Guid userId, string title, string instructions, DateTime nowUtc)
    {
        title = title.Trim();
        instructions = instructions.Trim();
        if (title.Length is < MinTitleLength or > MaxTitleLength)
            throw new DomainException($"The title must be {MinTitleLength} to {MaxTitleLength} characters.");
        if (instructions.Length is < MinInstructionsLength or > MaxInstructionsLength)
            throw new DomainException(
                $"The steps must be {MinInstructionsLength} to {MaxInstructionsLength} characters.");

        return new PreparationMethod
        {
            Id = Guid.NewGuid(),
            DishId = dishId,
            UserId = userId,
            Title = title,
            Instructions = instructions,
            Status = MethodStatus.PendingReview,
            CreatedAtUtc = nowUtc
        };
    }

    public void Publish(DateTime nowUtc)
    {
        Status = MethodStatus.Published;
        ReviewedAtUtc = nowUtc;
    }

    /// <summary>Also hides a method that was published.</summary>
    public void Reject(DateTime nowUtc)
    {
        Status = MethodStatus.Rejected;
        ReviewedAtUtc = nowUtc;
    }
}
