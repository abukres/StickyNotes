using StickyNotes.Markdown;
using Xunit;

namespace StickyNotes.Tests;

public class MarkdownDetectorTests
{
    [Theory]
    [InlineData("# Heading\nsome text")]
    [InlineData("Intro\n\n- first item")]
    [InlineData("**bold words**")]
    [InlineData("Use `code` here")]
    [InlineData("> a quote")]
    [InlineData("```\ncode block\n```")]
    [InlineData("See [docs](https://example.com)")]
    [InlineData("![alt](image.png)")]
    [InlineData("1. numbered item")]
    [InlineData("~~struck~~")]
    [InlineData("| a | b |\n| --- | --- |\n| 1 | 2 |")]
    [InlineData("*emphasised*")]
    public void LooksLikeMarkdown_DetectsMarkdown(string text)
    {
        Assert.True(MarkdownDetector.LooksLikeMarkdown(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hello world")]
    [InlineData("just a plain note\nwith a second line")]
    [InlineData("2 * 3 = 6")]
    [InlineData("snake_case_name and another_name")]
    [InlineData(@"C:\Users\Tony\note.txt")]
    [InlineData("contact tony@example.com")]
    [InlineData("1.5 million dollars")]
    [InlineData("well-known idea")]
    [InlineData("a - b")]
    public void LooksLikeMarkdown_IgnoresPlainText(string? text)
    {
        Assert.False(MarkdownDetector.LooksLikeMarkdown(text));
    }
}
