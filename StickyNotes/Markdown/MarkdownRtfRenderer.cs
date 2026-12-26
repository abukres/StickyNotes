using System.Text;
using System.Text.RegularExpressions;

namespace StickyNotes.Markdown;

/// <summary>
/// Renders a markdown document to RTF so a note can display the pasted text as formatted markdown.
/// Supports headings, emphasis, inline code, fenced code blocks, lists, task lists, blockquotes,
/// horizontal rules, links, images and simple pipe tables.
/// </summary>
internal static class MarkdownRtfRenderer
{
    // Indexes into the RTF colour table built by AppendHeader.
    private const int ColorText = 1;
    private const int ColorInlineCode = 2;
    private const int ColorLink = 3;
    private const int ColorQuote = 4;
    private const int ColorCodeBlock = 5;
    private const int ColorRule = 6;

    private const int BaseFontSize = 22; // half-points, i.e. 11pt
    private const int ListIndentTwips = 360;

    private static readonly Regex HeadingRegex = new(
        @"^ {0,3}(#{1,6})(?:[ \t]+(.*?))?[ \t]*#*[ \t]*$", RegexOptions.Compiled);

    private static readonly Regex ThematicBreakRegex = new(
        @"^ {0,3}([-*_])(?:[ \t]*\1){2,}[ \t]*$", RegexOptions.Compiled);

    private static readonly Regex ListItemRegex = new(
        @"^(?<indent>[ \t]*)(?<marker>[-*+]|\d{1,9}[.)])[ \t]+(?<content>.*)$", RegexOptions.Compiled);

    private static readonly Regex TaskRegex = new(
        @"^\[(?<state>[ xX])\][ \t]+(?<rest>.*)$", RegexOptions.Compiled);

    private static readonly Regex TableSeparatorRegex = new(
        @"^\s*\|?\s*:?-{1,}:?\s*(?:\|\s*:?-{1,}:?\s*)+\|?\s*$", RegexOptions.Compiled);

    public static string ToRtf(string? markdown)
    {
        var builder = new StringBuilder();
        AppendHeader(builder);

        var renderer = new Renderer(builder);
        renderer.RenderDocument(SplitLines(markdown ?? string.Empty));

        builder.Append('}');
        return builder.ToString();
    }

    internal static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length + 8);
        foreach (char c in text)
        {
            switch (c)
            {
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '{':
                    builder.Append("\\{");
                    break;
                case '}':
                    builder.Append("\\}");
                    break;
                case '\t':
                    builder.Append("\\tab ");
                    break;
                case '\n':
                    builder.Append("\\line ");
                    break;
                case '\r':
                    break;
                default:
                    if (c < 0x20) break;
                    if (c < 0x80) builder.Append(c);
                    else builder.Append("\\u").Append((short)c).Append('?');
                    break;
            }
        }

        return builder.ToString();
    }

    private static void AppendHeader(StringBuilder builder)
    {
        builder.Append("{\\rtf1\\ansi\\ansicpg1252\\deff0\\nouicompat");
        builder.Append("{\\fonttbl{\\f0\\fnil\\fcharset0 Segoe UI;}{\\f1\\fmodern\\fcharset0 Consolas;}}");
        builder.Append("{\\colortbl ;");
        builder.Append("\\red24\\green24\\blue24;");      // 1 text
        builder.Append("\\red154\\green44\\blue44;");     // 2 inline code
        builder.Append("\\red27\\green95\\blue191;");     // 3 link
        builder.Append("\\red110\\green110\\blue90;");    // 4 blockquote
        builder.Append("\\red58\\green58\\blue58;");      // 5 code block
        builder.Append("\\red192\\green192\\blue192;");   // 6 horizontal rule
        builder.Append("\\red240\\green240\\blue150;");   // 7 code block background
        builder.Append("}");
        builder.Append("\\viewkind4\\uc1\n");
    }

    private static string[] SplitLines(string markdown)
    {
        string normalized = markdown.Replace("\r\n", "\n").Replace('\r', '\n');
        return normalized.Split('\n');
    }

    private sealed class Renderer(StringBuilder builder)
    {
        private readonly StringBuilder _sb = builder;
        private bool _renderedAnyBlock;

        public void RenderDocument(IReadOnlyList<string> lines)
        {
            RenderBlocks(lines, quoteDepth: 0);
            if (!_renderedAnyBlock)
            {
                _sb.Append("\\pard\\f0\\fs").Append(BaseFontSize).Append("\\cf").Append(ColorText).Append(" \\par\n");
            }
        }

        private void RenderBlocks(IReadOnlyList<string> lines, int quoteDepth)
        {
            int i = 0;
            while (i < lines.Count)
            {
                string line = lines[i];
                if (IsBlank(line))
                {
                    i++;
                    continue;
                }

                if (TryReadFenceStart(line, out char fenceChar, out int fenceLength))
                {
                    i = RenderCodeBlock(lines, i, fenceChar, fenceLength, quoteDepth);
                    continue;
                }

                Match heading = HeadingRegex.Match(line);
                if (heading.Success)
                {
                    int level = heading.Groups[1].Value.Length;
                    RenderHeading(heading.Groups[2].Value.Trim(), level, quoteDepth);
                    i++;
                    continue;
                }

                if (ThematicBreakRegex.IsMatch(line))
                {
                    RenderThematicBreak();
                    i++;
                    continue;
                }

                if (IsQuoteLine(line))
                {
                    var quoted = new List<string>();
                    while (i < lines.Count && IsQuoteLine(lines[i]))
                    {
                        quoted.Add(StripQuoteMarker(lines[i]));
                        i++;
                    }

                    RenderBlocks(quoted, quoteDepth + 1);
                    continue;
                }

                if (IsTableStart(lines, i))
                {
                    i = RenderTable(lines, i, quoteDepth);
                    continue;
                }

                if (ListItemRegex.IsMatch(line))
                {
                    i = RenderList(lines, i, quoteDepth);
                    continue;
                }

                i = RenderParagraph(lines, i, quoteDepth);
            }
        }

        private void RenderHeading(string content, int level, int quoteDepth)
        {
            int fontSize = level switch
            {
                1 => 40,
                2 => 32,
                3 => 27,
                4 => 24,
                5 => 22,
                _ => 20,
            };

            _sb.Append("\\pard\\sb").Append(level <= 2 ? "200" : "160")
                .Append("\\sa80\\sl240\\slmult1\\keepn");
            AppendQuoteProperties(quoteDepth);
            _sb.Append("\\f0\\fs").Append(fontSize)
                .Append("\\cf").Append(quoteDepth > 0 ? ColorQuote : ColorText).Append("\\highlight0 ");
            AppendQuoteBar(quoteDepth);
            WriteInline(content, forceBold: true, forceItalic: false, quoteDepth);
            _sb.Append("\\par\n");
            _renderedAnyBlock = true;
        }

        private int RenderParagraph(IReadOnlyList<string> lines, int start, int quoteDepth)
        {
            var paragraphLines = new List<string>();
            int i = start;
            while (i < lines.Count)
            {
                string line = lines[i];
                if (IsBlank(line)) break;
                if (i > start && StartsBlock(lines, i)) break;
                paragraphLines.Add(line.Trim());
                i++;
            }

            _sb.Append("\\pard");
            AppendQuoteProperties(quoteDepth);
            _sb.Append("\\sb0\\sa120\\sl276\\slmult1\\f0\\fs").Append(BaseFontSize)
                .Append("\\cf").Append(quoteDepth > 0 ? ColorQuote : ColorText).Append("\\highlight0 ");
            AppendQuoteBar(quoteDepth);
            for (int lineIndex = 0; lineIndex < paragraphLines.Count; lineIndex++)
            {
                if (lineIndex > 0) _sb.Append("\\line ");
                WriteInline(paragraphLines[lineIndex], forceBold: false, forceItalic: false, quoteDepth);
            }

            _sb.Append("\\par\n");
            _renderedAnyBlock = true;
            return i;
        }

        private int RenderList(IReadOnlyList<string> lines, int start, int quoteDepth)
        {
            int i = start;
            while (i < lines.Count)
            {
                Match match = ListItemRegex.Match(lines[i]);
                if (!match.Success) break;

                string indent = match.Groups["indent"].Value;
                string marker = match.Groups["marker"].Value;
                string content = match.Groups["content"].Value;
                int level = GetListLevel(indent);
                bool ordered = char.IsDigit(marker[0]);

                string bulletText;
                if (ordered)
                {
                    bulletText = marker;
                }
                else
                {
                    Match task = TaskRegex.Match(content);
                    if (task.Success)
                    {
                        bulletText = task.Groups["state"].Value is "x" or "X" ? "\u2611" : "\u2610";
                        content = task.Groups["rest"].Value;
                    }
                    else
                    {
                        bulletText = "\u2022";
                    }
                }

                var itemLines = new List<string> { content };
                i++;
                while (i < lines.Count && !IsBlank(lines[i]))
                {
                    if (ListItemRegex.IsMatch(lines[i])) break;
                    if (StartsBlock(lines, i)) break;
                    if (LeadingWhitespaceWidth(lines[i]) <= LeadingWhitespaceWidth(indent)) break;
                    itemLines.Add(lines[i].Trim());
                    i++;
                }

                int left = ListIndentTwips * (level + 1) + (quoteDepth > 0 ? 240 * quoteDepth : 0);
                _sb.Append("\\pard");
                AppendQuoteProperties(quoteDepth, includeIndent: false);
                _sb.Append("\\li").Append(left)
                    .Append("\\fi-").Append(ListIndentTwips)
                    .Append("\\tx").Append(left)
                    .Append("\\sb0\\sa50\\sl276\\slmult1\\f0\\fs").Append(BaseFontSize)
                    .Append("\\cf").Append(quoteDepth > 0 ? ColorQuote : ColorText).Append("\\highlight0 ");
                AppendQuoteBar(quoteDepth);
                _sb.Append(Escape(bulletText)).Append("\\tab ");
                for (int lineIndex = 0; lineIndex < itemLines.Count; lineIndex++)
                {
                    if (lineIndex > 0) _sb.Append("\\line ");
                    WriteInline(itemLines[lineIndex], forceBold: false, forceItalic: false, quoteDepth);
                }

                _sb.Append("\\par\n");
                _renderedAnyBlock = true;
            }

            return i;
        }

        private int RenderCodeBlock(IReadOnlyList<string> lines, int start, char fenceChar, int fenceLength, int quoteDepth)
        {
            var codeLines = new List<string>();
            int i = start + 1;
            while (i < lines.Count)
            {
                if (IsFenceEnd(lines[i], fenceChar, fenceLength))
                {
                    i++;
                    break;
                }

                codeLines.Add(lines[i]);
                i++;
            }

            int indent = 120 + (quoteDepth > 0 ? 240 * quoteDepth : 0);
            _sb.Append("\\pard");
            AppendQuoteProperties(quoteDepth, includeIndent: false);
            _sb.Append("\\li").Append(indent)
                .Append("\\ri120\\sb60\\sa120\\sl240\\slmult1\\f1\\fs20\\cf").Append(ColorCodeBlock)
                .Append("\\highlight7 ");
            AppendQuoteBar(quoteDepth);
            for (int lineIndex = 0; lineIndex < codeLines.Count; lineIndex++)
            {
                if (lineIndex > 0) _sb.Append("\\line ");
                _sb.Append(Escape(codeLines[lineIndex]));
            }

            _sb.Append("\\par\n");
            _renderedAnyBlock = true;
            return i;
        }

        private void RenderThematicBreak()
        {
            // RichEdit does not render paragraph borders, so the rule is drawn with box characters.
            _sb.Append("\\pard\\sb40\\sa120\\sl240\\slmult1\\f0\\fs16\\cf").Append(ColorRule)
                .Append("\\highlight0 ");
            _sb.Append(Escape(new string('\u2500', 48)));
            _sb.Append("\\par\n");
            _renderedAnyBlock = true;
        }

        private bool IsTableStart(IReadOnlyList<string> lines, int index)
        {
            if (index + 1 >= lines.Count) return false;
            if (!lines[index].Contains('|')) return false;
            return TableSeparatorRegex.IsMatch(lines[index + 1]);
        }

        private int RenderTable(IReadOnlyList<string> lines, int start, int quoteDepth)
        {
            var rows = new List<string[]>();
            int i = start;
            while (i < lines.Count && !IsBlank(lines[i]) && lines[i].Contains('|'))
            {
                rows.Add(SplitTableRow(lines[i]));
                i++;
            }

            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                if (rowIndex == 1) continue; // separator row
                bool header = rowIndex == 0;
                string joined = string.Join("  \u2502  ", rows[rowIndex]);

                _sb.Append("\\pard");
                AppendQuoteProperties(quoteDepth);
                _sb.Append("\\sb0\\sa").Append(header ? "80" : "50")
                    .Append("\\sl260\\slmult1\\f0\\fs").Append(BaseFontSize)
                    .Append("\\cf").Append(quoteDepth > 0 ? ColorQuote : ColorText).Append("\\highlight0 ");
                AppendQuoteBar(quoteDepth);
                WriteInline(joined, forceBold: header, forceItalic: false, quoteDepth);
                _sb.Append("\\par\n");
            }

            _renderedAnyBlock = true;
            return i;
        }

        private static string[] SplitTableRow(string line)
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith('|')) trimmed = trimmed[1..];
            if (trimmed.EndsWith('|')) trimmed = trimmed[..^1];
            return trimmed.Split('|').Select(cell => cell.Trim()).ToArray();
        }

        private void WriteInline(string text, bool forceBold, bool forceItalic, int quoteDepth)
        {
            List<InlineRun> runs = InlineParser.Parse(text);
            foreach (InlineRun run in runs)
            {
                if (run.Text.Length == 0) continue;
                string core = BuildRun(run, forceBold, forceItalic, quoteDepth);
                if (run.LinkUrl is { Length: > 0 } url)
                {
                    _sb.Append("{\\field{\\*\\fldinst{HYPERLINK \"").Append(Escape(url)).Append("\"}}")
                        .Append("{\\fldrslt ").Append(core).Append("}}");
                }
                else
                {
                    _sb.Append(core);
                }
            }
        }

        private static string BuildRun(InlineRun run, bool forceBold, bool forceItalic, int quoteDepth)
        {
            var sb = new StringBuilder();
            sb.Append("{\\f").Append(run.Code ? 1 : 0);
            if (run.Bold || forceBold) sb.Append("\\b");
            if (run.Italic || forceItalic) sb.Append("\\i");
            if (run.Strike) sb.Append("\\strike");
            if (run.LinkUrl is { Length: > 0 }) sb.Append("\\ul");

            int color = run.LinkUrl is { Length: > 0 }
                ? ColorLink
                : quoteDepth > 0
                    ? ColorQuote
                    : run.Code
                        ? ColorInlineCode
                        : ColorText;
            sb.Append("\\cf").Append(color).Append(' ');
            sb.Append(Escape(run.Text));
            sb.Append('}');
            return sb.ToString();
        }

        private void AppendQuoteProperties(int quoteDepth, bool includeIndent = true)
        {
            if (quoteDepth <= 0) return;
            _sb.Append("\\ri120");
            if (includeIndent) _sb.Append("\\li").Append(240 * quoteDepth);
        }

        private void AppendQuoteBar(int quoteDepth)
        {
            if (quoteDepth <= 0) return;
            _sb.Append("{\\f0\\cf").Append(ColorQuote).Append("\\highlight0 ")
                .Append(Escape("\u2502")).Append(" }");
        }

        private bool StartsBlock(IReadOnlyList<string> lines, int index)
        {
            string line = lines[index];
            if (TryReadFenceStart(line, out _, out _)) return true;
            if (HeadingRegex.IsMatch(line)) return true;
            if (ThematicBreakRegex.IsMatch(line)) return true;
            if (IsQuoteLine(line)) return true;
            if (IsTableStart(lines, index)) return true;
            if (ListItemRegex.IsMatch(line)) return true;
            return false;
        }

        private static bool TryReadFenceStart(string line, out char fenceChar, out int fenceLength)
        {
            fenceChar = '\0';
            fenceLength = 0;
            int pos = 0;
            while (pos < line.Length && pos < 3 && line[pos] == ' ') pos++;
            if (pos >= line.Length) return false;

            char c = line[pos];
            if (c != '`' && c != '~') return false;

            int run = 0;
            while (pos + run < line.Length && line[pos + run] == c) run++;
            if (run < 3) return false;

            string info = line[(pos + run)..];
            if (c == '`' && info.Contains('`')) return false;

            fenceChar = c;
            fenceLength = run;
            return true;
        }

        private static bool IsFenceEnd(string line, char fenceChar, int fenceLength)
        {
            string trimmed = line.Trim();
            if (trimmed.Length < fenceLength) return false;
            return trimmed.All(c => c == fenceChar);
        }

        private static bool IsQuoteLine(string line)
        {
            int pos = LeadingWhitespaceWidth(line);
            return pos < line.Length && line[pos] == '>';
        }

        private static string StripQuoteMarker(string line)
        {
            int pos = 0;
            while (pos < line.Length && pos < 3 && line[pos] == ' ') pos++;
            if (pos < line.Length && line[pos] == '>') pos++;
            if (pos < line.Length && line[pos] == ' ') pos++;
            return line[pos..];
        }

        private static int GetListLevel(string indent)
        {
            int width = LeadingWhitespaceWidth(indent);
            if (width <= 1) return 0;
            return Math.Min(5, (width + 2) / 4);
        }

        private static int LeadingWhitespaceWidth(string text)
        {
            int width = 0;
            foreach (char c in text)
            {
                if (c == ' ') width++;
                else if (c == '\t') width += 4;
                else break;
            }

            return width;
        }

        private static bool IsBlank(string line) => string.IsNullOrWhiteSpace(line);
    }
}
