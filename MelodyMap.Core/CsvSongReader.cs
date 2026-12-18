using System.Text;

namespace MelodyMap.Core;

/// <summary>
/// Reads songs from CSV text with a header row and optional classification columns.
/// </summary>
public static class CsvSongReader
{
    public const int MaxCsvSongs = 100;

    public static SongParseResult Read(string? csvText)
    {
        var result = new SongParseResult();

        if (string.IsNullOrWhiteSpace(csvText))
        {
            result.Problems.Add(new SongParseProblem
            {
                LineNumber = 1,
                Message = "CSV input is empty. A header row with Title and Artist is required."
            });
            return result;
        }

        // Remove a UTF-8 BOM if the file came from Excel or Windows Notepad.
        if (csvText[0] == '\uFEFF')
        {
            csvText = csvText[1..];
            if (string.IsNullOrWhiteSpace(csvText))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = 1,
                    Message = "CSV input is empty. A header row with Title and Artist is required."
                });
                return result;
            }
        }

        var (rows, parseProblems) = ParseCsvRows(csvText);
        result.Problems.AddRange(parseProblems);
        var nonBlankRows = rows.Where(row => !IsBlankRow(row.Fields)).ToList();

        if (nonBlankRows.Count == 0)
        {
            if (result.Problems.Count == 0)
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = 1,
                    Message = "CSV input is empty. A header row with Title and Artist is required."
                });
            }

            return result;
        }

        var headerRow = nonBlankRows[0];
        var titleIndex = FindColumnIndex(headerRow.Fields, "Title");
        var artistIndex = FindColumnIndex(headerRow.Fields, "Artist");
        var languageIndex = FindColumnIndex(headerRow.Fields, "Language");
        var nationalityIndex = FindColumnIndex(headerRow.Fields, "ArtistNationality");

        if (titleIndex < 0 || artistIndex < 0)
        {
            result.Problems.Add(new SongParseProblem
            {
                LineNumber = headerRow.LineNumber,
                Message = DescribeMissingHeaderMessage(titleIndex < 0, artistIndex < 0)
            });
            return result;
        }

        for (var i = 1; i < nonBlankRows.Count; i++)
        {
            var row = nonBlankRows[i];

            if (result.Songs.Count >= MaxCsvSongs)
            {
                var ignoredCount = nonBlankRows.Count - i;
                var rowWord = ignoredCount == 1 ? "row was" : "rows were";
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = row.LineNumber,
                    Message = $"Only the first {MaxCsvSongs} songs were kept; {ignoredCount} extra non-blank {rowWord} ignored."
                });
                break;
            }

            var title = GetField(row.Fields, titleIndex);
            var artist = GetField(row.Fields, artistIndex);

            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(artist))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = row.LineNumber,
                    Message = "Row is missing both Title and Artist."
                });
                continue;
            }

            if (string.IsNullOrEmpty(title))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = row.LineNumber,
                    Message = "Row is missing a Title."
                });
                continue;
            }

            if (string.IsNullOrEmpty(artist))
            {
                result.Problems.Add(new SongParseProblem
                {
                    LineNumber = row.LineNumber,
                    Message = "Row is missing an Artist."
                });
                continue;
            }

            var language = GetField(row.Fields, languageIndex);
            var nationality = GetField(row.Fields, nationalityIndex);
            var hasLanguage = IsProvidedLabel(language);
            var hasNationality = IsProvidedLabel(nationality);

            var song = new Song
            {
                Title = title,
                Artist = artist,
                Language = hasLanguage ? language : "Unknown",
                ArtistNationality = hasNationality ? nationality : "Unknown"
            };

            if (hasLanguage || hasNationality)
            {
                // Mark CSV-provided labels as user-supplied so dataset lookup does not overwrite them.
                song.Source = "user";
                song.Confidence = "high";
            }

            result.Songs.Add(song);
        }

        return result;
    }

    private static (List<CsvRow> Rows, List<SongParseProblem> Problems) ParseCsvRows(string csvText)
    {
        var rows = new List<CsvRow>();
        var problems = new List<SongParseProblem>();
        var currentFields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var currentLine = 1;
        var rowStartLine = 1;
        var quoteStartLine = 0;
        var quoteStartIndex = -1;

        for (var i = 0; i < csvText.Length; i++)
        {
            var ch = csvText[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    // Double quotes inside a quoted field represent a literal quote character.
                    if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else if (ch == '\r')
                {
                    if (i + 1 < csvText.Length && csvText[i + 1] == '\n')
                    {
                        i++;
                    }

                    currentLine++;
                    field.Append('\n');
                }
                else if (ch == '\n')
                {
                    currentLine++;
                    field.Append('\n');
                }
                else
                {
                    field.Append(ch);
                }
            }
            else if (ch == '"' && string.IsNullOrWhiteSpace(field.ToString()))
            {
                // Allow whitespace before an opening quote so hand-edited CSVs still parse quoted commas.
                field.Clear();
                inQuotes = true;
                quoteStartLine = currentLine;
                quoteStartIndex = i;
            }
            else if (ch == ',')
            {
                currentFields.Add(field.ToString());
                field.Clear();
            }
            else if (ch == '\r' || ch == '\n')
            {
                if (ch == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                {
                    i++;
                }

                currentFields.Add(field.ToString());
                field.Clear();
                rows.Add(new CsvRow(rowStartLine, currentFields));
                currentFields = [];

                currentLine++;
                rowStartLine = currentLine;
            }
            else
            {
                field.Append(ch);
            }

            if (inQuotes && i == csvText.Length - 1)
            {
                // Skip only the broken row and resume at the next line so later rows are not swallowed.
                problems.Add(new SongParseProblem
                {
                    LineNumber = quoteStartLine,
                    Message = "Row has an unclosed quote and was skipped."
                });

                currentFields = [];
                field.Clear();
                inQuotes = false;

                var lineEndIndex = FindLineEndIndex(csvText, quoteStartIndex);
                if (lineEndIndex < 0)
                {
                    break;
                }

                i = lineEndIndex;
                currentLine = quoteStartLine + 1;
                rowStartLine = currentLine;
            }
        }

        if (field.Length > 0 || currentFields.Count > 0)
        {
            currentFields.Add(field.ToString());
            rows.Add(new CsvRow(rowStartLine, currentFields));
        }

        return (rows, problems);
    }

    private static int FindLineEndIndex(string text, int startIndex)
    {
        for (var i = startIndex; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                return i + 1 < text.Length && text[i + 1] == '\n' ? i + 1 : i;
            }

            if (text[i] == '\n')
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsProvidedLabel(string value)
    {
        // Treat "Unknown" (any case) like a blank cell so it does not count as a user-supplied label.
        return !string.IsNullOrEmpty(value)
            && !string.Equals(value, "Unknown", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsBlankRow(List<string> fields)
    {
        return fields.All(string.IsNullOrWhiteSpace);
    }

    private static int FindColumnIndex(List<string> headers, string columnName)
    {
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i].Trim(), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static string DescribeMissingHeaderMessage(bool missingTitle, bool missingArtist)
    {
        if (missingTitle && missingArtist)
        {
            return "CSV header row must include Title and Artist columns.";
        }

        return missingTitle
            ? "CSV header row is missing the required Title column."
            : "CSV header row is missing the required Artist column.";
    }

    private static string GetField(List<string> fields, int index)
    {
        if (index < 0 || index >= fields.Count)
        {
            return "";
        }

        return fields[index].Trim();
    }

    private sealed record CsvRow(int LineNumber, List<string> Fields);
}
