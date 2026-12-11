namespace Aklena.Domain.Common;

/// <summary>Accepts only absolute https links, so "javascript:" and similar never reach a page.</summary>
public static class HttpsUrl
{
    public static bool IsValid(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
