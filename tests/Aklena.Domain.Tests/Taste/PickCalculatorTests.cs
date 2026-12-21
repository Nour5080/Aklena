using Aklena.Domain.Taste;

namespace Aklena.Domain.Tests.Taste;

/// <summary>The rolls are passed in, so every test knows exactly which dish must come out.</summary>
public class PickCalculatorTests
{
    private static readonly PickCandidate InFridge = new(Eaten(1), Score: 1.1, MatchPercent: 80);
    private static readonly PickCandidate Liked = new(Eaten(1) with { Liked = true }, Score: 2.1, MatchPercent: 0);
    private static readonly PickCandidate New = new(DishSignals.None, Score: 1, MatchPercent: null);
    private static readonly PickCandidate Unrated = new(Eaten(1), Score: 1.1, MatchPercent: 0);

    private static DishSignals Eaten(int times) => new(null, times, 0, DateTime.UtcNow.AddDays(-30));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.49, 0)]
    [InlineData(0.51, 1)]
    [InlineData(0.79, 1)]
    [InlineData(0.81, 2)]
    [InlineData(0.999, 2)]
    public void Choose_GroupsAre50Fridge30Liked20New(double groupRoll, int expected) =>
        Assert.Equal(expected, PickCalculator.Choose([InFridge, Liked, New], groupRoll, 0));

    [Theory]
    [InlineData(0.59, 0)] // 30 of the 50 that are left
    [InlineData(0.61, 1)]
    public void Choose_EmptyGroupGivesItsShareToTheOthers(double groupRoll, int expected) =>
        Assert.Equal(expected, PickCalculator.Choose([Liked, New], groupRoll, 0));

    [Theory]
    [InlineData(49, 1)] // too little to count: only the liked one has a group
    [InlineData(50, 0)]
    public void Choose_FridgeNeedsHalfOfTheIngredients(int percent, int expected) =>
        Assert.Equal(expected, PickCalculator.Choose([InFridge with { MatchPercent = percent }, Liked], 0, 0));

    [Fact]
    public void Choose_InsideAGroup_BetterDishHasMoreChance()
    {
        // Weights 0.5² and 1²: the first one has a fifth of the chance.
        PickCandidate[] fridge =
        [
            InFridge with { Score = 1, MatchPercent = 50 },
            InFridge with { Score = 1, MatchPercent = 100 }
        ];

        Assert.Equal(0, PickCalculator.Choose(fridge, 0, 0.19));
        Assert.Equal(1, PickCalculator.Choose(fridge, 0, 0.21));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.5)]
    [InlineData(0.999)]
    public void Choose_RestingDishWaits(double roll)
    {
        var resting = Liked with { Score = 0.6, MatchPercent = 100 };

        Assert.Equal(1, PickCalculator.Choose([resting, New], roll, roll));
    }

    [Fact]
    public void Choose_OnlyRestingDishes_StillPicksOne() =>
        Assert.Equal(0, PickCalculator.Choose([Liked with { Score = 0 }], 0.999, 0.999));

    [Fact]
    public void Choose_UnratedDishes_OnlyWhenNothingIsNew()
    {
        Assert.Equal(1, PickCalculator.Choose([Unrated, New], 0.999, 0));
        Assert.Equal(1, PickCalculator.Choose([Liked, Unrated], 0.999, 0));
    }

    [Fact]
    public void Choose_EveryNewDishCanComeOut()
    {
        var dishes = Enumerable.Repeat(New, 44).ToArray();

        var chosen = Enumerable.Range(0, 44).Select(i => PickCalculator.Choose(dishes, 0.5, (i + 0.5) / 44));

        Assert.Equal(Enumerable.Range(0, 44), chosen);
    }

    [Fact]
    public void Choose_NoDishes_Throws() =>
        Assert.Throws<ArgumentException>(() => PickCalculator.Choose([], 0, 0));
}
