using System.Globalization;
using System.Text;
using System.Text.Json;

namespace MelodyMap.Core;

/// <summary>
/// Selects a safe, matching song preview from an iTunes Search API JSON response.
/// </summary>
public static class PreviewMatcher
{
    private const int ExactTitleRank = 0;
    private const int FromSuffixRank = 1;
    private const int OtherMatchRank = 2;

    private static readonly string[] MediaAllowedDomains = ["itunes.apple.com", "mzstatic.com"];
    private static readonly string[] TrackViewAllowedDomains = ["itunes.apple.com", "mzstatic.com", "music.apple.com"];

    // Multi-word entries ("lo fi", "sped up") match consecutive word tokens after splitting.
    private static readonly string[][] VersionWordSequences =
    [
        ["remix"],
        ["mix"],
        ["lofi"],
        ["lo", "fi"],
        ["flip"],
        ["edit"],
        ["karaoke"],
        ["instrumental"],
        ["cover"],
        ["slowed"],
        ["reverb"],
        ["sped", "up"],
        ["acoustic"],
        ["unplugged"],
        ["live"],
        ["mashup"],
        ["tribute"],
        ["reprise"],
        ["dance"]
    ];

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

            PreviewInfo? bestMatch = null;
            var bestRank = int.MaxValue;
            var bestExtraWords = int.MaxValue;

            foreach (var item in resultsElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var resultArtist = GetStringProperty(item, "artistName");
                var resultTrack = GetStringProperty(item, "trackName");
                var resultTrackWords = SplitIntoWords(resultTrack);

                if (!ArtistMatches(resultArtist, requestedArtistWords)
                    || !TitleMatches(resultTrackWords, requestedTitleWords))
                {
                    continue;
                }

                var resultCollectionWords = SplitIntoWords(GetStringProperty(item, "collectionName"));
                if (HasUnrequestedVersionWord(resultTrackWords, resultCollectionWords, requestedTitleWords))
                {
                    continue;
                }

                var previewUrl = GetSafeUrl(GetStringProperty(item, "previewUrl"), MediaAllowedDomains);
                if (previewUrl is null)
                {
                    // Reject the whole result if the preview audio URL is missing or untrusted.
                    continue;
                }

                var rank = GetMatchRank(resultTrack, resultTrackWords, requestedTitleWords);
                var extraWords = rank == OtherMatchRank
                    ? Math.Abs(resultTrackWords.Length - requestedTitleWords.Length)
                    : 0;

                // Only replace on a strictly better match so Apple's order wins any tie.
                if (rank > bestRank || (rank == bestRank && extraWords >= bestExtraWords))
                {
                    continue;
                }

                var artworkUrl = GetSafeUrl(GetStringProperty(item, "artworkUrl100"), MediaAllowedDomains);
                var trackViewUrl = GetSafeUrl(GetStringProperty(item, "trackViewUrl"), TrackViewAllowedDomains);

                bestRank = rank;
                bestExtraWords = extraWords;
                bestMatch = new PreviewInfo
                {
                    TrackName = resultTrack,
                    ArtistName = resultArtist,
                    PreviewUrl = previewUrl,
                    ArtworkUrl = artworkUrl,
                    TrackViewUrl = trackViewUrl
                };
            }

            return bestMatch;
        }
    }

    private static bool ArtistMatches(string resultArtist, string[] requestedArtistWords)
    {
        var resultArtistWords = SplitIntoWords(resultArtist);
        return ContainsWordSequence(resultArtistWords, requestedArtistWords);
    }

    private static bool TitleMatches(string[] resultTrackWords, string[] requestedTitleWords)
    {
        if (resultTrackWords.Length == 0)
        {
            return false;
        }

        // Accept either direction so soundtrack suffixes or shorter track names still match.
        return ContainsWordSequence(resultTrackWords, requestedTitleWords)
            || ContainsWordSequence(requestedTitleWords, resultTrackWords);
    }

    private static bool HasUnrequestedVersionWord(
        string[] resultTrackWords,
        string[] resultCollectionWords,
        string[] requestedTitleWords)
    {
        foreach (var versionWords in VersionWordSequences)
        {
            // Keep alternate versions when the user explicitly asked for that word in the title.
            if (ContainsWordSequence(requestedTitleWords, versionWords))
            {
                continue;
            }

            if (ContainsWordSequence(resultTrackWords, versionWords)
                || ContainsWordSequence(resultCollectionWords, versionWords))
            {
                return true;
            }
        }

        return false;
    }

    private static int GetMatchRank(string resultTrack, string[] resultTrackWords, string[] requestedTitleWords)
    {
        if (resultTrackWords.Length == requestedTitleWords.Length
            && ContainsWordSequence(resultTrackWords, requestedTitleWords))
        {
            return ExactTitleRank;
        }

        if (StartsWithTitleFollowedByFromPart(resultTrack, requestedTitleWords))
        {
            return FromSuffixRank;
        }

        return OtherMatchRank;
    }

    private static bool StartsWithTitleFollowedByFromPart(string resultTrack, string[] requestedTitleWords)
    {
        var lower = resultTrack.ToLowerInvariant();
        var index = 0;

        // Walk using the same word boundaries as SplitIntoWords so we can check the exact separator.
        foreach (var expectedWord in requestedTitleWords)
        {
            while (index < lower.Length && !IsWordCharacter(lower[index]))
            {
                index++;
            }

            var wordStart = index;
            while (index < lower.Length && IsWordCharacter(lower[index]))
            {
                index++;
            }

            if (!string.Equals(lower[wordStart..index], expectedWord, StringComparison.Ordinal))
            {
                return false;
            }
        }

        // Skip whitespace and any closing bracket wrapping the matched title (e.g. "Kesariya (Remix) [From ...]").
        while (index < lower.Length && (char.IsWhiteSpace(lower[index]) || lower[index] is ')' or ']' or '}'))
        {
            index++;
        }

        if (index >= lower.Length || !IsPartSeparator(lower[index]))
        {
            return false;
        }

        index++;
        while (index < lower.Length && (char.IsWhiteSpace(lower[index]) || IsPartSeparator(lower[index])))
        {
            index++;
        }

        // Stop on closing brackets or punctuation so empty brackets like "()" do not fall through to "from".
        if (index >= lower.Length || !IsWordCharacter(lower[index]))
        {
            return false;
        }

        var firstWordStart = index;
        while (index < lower.Length && IsWordCharacter(lower[index]))
        {
            index++;
        }

        return string.Equals(lower[firstWordStart..index], "from", StringComparison.Ordinal);
    }

    private static bool IsPartSeparator(char ch)
    {
        return ch is '(' or '[' or '{' or '-' or '\u2013' or '\u2014';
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
