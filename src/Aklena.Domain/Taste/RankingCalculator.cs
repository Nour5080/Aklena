namespace Aklena.Domain.Taste;

/// <summary>
/// The personal ranking rule (D-14, D-41). Higher score = higher in the user's list.
/// score = preference × recency; a disliked dish is always last.
/// </summary>
public static class RankingCalculator
{
    /// <summary>Below every other score, which is never negative.</summary>
    public const double DislikedScore = -1;

    /// <summary>The score of a dish the user never touched.</summary>
    public const double Neutral = 1.0;

    private const double LikeBonus = 1.0;
    private const double PerTimeEaten = 0.1;
    private const double MaxTimesEatenBonus = 0.5;
    private const double PerInterest = 0.05;
    private const double MaxInterestBonus = 0.25;

    /// <summary>How much the user wants this dish: 1.0 (unknown) up to 2.75.</summary>
    /// <remarks>A dislike adds nothing here; <see cref="Score"/> puts disliked dishes last.</remarks>
    public static double Preference(bool? liked, int timesEaten, int interestCount) =>
        Neutral
        + (liked == true ? LikeBonus : 0)
        + Math.Min(PerTimeEaten * timesEaten, MaxTimesEatenBonus)
        + Math.Min(PerInterest * interestCount, MaxInterestBonus);

    /// <summary>
    /// 0 right after eating, rising in a straight line to 1 at the end of the cooldown.
    /// 1 for a dish never eaten.
    /// </summary>
    public static double RecencyFactor(DateTime? lastEatenAtUtc, DateTime nowUtc, int cooldownDays)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(cooldownDays, 1);
        if (lastEatenAtUtc is null)
            return 1.0;

        // A date in the future (clock differences) counts as "just eaten".
        var daysSince = Math.Max(0, (nowUtc - lastEatenAtUtc.Value).TotalDays);
        return Math.Min(daysSince / cooldownDays, 1.0);
    }

    public static double Score(DishSignals signals, DateTime nowUtc, int cooldownDays)
    {
        // Checked first, so an invalid cooldown fails the same way for every dish.
        var recency = RecencyFactor(signals.LastEatenAtUtc, nowUtc, cooldownDays);
        if (signals.Liked == false)
            return DislikedScore;

        return Preference(signals.Liked, signals.TimesEaten, signals.InterestCount) * recency;
    }
}
