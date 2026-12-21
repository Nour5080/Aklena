namespace Aklena.Domain.Taste;

/// <summary>A dish that "pick for me" may take. The caller leaves out the disliked ones.</summary>
/// <param name="Score">From <see cref="RankingCalculator.Score"/>.</param>
/// <param name="MatchPercent">How much of it the user has at home; null when unknown.</param>
public record PickCandidate(DishSignals Signals, double Score, int? MatchPercent);

/// <summary>
/// The "pick for me" rule (D-85): first a group (fridge, liked or new), then a dish inside it.
/// The random numbers come from the caller, so the rule itself can be tested.
/// </summary>
public static class PickCalculator
{
    private const double FridgeShare = 0.5;
    private const double LikedShare = 0.3;
    private const double NewShare = 0.2;

    /// <summary>From this % of its ingredients on, a dish counts as "I have most of it".</summary>
    private const int HighMatchPercent = 50;

    /// <summary>So a dish eaten a moment ago (score 0) still has a chance when nothing else is left.</summary>
    private const double SmallestScore = 0.01;

    /// <summary>The index of the chosen dish.</summary>
    /// <param name="groupRoll">Random, from 0 up to 1 (not 1 itself).</param>
    /// <param name="dishRoll">The same, for the dish inside the group.</param>
    public static int Choose(IReadOnlyList<PickCandidate> candidates, double groupRoll, double dishRoll)
    {
        if (candidates.Count == 0)
            throw new ArgumentException("There is no dish to choose from.", nameof(candidates));

        // Below neutral = eaten lately and still resting: an unknown dish is the better choice today.
        var rested = Indexes(candidates, c => c.Score >= RankingCalculator.Neutral);
        var fridge = rested.Where(i => candidates[i].MatchPercent >= HighMatchPercent).ToList();
        var liked = rested.Where(i => candidates[i].Signals.Liked == true).ToList();
        var unrated = rested.Where(i => candidates[i].Signals.Liked is null).ToList();
        var untried = unrated.Where(i => candidates[i].Signals.TimesEaten == 0).ToList();

        // An empty group is left out, so its share goes to the others.
        var groups = new[]
        {
            (Share: FridgeShare, Dishes: fridge, UsesFridge: true),
            (Share: LikedShare, Dishes: liked, UsesFridge: false),
            (Share: NewShare, Dishes: untried.Count > 0 ? untried : unrated, UsesFridge: false)
        }.Where(g => g.Dishes.Count > 0).ToList();

        if (groups.Count == 0)
            return Draw(Indexes(candidates, _ => true), i => Weight(candidates[i]), dishRoll);

        var group = Draw(groups, g => g.Share, groupRoll);
        return Draw(
            group.Dishes,
            i => Weight(candidates[i]) * (group.UsesFridge ? Square(candidates[i].MatchPercent!.Value / 100.0) : 1),
            dishRoll);
    }

    /// <summary>Squared, so a dish with twice the score has four times the chance.</summary>
    private static double Weight(PickCandidate candidate) => Square(Math.Max(candidate.Score, SmallestScore));

    private static double Square(double x) => x * x;

    private static List<int> Indexes(IReadOnlyList<PickCandidate> candidates, Func<PickCandidate, bool> isIn) =>
        Enumerable.Range(0, candidates.Count).Where(i => isIn(candidates[i])).ToList();

    /// <summary>The items lie side by side, each as wide as its weight; the roll points at one of them.</summary>
    private static T Draw<T>(IReadOnlyList<T> items, Func<T, double> weight, double roll)
    {
        var target = roll * items.Sum(weight);
        foreach (var item in items)
        {
            target -= weight(item);
            if (target < 0)
                return item;
        }

        return items[^1]; // rounding left nothing to point at
    }
}
