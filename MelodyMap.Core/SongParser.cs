namespace MelodyMap.Core;

/// <summary>
/// Parses a pasted playlist where each line has the form "Title - Artist".
/// </summary>
public static class SongParser
{
    public const int MaxPastedSongs = 50;

    // Accept standard hyphens as well as en and em dashes copied from music apps or websites.
    private static readonly string[] Separators = [" - ", " \u2013 ", " \u2014 "];

    public static SongParseResult ParsePastedList(string? text)
    {
        var result = new SongParseResult();

        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }

        // Normalize Windows (\r\n) and old Mac (\r) line endings before splitting.
        var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

        for (var i = 0; i < lines.Length; i++)
        {
            var rawLine = lines[i];
            var lineNumber = i + 1;

            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            if (result.Songs.Count >= MaxPastedSongs)
            {
                // Report once when the paste cap is exceeded instead of flooding problems for long pastes.
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = lineNumber,
                    Message = $"Only the first {MaxPastedSongs} songs were kept; extra lines starting at line {lineNumber} were ignored."
                });
                break;
            }

            var (separatorIndex, separatorLength) = FindLastSeparator(rawLine);
            if (separatorIndex < 0)
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = lineNumber,
                    Message = DescribeMissingSeparatorProblem(rawLine.Trim())
                });
                continue;
            }

            var title = rawLine[..separatorIndex].Trim();
            var artist = rawLine[(separatorIndex + separatorLength)..].Trim();

            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(artist))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = lineNumber,
                    Message = "Line is missing both title and artist."
                });
                continue;
            }

            if (string.IsNullOrEmpty(title))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = lineNumber,
                    Message = "Line is missing a title before the separator."
                });
                continue;
            }

            if (string.IsNullOrEmpty(artist))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = lineNumber,
                    Message = "Line is missing an artist after the separator."
                });
                continue;
            }

            result.Songs.Add(new Song
            {
                Title = title,
                Artist = artist
            });
        }

        return result;
    }

    private static (int Index, int Length) FindLastSeparator(string line)
    {
        var bestIndex = -1;
        var bestLength = 0;

        // Splitting on the last spaced dash keeps hyphens inside song titles intact.
        foreach (var separator in Separators)
        {
            var index = line.LastIndexOf(separator, StringComparison.Ordinal);
            if (index > bestIndex)
            {
                bestIndex = index;
                bestLength = separator.Length;
            }
        }

        return (bestIndex, bestLength);
    }

    private static string DescribeMissingSeparatorProblem(string trimmedLine)
    {
        if (trimmedLine.EndsWith(" -", StringComparison.Ordinal)
            || trimmedLine.EndsWith(" \u2013", StringComparison.Ordinal)
            || trimmedLine.EndsWith(" \u2014", StringComparison.Ordinal))
        {
            return "Line is missing an artist after the separator.";
        }

        if (trimmedLine.StartsWith("- ", StringComparison.Ordinal)
            || trimmedLine.StartsWith("\u2013 ", StringComparison.Ordinal)
            || trimmedLine.StartsWith("\u2014 ", StringComparison.Ordinal))
        {
            return "Line is missing a title before the separator.";
        }

        return "Line is missing a \" - \" separator. Use \"Title - Artist\" format.";
    }
}
