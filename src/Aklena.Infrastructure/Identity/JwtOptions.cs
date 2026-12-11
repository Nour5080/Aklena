using System.Text;

namespace Aklena.Infrastructure.Identity;

public class JwtOptions
{
    public const string Section = "Jwt";
    public const string Issuer = "Aklena";
    public const string Audience = "Aklena";
    public const string RoleClaim = "role";

    private const int MinKeyBytes = 32; // HS256 needs a key of at least 256 bits.

    /// <summary>Signs every token, so anyone who has it can log in as anyone. Set it in user-secrets.</summary>
    public string Key { get; set; } = "";

    public byte[] KeyBytes => Encoding.UTF8.GetBytes(Key);

    public bool HasStrongKey => KeyBytes.Length >= MinKeyBytes;
}
