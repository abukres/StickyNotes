using System.Text;

namespace StickyNotes.Markdown;

internal sealed record InlineRun(
    string Text,
    bool Bold = false,
    bool Italic = false,
    bool Strike = false,
    bool Code = false,
    string? LinkUrl = null);

/// <summary>
/// Parses inline markdown constructs (emphasis, code spans, links, autolinks and escapes)
/// into styled runs that the RTF renderer can emit.
/// </summary>
internal static class InlineParser
{
    public static List<InlineRun> Parse(string text) =>
        ParseCore(text, bold: false, italic: false, strike: false, linkUrl: null);

    private static List<InlineRun> ParseCore(string text, bool bold, bool italic, bool strike, string? linkUrl)
    {
        var runs = new List<InlineRun>();
        var literal = new StringBuilder();

        void FlushLiteral()
        {
            if (literal.Length == 0) return;
            runs.Add(new InlineRun(literal.ToString(), bold, italic, strike, false, linkUrl));
            literal.Clear();
        }

        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];

            if (c == '\\')
            {
                if (i + 1 < text.Length && IsEscapable(text[i + 1]))
                {
                    literal.Append(text[i + 1]);
                    i += 2;
                }
                else
                {
                    literal.Append(c);
                    i++;
                }
                continue;
            }

            if (c == '`')
            {
                int tickCount = CountRun(text, i, '`');
                int close = FindBacktickCloser(text, i + tickCount, tickCount);
                if (close >= 0)
                {
                    FlushLiteral();
                    string code = UnwrapCodePadding(text.Substring(i + tickCount, close - i - tickCount));
                    runs.Add(new InlineRun(code, false, false, false, true, linkUrl));
                    i = close + tickCount;
                }
                else
                {
                    literal.Append('`');
                    i++;
                }
                continue;
            }

            if (c == '!' && i + 1 < text.Length && text[i + 1] == '[')
            {
                if (TryParseLink(text, i + 1, out string alt, out string imageUrl, out int next))
                {
                    FlushLiteral();
                    runs.Add(new InlineRun(alt.Length > 0 ? alt : "image", false, false, false, false, imageUrl));
                    i = next;
                }
                else
                {
                    literal.Append(c);
                    i++;
                }
                continue;
            }

            if (c == '[')
            {
                if (TryParseLink(text, i, out string label, out string url, out int next))
                {
                    FlushLiteral();
                    runs.AddRange(ParseCore(label, bold, italic, strike, url));
                    i = next;
                }
                else
                {
                    literal.Append(c);
                    i++;
                }
                continue;
            }

            if (c == '<' && TryParseAutolink(text, i, out string autoLabel, out string autoUrl, out int autoNext))
            {
                FlushLiteral();
                runs.Add(new InlineRun(autoLabel, bold, italic, strike, false, autoUrl));
                i = autoNext;
                continue;
            }

            if (c is '*' or '_' or '~' &&
                TryParseEmphasis(text, i, bold, italic, strike, linkUrl, runs, FlushLiteral, out int emphasisNext))
            {
                i = emphasisNext;
                continue;
            }

            literal.Append(c);
            i++;
        }

        FlushLiteral();
        return runs;
    }

    private static bool TryParseEmphasis(
        string text,
        int index,
        bool bold,
        bool italic,
        bool strike,
        string? linkUrl,
        List<InlineRun> runs,
        Action flushLiteral,
        out int next)
    {
        next = index;
        char marker = text[index];

        if (marker == '~')
        {
            if (index + 1 >= text.Length || text[index + 1] != '~') return false;
            return TryDelimited(text, index, "~~", bold, italic, strike: true, linkUrl, runs, flushLiteral, out next);
        }

        int runLength = CountRun(text, index, marker);
        if (marker == '_' && index > 0 && char.IsLetterOrDigit(text[index - 1])) return false;

        int maxLength = Math.Min(runLength, 3);
        for (int length = maxLength; length >= 1; length--)
        {
            if (length == 1 && runLength > 1) continue;

            string delimiter = new string(marker, length);
            bool newBold = bold || length >= 2;
            bool newItalic = italic || (length & 1) == 1;
            if (TryDelimited(text, index, delimiter, newBold, newItalic, strike, linkUrl, runs, flushLiteral, out next))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryDelimited(
        string text,
        int start,
        string delimiter,
        bool bold,
        bool italic,
        bool strike,
        string? linkUrl,
        List<InlineRun> runs,
        Action flushLiteral,
        out int next)
    {
        next = start;
        int contentStart = start + delimiter.Length;
        if (contentStart >= text.Length) return false;
        if (char.IsWhiteSpace(text[contentStart])) return false;

        int search = contentStart;
        while (search < text.Length)
        {
            int found = text.IndexOf(delimiter, search, StringComparison.Ordinal);
            if (found < 0) return false;

            if (IsEscaped(text, found))
            {
                search = found + 1;
                continue;
            }

            if (found <= contentStart || char.IsWhiteSpace(text[found - 1]))
            {
                search = found + 1;
                continue;
            }

            if (delimiter[0] == '_')
            {
                int after = found + delimiter.Length;
                if (after < text.Length && char.IsLetterOrDigit(text[after]))
                {
                    search = found + 1;
                    continue;
                }
            }

            flushLiteral();
            string content = text.Substring(contentStart, found - contentStart);
            runs.AddRange(ParseCore(content, bold, italic, strike, linkUrl));
            next = found + delimiter.Length;
            return true;
        }

        return false;
    }

    private static bool TryParseLink(string text, int openBracket, out string label, out string url, out int next)
    {
        label = string.Empty;
        url = string.Empty;
        next = openBracket;

        int depth = 0;
        int closeBracket = -1;
        for (int i = openBracket; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                i++;
                continue;
            }

            if (c == '[') depth++;
            else if (c == ']')
            {
                depth--;
                if (depth == 0)
                {
                    closeBracket = i;
                    break;
                }
            }
        }

        if (closeBracket < 0 || closeBracket + 1 >= text.Length || text[closeBracket + 1] != '(') return false;

        int parenDepth = 0;
        int closeParen = -1;
        for (int i = closeBracket + 1; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                i++;
                continue;
            }

            if (c == '(') parenDepth++;
            else if (c == ')')
            {
                parenDepth--;
                if (parenDepth == 0)
                {
                    closeParen = i;
                    break;
                }
            }
        }

        if (closeParen < 0) return false;

        string destination = text.Substring(closeBracket + 2, closeParen - closeBracket - 2);
        string extracted = ExtractUrl(destination);
        if (extracted.Length == 0) return false;

        label = text.Substring(openBracket + 1, closeBracket - openBracket - 1);
        url = extracted;
        next = closeParen + 1;
        return true;
    }

    private static string ExtractUrl(string destination)
    {
        string trimmed = destination.Trim();
        if (trimmed.Length == 0) return string.Empty;

        if (trimmed[0] == '<')
        {
            int end = trimmed.IndexOf('>');
            if (end > 1) return trimmed.Substring(1, end - 1);
        }

        int space = trimmed.IndexOfAny([' ', '\t']);
        return space >= 0 ? trimmed[..space] : trimmed;
    }

    private static bool TryParseAutolink(string text, int start, out string label, out string url, out int next)
    {
        label = string.Empty;
        url = string.Empty;
        next = start;

        int end = text.IndexOf('>', start + 1);
        if (end < 0) return false;

        string inner = text.Substring(start + 1, end - start - 1);
        if (inner.Length == 0 || inner.Any(char.IsWhiteSpace)) return false;

        if (Uri.TryCreate(inner, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttp ||
             uri.Scheme == Uri.UriSchemeHttps ||
             uri.Scheme == Uri.UriSchemeMailto ||
             uri.Scheme == Uri.UriSchemeFtp))
        {
            label = uri.Scheme == Uri.UriSchemeMailto ? inner[7..] : inner;
            url = inner;
            next = end + 1;
            return true;
        }

        int at = inner.IndexOf('@');
        if (at > 0 && at < inner.Length - 2 && inner.IndexOf('.', at) > at && inner.IndexOf('.', at) < inner.Length - 1)
        {
            label = inner;
            url = "mailto:" + inner;
            next = end + 1;
            return true;
        }

        return false;
    }

    private static int CountRun(string text, int start, char c)
    {
        int i = start;
        while (i < text.Length && text[i] == c) i++;
        return i - start;
    }

    private static int FindBacktickCloser(string text, int start, int tickCount)
    {
        int i = start;
        while (i < text.Length)
        {
            if (text[i] != '`')
            {
                i++;
                continue;
            }

            int run = CountRun(text, i, '`');
            if (run == tickCount) return i;
            i += run;
        }

        return -1;
    }

    private static string UnwrapCodePadding(string code)
    {
        if (code.Length >= 2 && code[0] == ' ' && code[^1] == ' ' && code.Trim().Length > 0)
        {
            return code[1..^1];
        }

        return code;
    }

    private static bool IsEscaped(string text, int index)
    {
        int backslashes = 0;
        for (int i = index - 1; i >= 0 && text[i] == '\\'; i--) backslashes++;
        return (backslashes & 1) == 1;
    }

    private static bool IsEscapable(char c) =>
        c is (>= '!' and <= '/') or (>= ':' and <= '@') or (>= '[' and <= '`') or (>= '{' and <= '~');
}
