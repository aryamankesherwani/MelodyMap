using System.Text;

namespace MelodyMap.Core;

/// <summary>
/// Reads songs from CSV text with a header row and optional classification columns.
/// </summary>
public static class CsvSongReader
{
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

        var rows = ParseCsvRows(csvText);
        var nonBlankRows = rows.Where(row => !IsBlankRow(row.Fields)).ToList();

        if (nonBlankRows.Count == 0)
        {
            result.Problems.Add(new SongParseProblem
            {
                LineNumber = 1,
                Message = "CSV input is empty. A header row with Title and Artist is required."
            });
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

        foreach (var row in nonBlankRows.Skip(1))
        {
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

            result.Songs.Add(new Song
            {
                Title = title,
                Artist = artist,
                Language = string.IsNullOrEmpty(language) ? "Unknown" : language,
                ArtistNationality = string.IsNullOrEmpty(nationality) ? "Unknown" : nationality
            });
        }

        return result;
    }

    private static List<CsvRow> ParseCsvRows(string csvText)
    {
        var rows = new List<CsvRow>();
        var currentFields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var currentLine = 1;
        var rowStartLine = 1;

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

                continue;
            }

            if (ch == '"' && string.IsNullOrWhiteSpace(field.ToString()))
            {
                // Allow whitespace before an opening quote so hand-edited CSVs still parse quoted commas.
                field.Clear();
                inQuotes = true;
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
        }

        if (field.Length > 0 || currentFields.Count > 0)
        {
            currentFields.Add(field.ToString());
            rows.Add(new CsvRow(rowStartLine, currentFields));
        }

        return rows;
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
