using StickyNotes.Markdown;
using Xunit;

namespace StickyNotes.Tests;

public class MarkdownRtfRendererTests
{
    [Fact]
    public void EmptyMarkdown_ProducesLoadableRtf()
    {
        string rtf = MarkdownRtfRenderer.ToRtf(string.Empty);

        Assert.StartsWith("{\\rtf1", rtf);
        Assert.Equal(string.Empty, UiThread.LoadRtfText(rtf).Trim());
    }

    [Fact]
    public void Headings_RenderLargerAndBold()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("# Big title\n\n### Smaller title");

        Assert.Contains("\\fs40", rtf);
        Assert.Contains("\\fs27", rtf);
        Assert.Contains("\\b", rtf);

        string text = UiThread.LoadRtfText(rtf);
        Assert.Contains("Big title", text);
        Assert.Contains("Smaller title", text);
        Assert.DoesNotContain("#", text);
    }

    [Fact]
    public void InlineFormatting_IsConvertedAndRemovedFromText()
    {
        string rtf = MarkdownRtfRenderer.ToRtf(
            "Hello **bold** and *italic* and `code` and ~~gone~~.");

        Assert.Contains("\\b", rtf);
        Assert.Contains("\\i", rtf);
        Assert.Contains("\\f1", rtf);
        Assert.Contains("\\strike", rtf);

        string text = UiThread.LoadRtfText(rtf);
        Assert.Equal("Hello bold and italic and code and gone.", text.Trim());
    }

    [Fact]
    public void ItalicUnderscore_DoesNotBreakSnakeCaseWords()
    {
        string text = UiThread.LoadRtfText(MarkdownRtfRenderer.ToRtf("use snake_case_name here"));

        Assert.Equal("use snake_case_name here", text.Trim());
    }

    [Fact]
    public void CodeFence_KeepsContentVerbatimAndNotParsedAsMarkdown()
    {
        string markdown = "```csharp\n# not a heading\nvar x = **raw**;\n```";
        string rtf = MarkdownRtfRenderer.ToRtf(markdown);

        Assert.Contains("\\highlight7", rtf);

        string text = UiThread.LoadRtfText(rtf);
        Assert.Contains("# not a heading", text);
        Assert.Contains("var x = **raw**;", text);
    }

    [Fact]
    public void Lists_RenderBulletsCheckboxesNumbersAndNesting()
    {
        string markdown = "- one\n- [x] done\n  - nested\n1. first";
        string rtf = MarkdownRtfRenderer.ToRtf(markdown);

        string text = UiThread.LoadRtfText(rtf);
        Assert.Contains("\u2022", text);
        Assert.Contains("\u2611", text);
        Assert.Contains("one", text);
        Assert.Contains("done", text);
        Assert.Contains("nested", text);
        Assert.Contains("1.", text);
        Assert.Contains("first", text);

        // Nested items are indented further than top level ones.
        Assert.Contains("\\li360\\fi-360", rtf);
        Assert.Contains("\\li720", rtf);
    }

    [Fact]
    public void Blockquote_RendersWithBarAndMutedColor()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("> quoted **text**");
        string text = UiThread.LoadRtfText(rtf);

        Assert.Contains("\\u9474?", rtf);
        Assert.Equal("\u2502 quoted text", text.Trim());
    }

    [Fact]
    public void ThematicBreak_RendersARuleLine()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("above\n\n---\n\nbelow");

        Assert.Contains("\\u9472?", rtf);
        string text = UiThread.LoadRtfText(rtf);
        Assert.Contains("above", text);
        Assert.Contains("below", text);
        Assert.Contains("\u2500\u2500\u2500", text);
        Assert.DoesNotContain("---", text);
    }

    [Fact]
    public void ParagraphAfterCodeBlock_ResetsCodeHighlight()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("```\ncode\n```\n\nplain paragraph after");

        int highlightIndex = rtf.IndexOf("\\highlight7", StringComparison.Ordinal);
        int paragraphIndex = rtf.IndexOf("plain paragraph after", StringComparison.Ordinal);
        Assert.True(highlightIndex >= 0);
        Assert.True(paragraphIndex > highlightIndex);
        Assert.Contains("\\highlight0", rtf[highlightIndex..paragraphIndex]);
    }

    [Fact]
    public void Table_RendersHeaderBoldAndSkipsSeparatorRow()
    {
        string markdown = "| Name | Value |\n| --- | :---: |\n| alpha | 1 |";
        string rtf = MarkdownRtfRenderer.ToRtf(markdown);

        string text = UiThread.LoadRtfText(rtf);
        Assert.Contains("Name", text);
        Assert.Contains("Value", text);
        Assert.Contains("alpha", text);
        Assert.Contains("\u2502", text);
        Assert.DoesNotContain("---", text);
    }

    [Fact]
    public void Link_RendersHyperlinkField()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("See [the site](https://example.com/docs) now.");
        string text = UiThread.LoadRtfText(rtf);

        Assert.Contains("HYPERLINK \"https://example.com/docs\"", rtf);
        Assert.Contains("the site", text);
        Assert.EndsWith(" now.", text.Trim());
        Assert.StartsWith("See ", text.Trim());
    }

    [Fact]
    public void Autolink_RendersDisplayText()
    {
        string rtf = MarkdownRtfRenderer.ToRtf("Visit <https://example.com> today");
        string text = UiThread.LoadRtfText(rtf);

        Assert.Contains("HYPERLINK", rtf);
        Assert.Contains("https://example.com", text);
        Assert.StartsWith("Visit ", text.Trim());
        Assert.EndsWith(" today", text.Trim());
    }

    [Fact]
    public void RtfSpecialCharacters_AreEscapedAndRestored()
    {
        string text = UiThread.LoadRtfText(MarkdownRtfRenderer.ToRtf(@"a {b} \ c and 100%"));
        Assert.Equal(@"a {b} \ c and 100%", text.Trim());
    }

    [Fact]
    public void UnicodeText_IsPreserved()
    {
        string text = UiThread.LoadRtfText(MarkdownRtfRenderer.ToRtf("caf\u00e9 \u2014 \U0001F680"));
        Assert.Equal("caf\u00e9 \u2014 \U0001F680", text.Trim());
    }

    [Fact]
    public void ParagraphLines_AreKeptOnSeparateLines()
    {
        string text = UiThread.LoadRtfText(MarkdownRtfRenderer.ToRtf("line one\nline two"));
        Assert.Contains("line one", text);
        Assert.Contains("line two", text);
        Assert.Contains("\n", text);
    }

    [Fact]
    public void EscapedMarkdownStaysLiteralText()
    {
        string text = UiThread.LoadRtfText(MarkdownRtfRenderer.ToRtf(@"not \*italic\* and \`code\`"));
        Assert.Equal("not *italic* and `code`", text.Trim());
    }
}
