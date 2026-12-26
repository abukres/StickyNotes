using System.Text.RegularExpressions;

namespace StickyNotes.Markdown;

/// <summary>
/// Heuristics that decide whether pasted text looks like markdown and should therefore be rendered.
/// </summary>
internal static class MarkdownDetector
{
    private static readonly Regex[] Patterns =
    [
        new(@"^ {0,3}#{1,6}(?:[ \t]|$)", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^ {0,3}(?:```|~~~)", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^ {0,3}>", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^ {0,3}[-*+][ \t]+\S", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^ {0,3}\d{1,9}[.)][ \t]+\S", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^ {0,3}([-*_])(?:[ \t]*\1){2,}[ \t]*$", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"^\s*\|?\s*:?-{1,}:?\s*(?:\|\s*:?-{1,}:?\s*)+\|?\s*$", RegexOptions.Compiled | RegexOptions.Multiline),
        new(@"!\[[^\]]*\]\([^)]+\)", RegexOptions.Compiled),
        new(@"\[[^\]]+\]\([^)]+\)", RegexOptions.Compiled),
        new(@"\*\*[^\s*](?:[^*]*[^\s*])?\*\*", RegexOptions.Compiled),
        new(@"__[^\s_](?:[^_]*[^\s_])?__", RegexOptions.Compiled),
        new(@"~~[^\s~](?:[^~]*[^\s~])?~~", RegexOptions.Compiled),
        new(@"`[^`\n]+`", RegexOptions.Compiled),
        new(@"(?<![*\w])\*[^\s*](?:[^*\n]*[^\s*])?\*(?![*\w])", RegexOptions.Compiled),
        new(@"(?<![_\w])_[^\s_](?:[^_\n]*[^\s_])?_(?![_\w])", RegexOptions.Compiled),
    ];

    public static bool LooksLikeMarkdown(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;

        foreach (Regex pattern in Patterns)
        {
            if (pattern.IsMatch(text)) return true;
        }

        return false;
    }
}
