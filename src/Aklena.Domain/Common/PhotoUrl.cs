namespace Aklena.Domain.Common;

/// <summary>
/// Only https links to the sites our dish photos come from (D-100): the visitor's browser opens the link by itself,
/// so any other site could learn who visits us. The website's client/public/_headers has the same list (D-107).
/// </summary>
public static class PhotoUrl
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "www.themealdb.com",
        "upload.wikimedia.org",
        "thumb.wikimedia.org",
        "live.staticflickr.com"
    };

    public static bool IsValid(string? url) => HttpsUrl.IsValid(url) && AllowedHosts.Contains(new Uri(url!).Host);
}
