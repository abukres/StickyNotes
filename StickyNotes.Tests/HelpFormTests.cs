using Xunit;

namespace StickyNotes.Tests;

public class HelpFormTests
{
    [Fact]
    public void HelpForm_ShowsAllKeyboardShortcuts()
    {
        string text = UiThread.Run(() =>
        {
            using var form = new HelpForm();
            var content = Assert.IsType<RichTextBox>(form.Controls[0]);
            return content.Text.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\v', '\n');
        });

        foreach (var (shortcut, _) in HelpForm.Shortcuts)
        {
            Assert.Contains(shortcut, text);
        }

        Assert.Contains("Keyboard shortcuts", text);
        Assert.Contains("Paste as plain text (removes formatting)", text);
        Assert.Contains("Paste with formatting", text);
        Assert.Contains("Toggle always on top", text);
    }

    [Fact]
    public void HelpForm_ListsPasteAndAlwaysOnTopShortcuts()
    {
        Assert.Contains(HelpForm.Shortcuts, s => s.Shortcut == "Ctrl+V");
        Assert.Contains(HelpForm.Shortcuts, s => s.Shortcut == "Ctrl+Q");
        Assert.Contains(HelpForm.Shortcuts, s => s.Shortcut == "Alt+N");
        Assert.Contains(HelpForm.Shortcuts, s => s.Shortcut == "Alt+T");
        Assert.Contains(HelpForm.Shortcuts, s => s.Shortcut == "Ctrl+E");
    }
}
