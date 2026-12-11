using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Common;

public class ArabicNormalizerTests
{
    [Theory]
    [InlineData("مَكرونة", "مكرونه")]
    [InlineData("إبراهيم", "ابراهيم")]
    [InlineData("أرز", "ارز")]
    [InlineData("آيس", "ايس")]
    [InlineData("مشوى", "مشوي")]
    [InlineData("كشـــري", "كشري")]
    [InlineData("  Béchamel  Pasta ", "béchamel pasta")]
    [InlineData("رز\t\nبلبن", "رز بلبن")]
    public void Normalize_UnifiesSpelling(string input, string expected)
    {
        Assert.Equal(expected, ArabicNormalizer.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_BlankInput_ReturnsEmpty(string? input)
    {
        Assert.Equal("", ArabicNormalizer.Normalize(input));
    }
}
