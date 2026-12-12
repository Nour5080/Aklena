namespace Aklena.Domain.Taste;

/// <summary>What one user has done with one dish: the inputs of the ranking.</summary>
/// <param name="Liked">true = like, false = dislike, null = no reaction.</param>
/// <param name="TimesEaten">How many times the user ate it ("we'll eat it").</param>
/// <param name="InterestCount">How many days the user showed interest (D-43).</param>
/// <param name="LastEatenAtUtc">When the user last ate it; null if never.</param>
public record DishSignals(bool? Liked, int TimesEaten, int InterestCount, DateTime? LastEatenAtUtc)
{
    /// <summary>A dish the user never touched.</summary>
    public static readonly DishSignals None = new(null, 0, 0, null);
}
