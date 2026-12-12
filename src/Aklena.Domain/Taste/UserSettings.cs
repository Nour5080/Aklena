namespace Aklena.Domain.Taste;

/// <summary>A user's preferences. A user without a row uses the defaults.</summary>
public class UserSettings
{
    public const int DefaultCooldownDays = 7;
    public const int MinCooldownDays = 1;
    public const int MaxCooldownDays = 60;

    public required Guid UserId { get; init; }

    /// <summary>Days an eaten dish takes to climb back to full score (D-05, D-45).</summary>
    public int CooldownDays { get; set; } = DefaultCooldownDays;
}
