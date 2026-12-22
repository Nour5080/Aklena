namespace Aklena.Api;

/// <summary>
/// The API sends data, never a page (D-107): a browser must not guess another type for an answer, show it in a
/// frame, or keep a copy, since answers hold logins and personal lists. The website has its own headers,
/// in client/public/_headers.
/// </summary>
public static class SecurityHeaders
{
    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        // At the last moment: the error handler empties the answer first, and would take them out.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            headers.CacheControl = "no-store";
            return Task.CompletedTask;
        });
        return next(context);
    });
}
