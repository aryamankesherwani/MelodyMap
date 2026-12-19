namespace MelodyMap.Core;

/// <summary>
/// Builds plain Spotify search links without calling the Spotify API.
/// </summary>
public static class SpotifyLink
{
    private const string SearchBaseUrl = "https://open.spotify.com/search/";

    public static string? BuildSearchUrl(string? title, string? artist)
    {
        var parts = new[] { title?.Trim(), artist?.Trim() }
            .Where(part => !string.IsNullOrEmpty(part))
            .ToArray();

        if (parts.Length == 0)
        {
            return null;
        }

        var query = string.Join(' ', parts);
        // EscapeDataString encodes spaces as %20 for the URL path segment.
        return SearchBaseUrl + Uri.EscapeDataString(query);
    }
}
