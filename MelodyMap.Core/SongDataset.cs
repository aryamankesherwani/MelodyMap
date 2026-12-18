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
                var hasLanguage = IsProvidedLabel(language);
                var hasNationality = IsProvidedLabel(nationality);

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

        var targetKey = BuildMatchKey(song.Title, song.Artist);
        var match = dataset.FirstOrDefault(entry =>
            entry is not null
            && string.Equals(BuildMatchKey(entry.Title, entry.Artist), targetKey, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            return copy;
        }

        var filledAnyField = false;

        if (!IsProvidedLabel(copy.Language) && IsProvidedLabel(match.Language))
        {
            copy.Language = match.Language.Trim();
            filledAnyField = true;
        }

        if (!IsProvidedLabel(copy.ArtistNationality) && IsProvidedLabel(match.ArtistNationality))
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

    private static bool IsProvidedLabel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        // Treat "Unknown" (any capitalization, with surrounding spaces) as missing.
        return !string.Equals(value.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildMatchKey(string? title, string? artist)
    {
        // Use a null separator so normalized title/artist boundaries cannot collide.
        return $"{NormalizeText(title)}\0{NormalizeText(artist)}";
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
