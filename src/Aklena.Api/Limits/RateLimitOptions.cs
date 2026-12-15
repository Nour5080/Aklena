namespace Aklena.Api.Limits;

/// <summary>Requests allowed in one minute (D-72). Change them in the "RateLimits" settings, e.g. RateLimits:AuthPerMinute.</summary>
public class RateLimitOptions
{
    public const string Section = "RateLimits";

    /// <summary>Register, login, change password and log out everywhere together, per address.</summary>
    public int AuthPerMinute { get; set; } = 10;

    /// <summary>Joining a party, per address. A whole family can join from one home network.</summary>
    public int JoinPerMinute { get; set; } = 30;

    /// <summary>Everything, per person: a user, a party guest, or an address for visitors.</summary>
    public int PerMinute { get; set; } = 300;
}
