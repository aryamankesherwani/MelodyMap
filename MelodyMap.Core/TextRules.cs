namespace MelodyMap.Core;

/// <summary>
/// Shared whitespace normalization and missing-label checks.
/// </summary>
public static class TextRules
{
    public static string NormalizeSpaces(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool IsMissingLabel(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            || string.Equals(value.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase);
    }
}
