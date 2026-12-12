using Aklena.Domain.Catalog;

namespace Aklena.Domain.Tests.Catalog;

public class FridgeMatchTests
{
    private const int Rice = 1, Onion = 2, Tomato = 3, Salt = 4, Pepper = 5;

    private static (int MainId, bool IsStaple) Needs(int id) => (id, false);
    private static (int MainId, bool IsStaple) Staple(int id) => (id, true);

    [Fact]
    public void FridgeMatch_AllAvailable_Is100() =>
        Assert.Equal(100, FridgeMatch.Percent([Needs(Rice), Needs(Onion)], new HashSet<int> { Rice, Onion, Tomato }));

    [Fact]
    public void FridgeMatch_NothingAvailable_IsZero() =>
        Assert.Equal(0, FridgeMatch.Percent([Needs(Rice), Needs(Onion)], new HashSet<int> { Tomato }));

    [Fact]
    public void FridgeMatch_Partial_RoundsDown()
    {
        // 2 of 3 = 66.7 %: shown as 66, so only a dish you can fully make shows 100.
        Assert.Equal(66, FridgeMatch.Percent([Needs(Rice), Needs(Onion), Needs(Tomato)], new HashSet<int> { Rice, Onion }));
    }

    [Fact]
    public void FridgeMatch_StaplesIgnored() =>
        Assert.Equal(100, FridgeMatch.Percent([Needs(Rice), Staple(Salt), Staple(Pepper)], new HashSet<int> { Rice }));

    [Fact]
    public void FridgeMatch_DuplicateIngredientCountsOnce()
    {
        // Two rows for onion (for example Onion and Onions that count as Onion): one ingredient to have.
        Assert.Equal(50, FridgeMatch.Percent([Needs(Onion), Needs(Onion), Needs(Rice)], new HashSet<int> { Onion }));
    }

    [Fact]
    public void FridgeMatch_CountsAsMainIngredient()
    {
        // The caller passes MainIngredientId ?? Id, so "Red Onions" arrives as Onion.
        const int redOnionsMainId = Onion;
        Assert.Equal(100, FridgeMatch.Percent([Needs(redOnionsMainId)], new HashSet<int> { Onion }));
    }

    [Fact]
    public void FridgeMatch_OnlyStaples_IsNull() =>
        Assert.Null(FridgeMatch.Percent([Staple(Salt)], new HashSet<int> { Rice }));

    [Fact]
    public void FridgeMatch_NoIngredients_IsNull() =>
        Assert.Null(FridgeMatch.Percent([], new HashSet<int> { Rice }));
}
