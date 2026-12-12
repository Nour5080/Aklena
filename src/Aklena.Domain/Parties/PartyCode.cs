using System.Buffers.Text;
using System.Security.Cryptography;

namespace Aklena.Domain.Parties;

/// <summary>The secret part of the party link (D-57): 128 random bits, 22 URL-safe characters.</summary>
public static class PartyCode
{
    public const int Length = 22;

    public static string New() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16));
}
