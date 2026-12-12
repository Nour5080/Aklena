using Aklena.Domain.Taste;

namespace Aklena.Domain.Tests.Taste;

public class RankingCalculatorTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 12, 0, 0, DateTimeKind.Utc);
    private const int Cooldown = 7;
    private const int Precision = 9;

    [Fact]
    public void Score_UnknownDish_IsNeutral() =>
        Assert.Equal(1.0, RankingCalculator.Score(DishSignals.None, Now, Cooldown), Precision);

    [Fact]
    public void Score_EatenJustNow_IsZero()
    {
        var signals = new DishSignals(Liked: true, TimesEaten: 3, InterestCount: 2, LastEatenAtUtc: Now);

        Assert.Equal(0.0, RankingCalculator.Score(signals, Now, Cooldown), Precision);
    }

    [Theory]
    [InlineData(7)]   // exactly at the end of the cooldown
    [InlineData(30)]  // long after it
    public void RecencyFactor_AfterCooldown_IsOne(int daysAgo) =>
        Assert.Equal(1.0, RankingCalculator.RecencyFactor(Now.AddDays(-daysAgo), Now, Cooldown), Precision);

    [Fact]
    public void RecencyFactor_NeverEaten_IsOne() =>
        Assert.Equal(1.0, RankingCalculator.RecencyFactor(null, Now, Cooldown), Precision);

    [Theory]
    [InlineData(84, 7)] // 3.5 days of a 7-day cooldown
    [InlineData(12, 1)] // 12 hours of a 1-day cooldown
    public void RecencyFactor_HalfwayThroughCooldown_IsHalf(int hoursAgo, int cooldownDays) =>
        Assert.Equal(0.5, RankingCalculator.RecencyFactor(Now.AddHours(-hoursAgo), Now, cooldownDays), Precision);

    [Fact]
    public void Score_Liked_RanksAboveUnknown()
    {
        var liked = RankingCalculator.Score(DishSignals.None with { Liked = true }, Now, Cooldown);

        Assert.Equal(2.0, liked, Precision);
        Assert.True(liked > RankingCalculator.Score(DishSignals.None, Now, Cooldown));
    }

    [Fact]
    public void Score_LikedDishEatenYesterday_RanksBelowUnknown()
    {
        // The highest possible preference (2.75), eaten one day ago: 2.75 × 1/7 ≈ 0.39.
        var favourite = new DishSignals(Liked: true, TimesEaten: 20, InterestCount: 20, LastEatenAtUtc: Now.AddDays(-1));

        var score = RankingCalculator.Score(favourite, Now, Cooldown);

        Assert.Equal(2.75 / 7, score, Precision);
        Assert.True(score < RankingCalculator.Score(DishSignals.None, Now, Cooldown));
    }

    [Fact]
    public void Score_Disliked_BelowLikedEatenJustNow()
    {
        var disliked = RankingCalculator.Score(DishSignals.None with { Liked = false }, Now, Cooldown);
        var likedEatenNow = RankingCalculator.Score(
            new DishSignals(Liked: true, TimesEaten: 1, InterestCount: 0, LastEatenAtUtc: Now), Now, Cooldown);

        Assert.Equal(RankingCalculator.DislikedScore, disliked);
        Assert.True(disliked < likedEatenNow);
    }

    [Theory]
    [InlineData(null, 0, 0, 1.0)]
    [InlineData(true, 0, 0, 2.0)]
    [InlineData(false, 0, 0, 1.0)]  // dislike is handled by Score, not by the weights
    [InlineData(null, 3, 0, 1.3)]
    [InlineData(null, 5, 0, 1.5)]
    [InlineData(null, 50, 0, 1.5)]  // times eaten stops adding at +0.5
    [InlineData(null, 0, 4, 1.2)]
    [InlineData(null, 0, 100, 1.25)] // interest stops adding at +0.25
    [InlineData(true, 100, 100, 2.75)]
    public void Preference_TimesEatenAndInterest_AreCapped(bool? liked, int timesEaten, int interest, double expected) =>
        Assert.Equal(expected, RankingCalculator.Preference(liked, timesEaten, interest), Precision);

    [Fact]
    public void RecencyFactor_FutureEatenAt_TreatedAsJustNow() =>
        Assert.Equal(0.0, RankingCalculator.RecencyFactor(Now.AddHours(1), Now, Cooldown), Precision);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void RecencyFactor_CooldownBelowOne_Throws(int cooldownDays) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => RankingCalculator.RecencyFactor(null, Now, cooldownDays));
}
