using Aklena.Domain.Common;

namespace Aklena.Domain.Tests.Common;

public class PersonNameTests
{
    [Theory]
    [InlineData("Nour")]
    [InlineData("نور علي")]
    [InlineData("مُنى")] // a vowel mark
    [InlineData("منـى")] // a tatweel
    [InlineData("O'Neil-2")]
    [InlineData("José")]
    [InlineData("\U0001F600")] // a smiley
    [InlineData("Nour \u2764\uFE0F")] // a red heart: the second character asks for the colored one
    public void IsReadable_NormalNames(string name) => Assert.True(PersonName.IsReadable(name));

    [Theory]
    [InlineData("No\u200Bur")] // zero width space
    [InlineData("منى\u200F")] // right-to-left mark
    [InlineData("No\u200Dur")] // zero width joiner
    [InlineData("\u202Eruon")] // turns the text after it around
    [InlineData("\u2066Nour\u2069")] // the newer way to do the same
    [InlineData("No\u00ADur")] // soft hyphen
    [InlineData("\uFEFFNour")] // byte order mark
    [InlineData("No\u0000ur")] // control characters
    [InlineData("No\nur")]
    [InlineData("No\u2028ur")] // line separator
    [InlineData("No\u034Fur")] // combining grapheme joiner
    [InlineData("\u3164")] // a letter that is drawn as nothing
    [InlineData("\u115F\u1160\uFFA0")] // and three more
    [InlineData("\u2800")] // braille with no dots
    [InlineData("\uDB40\uDC41Nour")] // a tag character, outside the 16-bit range
    public void IsReadable_HiddenCharacters_False(string name) => Assert.False(PersonName.IsReadable(name));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\uFE0F")]
    [InlineData("\u064E")] // a vowel mark with no letter
    public void IsReadable_NothingToRead_False(string name) => Assert.False(PersonName.IsReadable(name));
}
