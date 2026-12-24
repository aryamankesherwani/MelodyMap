using System.Text;
using System.Text.Json;

namespace MelodyMap.Core;

/// <summary>
/// Loads songs from dataset JSON text and looks up missing labels for a song.
/// </summary>
public static class SongDataset
{
    public static SongParseResult LoadFromJson(string? jsonText)
    {
        var result = new SongParseResult();

        if (string.IsNullOrWhiteSpace(jsonText))
        {
            result.Problems.Add(new SongParseProblem
            {
                LineNumber = 1,
                Message = "Dataset JSON is empty."
            });
            return result;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(jsonText);
        }
        catch (JsonException ex)
        {
            var lineNumber = ex.LineNumber.HasValue ? (int)ex.LineNumber.Value + 1 : 1;
            result.Problems.Add(new SongParseProblem
            {
                LineNumber = lineNumber,
                Message = $"Invalid JSON: {ex.Message}"
            });
            return result;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = 1,
                    Message = "Dataset JSON must be an array of song objects."
                });
                return result;
            }

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var entryNumber = 0;

            foreach (var element in document.RootElement.EnumerateArray())
            {
                entryNumber++;

                if (element.ValueKind != JsonValueKind.Object)
                {
                    result.Problems.Add(new SongParseProblem
                    {
                        LineNumber = entryNumber,
                        Message = $"Entry {entryNumber} must be a JSON object."
                    });
                    continue;
                }

                var title = GetStringProperty(element, "Title");
                var artist = GetStringProperty(element, "Artist");

                if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(artist))
                {
                    result.Problems.Add(new SongParseProblem
                    {
                        LineNumber = entryNumber,
                        Message = "Entry is missing both Title and Artist."
                    });
                    continue;
                }

                if (string.IsNullOrEmpty(title))
                {
                    result.Problems.Add(new SongParseProblem
                    {
                        LineNumber = entryNumber,
                        Message = "Entry is missing a Title."
                    });
                    continue;
                }

                if (string.IsNullOrEmpty(artist))
                {
                    result.Problems.Add(new SongParseProblem
                    {
                        LineNumber = entryNumber,
                        Message = "Entry is missing an Artist."
                    });
                    continue;
                }

                var matchKey = BuildMatchKey(title, artist);
                if (!seenKeys.Add(matchKey))
                {
                    // Keep the first matching entry so dataset order determines the canonical record.
                    result.Problems.Add(new SongParseProblem
                    {
                        LineNumber = entryNumber,
                        Message = $"Duplicate entry for \"{title}\" by \"{artist}\"; keeping the first entry."
                    });
                    continue;
                }

                var language = GetStringProperty(element, "Language");
                var nationality = GetStringProperty(element, "ArtistNationality");
                var hasLanguage = !TextRules.IsMissingLabel(language);
                var hasNationality = !TextRules.IsMissingLabel(nationality);

                result.Songs.Add(new Song
                {
                    Title = title,
                    Artist = artist,
                    Language = hasLanguage ? language : "Unknown",
                    ArtistNationality = hasNationality ? nationality : "Unknown",
                    Source = "dataset",
                    Confidence = hasLanguage || hasNationality ? "high" : "unknown"
                });
            }
        }

        return result;
    }

    public static Song Lookup(Song song, IEnumerable<Song>? dataset)
    {
        ArgumentNullException.ThrowIfNull(song);

        var copy = CloneSong(song);

        if (dataset is null)
        {
            return copy;
        }

        var targetTitleWords = GetTitleKeyWords(song.Title);
        var targetArtistWords = TextRules.SplitWords(song.Artist);

        if (targetTitleWords.Length == 0 || targetArtistWords.Length == 0)
        {
            return copy;
        }

        var match = dataset.FirstOrDefault(entry =>
            entry is not null
            && TitleMatches(entry.Title, targetTitleWords)
            && ArtistMatches(entry.Artist, targetArtistWords));

        if (match is null)
        {
            return copy;
        }

        var filledAnyField = false;

        if (TextRules.IsMissingLabel(copy.Language) && !TextRules.IsMissingLabel(match.Language))
        {
            copy.Language = match.Language.Trim();
            filledAnyField = true;
        }

        if (TextRules.IsMissingLabel(copy.ArtistNationality) && !TextRules.IsMissingLabel(match.ArtistNationality))
        {
            copy.ArtistNationality = match.ArtistNationality.Trim();
            filledAnyField = true;
        }

        if (filledAnyField && !string.Equals(copy.Source, "user", StringComparison.OrdinalIgnoreCase))
        {
            // Preserve user Source and Confidence so dataset fills never downgrade user-supplied entries.
            copy.Source = "dataset";
            copy.Confidence = "high";
        }

        return copy;
    }

    private static Song CloneSong(Song song)
    {
        return new Song
        {
            Title = song.Title,
            Artist = song.Artist,
            Language = song.Language,
            ArtistNationality = song.ArtistNationality,
            Source = song.Source,
            Confidence = song.Confidence
        };
    }

    private static string GetStringProperty(JsonElement obj, string propertyName)
    {
        foreach (var property in obj.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString()?.Trim() ?? ""
                    : "";
            }
        }

        return "";
    }

    private static string BuildMatchKey(string? title, string? artist)
    {
        // Use a null separator so normalized title/artist boundaries cannot collide.
        return $"{TextRules.NormalizeSpaces(title)}\0{TextRules.NormalizeSpaces(artist)}";
    }

    private static bool TitleMatches(string? entryTitle, string[] requestedTitleWords)
    {
        var entryTitleWords = GetTitleKeyWords(entryTitle);
        return entryTitleWords.Length == requestedTitleWords.Length
            && entryTitleWords.SequenceEqual(requestedTitleWords, StringComparer.Ordinal);
    }

    private static bool ArtistMatches(string? entryArtist, string[] requestedArtistWords)
    {
        var firstArtistWords = TextRules.SplitWords(GetFirstArtist(entryArtist));
        if (firstArtistWords.Length == 0)
        {
            return false;
        }

        return TextRules.ContainsWordSequence(requestedArtistWords, firstArtistWords)
            || TextRules.ContainsWordSequence(firstArtistWords, requestedArtistWords);
    }

    private static string GetFirstArtist(string? artist)
    {
        if (string.IsNullOrWhiteSpace(artist))
        {
            return "";
        }

        var commaIndex = artist.IndexOf(',');
        return commaIndex >= 0 ? artist[..commaIndex] : artist;
    }

    private static string[] GetTitleKeyWords(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        var cleaned = RemoveBracketedText(title);
        cleaned = TrimFromFirstSpacedDash(cleaned);

        var keyWords = TextRules.SplitWords(cleaned);
        return keyWords.Length > 0 ? keyWords : TextRules.SplitWords(title);
    }

    private static string RemoveBracketedText(string value)
    {
        var builder = new StringBuilder(value.Length);
        var parenDepth = 0;
        var bracketDepth = 0;

        foreach (var ch in value)
        {
            if (ch == '(')
            {
                if (parenDepth == 0 && bracketDepth == 0)
                {
                    builder.Append(' ');
                }

                parenDepth++;
            }
            else if (ch == ')' && parenDepth > 0)
            {
                parenDepth--;
            }
            else if (ch == '[')
            {
                if (parenDepth == 0 && bracketDepth == 0)
                {
                    builder.Append(' ');
                }

                bracketDepth++;
            }
            else if (ch == ']' && bracketDepth > 0)
            {
                bracketDepth--;
            }
            else if (parenDepth == 0 && bracketDepth == 0)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    private static string TrimFromFirstSpacedDash(string value)
    {
        for (var i = 1; i < value.Length - 1; i++)
        {
            if (char.IsWhiteSpace(value[i - 1])
                && value[i] is '-' or '\u2013' or '\u2014'
                && char.IsWhiteSpace(value[i + 1]))
            {
                return value[..(i - 1)];
            }
        }

        return value;
    }
}
