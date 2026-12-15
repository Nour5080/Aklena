using System.Globalization;
using System.Text;

namespace Aklena.Domain.Common;

/// <summary>
/// Names people choose: what you see must be all there is (D-77). A hidden character makes a second "Nour" that
/// looks the same as the first, and some of them turn the text around them the other way.
/// </summary>
public static class PersonName
{
    public const string NotReadable = "The name must have visible characters only.";

    // Drawn as nothing, although Unicode counts them as letters, marks or symbols.
    private const string Blanks = "\u034F\u115F\u1160\u17B4\u17B5\u2800\u3164\uFFA0";

    /// <summary>No hidden or control characters, and something to read. Normal emojis are fine.</summary>
    public static bool IsReadable(string name)
    {
        var hasSomethingToRead = false;

        // A rune is a whole character; a C# char is only half of an emoji.
        foreach (var rune in name.EnumerateRunes())
        {
            if (rune.IsBmp && Blanks.Contains((char)rune.Value))
                return false;

            switch (Rune.GetUnicodeCategory(rune))
            {
                case UnicodeCategory.Control:
                case UnicodeCategory.Format:
                case UnicodeCategory.LineSeparator:
                case UnicodeCategory.ParagraphSeparator:
                    return false;

                case UnicodeCategory.SpaceSeparator:
                case UnicodeCategory.NonSpacingMark: // a vowel mark needs a letter to sit on
                case UnicodeCategory.SpacingCombiningMark:
                case UnicodeCategory.EnclosingMark:
                    break;

                default:
                    hasSomethingToRead = true;
                    break;
            }
        }

        return hasSomethingToRead;
    }
}
