using Xunit;

namespace StickyNotes.Tests;

public class NoteContextMenuTests
{
    [Fact]
    public void NoteContextMenu_HasSupportAndHelpItems()
    {
        string[] labels = UiThread.Run(() =>
        {
            using var form = new NoteForm(new NoteSettings());
            return form.ContextMenuStrip!.Items.OfType<ToolStripMenuItem>()
                .Select(item => item.Text!.Replace("&", string.Empty))
                .ToArray();
        });

        Assert.Contains("Support", labels);
        Assert.Contains("Help", labels);
        Assert.True(Array.IndexOf(labels, "Help") > Array.IndexOf(labels, "Support"));
    }
}
