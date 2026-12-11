using System.Text;

namespace Aklena.Domain.Common;

/// <summary>Unifies spelling variants so "مكرونه" and "مكرونة" match in search (D-23).</summary>
public static class ArabicNormalizer
{
    private const char FirstDiacritic = 'ً';
    private const char LastDiacritic = 'ْ';
    private const char Tatweel = 'ـ';

    public static string Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s))
            return "";

        var result = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c is (>= FirstDiacritic and <= LastDiacritic) or Tatweel)
                continue;

            if (char.IsWhiteSpace(c))
            {
                // Keep one space between words, none at the start.
                if (result.Length > 0 && result[^1] != ' ')
                    result.Append(' ');
                continue;
            }

            result.Append(c switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                _ => char.ToLowerInvariant(c)
            });
        }

        return result.ToString().TrimEnd();
    }
}
