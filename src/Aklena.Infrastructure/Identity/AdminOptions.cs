namespace Aklena.Infrastructure.Identity;

/// <summary>The first admin account. Set both values in user-secrets, never in appsettings.</summary>
public class AdminOptions
{
    public const string Section = "Admin";

    public string? Email { get; set; }
    public string? Password { get; set; }
}
