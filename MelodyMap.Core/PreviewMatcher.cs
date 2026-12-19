using System.Globalization;
using System.Text;
using System.Text.Json;

namespace MelodyMap.Core;

/// <summary>
/// Selects a safe, matching song preview from an iTunes Search API JSON response.
/// </summary>
public static class PreviewMatcher
{
    private static readonly string[] MediaAllowedDomains = ["itunes.apple.com", "mzstatic.com"];
    private static readonly string[] TrackViewAllowedDomains = ["itunes.apple.com", "mzstatic.com", "music.apple.com"];

    public static PreviewInfo? ChooseMatch(string? title, string? artist, string? itunesJson)
    {
        var requestedTitleWords = SplitIntoWords(title);
        var requestedArtistWords = SplitIntoWords(artist);

        if (requestedTitleWords.Length == 0
            || requestedArtistWords.Length == 0
            || string.IsNullOrWhiteSpace(itunesJson))
        {
            return null;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(itunesJson);
        }
        catch (JsonException)
        {
            return null;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (!document.RootElement.TryGetProperty("results", out var resultsElement)
                || resultsElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var item in resultsElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var resultArtist = GetStringProperty(item, "artistName");
                var resultTrack = GetStringProperty(item, "trackName");

                if (!ArtistMatches(resultArtist, requestedArtistWords)
                    || !TitleMatches(resultTrack, requestedTitleWords))
                {
                    continue;
                }

                var previewUrl = GetSafeUrl(GetStringProperty(item, "previewUrl"), MediaAllowedDomains);
                if (previewUrl is null)
                {
                    // Reject the whole result if the preview audio URL is missing or untrusted.
                    continue;
                }

                var artworkUrl = GetSafeUrl(GetStringProperty(item, "artworkUrl100"), MediaAllowedDomains);
                var trackViewUrl = GetSafeUrl(GetStringProperty(item, "trackViewUrl"), TrackViewAllowedDomains);

                return new PreviewInfo
                {
                    TrackName = resultTrack,
                    ArtistName = resultArtist,
                    PreviewUrl = previewUrl,
                    ArtworkUrl = artworkUrl,
                    TrackViewUrl = trackViewUrl
                };
            }
        }

        return null;
    }

    private static bool ArtistMatches(string resultArtist, string[] requestedArtistWords)
    {
        var resultArtistWords = SplitIntoWords(resultArtist);
        return ContainsWordSequence(resultArtistWords, requestedArtistWords);
    }

    private static bool TitleMatches(string resultTrack, string[] requestedTitleWords)
    {
        var resultTrackWords = SplitIntoWords(resultTrack);
        if (resultTrackWords.Length == 0)
        {
            return false;
        }

        // Accept either direction so soundtrack suffixes or shorter track names still match.
        return ContainsWordSequence(resultTrackWords, requestedTitleWords)
            || ContainsWordSequence(requestedTitleWords, resultTrackWords);
    }

    private static bool ContainsWordSequence(string[] haystack, string[] needle)
    {
        if (needle.Length == 0 || needle.Length > haystack.Length)
        {
            return false;
        }

        for (var start = 0; start <= haystack.Length - needle.Length; start++)
        {
            var matched = true;
            for (var offset = 0; offset < needle.Length; offset++)
            {
                if (!string.Equals(haystack[start + offset], needle[offset], StringComparison.Ordinal))
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
            {
                return true;
            }
        }

        return false;
    }

    private static string[] SplitIntoWords(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var lower = value.ToLowerInvariant();
        var words = new List<string>();
        var current = new StringBuilder();

        foreach (var ch in lower)
        {
            if (IsWordCharacter(ch))
            {
                current.Append(ch);
            }
            else if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words.ToArray();
    }

    private static bool IsWordCharacter(char ch)
    {
        if (char.IsLetterOrDigit(ch))
        {
            return true;
        }

        // Keep combining marks (such as Devanagari vowel signs) inside the word they modify.
        var category = CharUnicodeInfo.GetUnicodeCategory(ch);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }

    private static string? GetSafeUrl(string candidate, string[] allowedDomains)
    {
        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!uri.IsDefaultPort)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return null;
        }

        var host = uri.Host.TrimEnd('.');
        if (!IsAllowedHost(host, allowedDomains))
        {
            return null;
        }

        // Return the parsed URI text so the validated value is the one passed to callers.
        return uri.AbsoluteUri;
    }

    private static bool IsAllowedHost(string host, string[] allowedDomains)
    {
        foreach (var domain in allowedDomains)
        {
            // Leading dot stops lookalike domains such as "evil-mzstatic.com" from passing.
            if (string.Equals(host, domain, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string GetStringProperty(JsonElement obj, string propertyName)
    {
        if (obj.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString()?.Trim() ?? "";
        }

        return "";
    }
}
