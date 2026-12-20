namespace MelodyMap.Web.Services;

/// <summary>
/// Holds the Content-Security-Policy header value used outside Development.
/// </summary>
public static class ContentSecurityPolicy
{
    private const string Policy =
        "default-src 'self'; " +
        "img-src 'self' data: https://*.mzstatic.com https://*.itunes.apple.com; " +
        "media-src https://*.itunes.apple.com https://*.mzstatic.com; " +
        "style-src 'self'; " +
        "script-src 'none'; " +
        "object-src 'none'; " +
        "base-uri 'self'; " +
        "form-action 'self'; " +
        "frame-ancestors 'none'";

    public static string Build() => Policy;
}
