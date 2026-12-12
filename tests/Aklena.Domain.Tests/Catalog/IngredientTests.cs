using Aklena.Domain.Catalog;
using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Catalog;

public class IngredientTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", "  ")]
    public void Ingredient_NeedsAName(string? nameAr, string? nameEn)
    {
        var error = Assert.Throws<DomainException>(() => new Ingredient(nameAr, nameEn));

        Assert.Equal("An ingredient needs an Arabic or an English name.", error.Message);
    }

    [Fact]
    public void Ingredient_NameTooLong_Throws()
    {
        var error = Assert.Throws<DomainException>(() => new Ingredient(null, new string('a', Ingredient.MaxNameLength + 1)));

        Assert.Equal("An ingredient name can be at most 100 characters.", error.Message);
    }

    [Fact]
    public void Ingredient_NamesAreTrimmed_BlankBecomesNull()
    {
        var ingredient = new Ingredient("  ", "  Red   Onions ");

        Assert.Null(ingredient.NameAr);
        Assert.Equal("Red Onions", ingredient.NameEn);
    }

    [Fact]
    public void Ingredient_SearchText_IsNormalized()
    {
        var ingredient = new Ingredient("طماطة", "Tomatoes");

        Assert.Equal("طماطه tomatoes", ingredient.SearchText);

        ingredient.Rename("بصلة", null);
        Assert.Equal("بصله", ingredient.SearchText);
    }

    [Fact]
    public void Ingredient_CountsAs_MainIngredient()
    {
        var onion = new Ingredient("بصل", "Onion");
        var redOnions = new Ingredient("بصل أحمر", "Red Onions");

        redOnions.CountAs(onion);
        Assert.Same(onion, redOnions.MainIngredient);

        redOnions.CountAs(null);
        Assert.Null(redOnions.MainIngredient);
        Assert.Null(redOnions.MainIngredientId);
    }

    [Fact]
    public void Ingredient_MainCannotHaveAMain()
    {
        var onion = new Ingredient("بصل", "Onion");
        var onions = new Ingredient(null, "Onions");
        var redOnions = new Ingredient(null, "Red Onions");
        onions.CountAs(onion);

        var error = Assert.Throws<DomainException>(() => redOnions.CountAs(onions));

        Assert.Equal("The main ingredient already counts as another one.", error.Message);
    }

    [Fact]
    public void Ingredient_CannotCountAsItself()
    {
        var onion = new Ingredient("بصل", "Onion");

        Assert.Throws<DomainException>(() => onion.CountAs(onion));
    }
}
