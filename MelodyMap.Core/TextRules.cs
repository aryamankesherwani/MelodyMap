using System.Globalization;
using System.Text;

namespace MelodyMap.Core;

/// <summary>
/// Shared whitespace normalization, missing-label checks, and word matching helpers.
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

    public static string[] SplitWords(string? value)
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

    public static bool ContainsWordSequence(string[] haystack, string[] needle)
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

    internal static bool IsWordCharacter(char ch)
    {
        if (char.IsLetterOrDigit(ch))
        {
            return true;
        }

        // Keep combining marks (such as Devanagari vowel signs) inside the word they modify.
        var category = CharUnicodeInfo.GetUnicodeCategory(ch);
        return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    }
}
