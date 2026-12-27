using System.Reflection;
using Xunit;

namespace StickyNotes.Tests;

[Collection("GlobalHotKeys")]
public class TrayMenuTests
{
    [Fact]
    public void TrayMenu_HasSupportOptionAndAltNLabel()
    {
        string[] labels = UiThread.Run(() =>
        {
            var context = new TrayApplicationContext();
            try
            {
                var menu = (ContextMenuStrip)typeof(TrayApplicationContext)
                    .GetField("_menu", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(context)!;

                return menu.Items.OfType<ToolStripMenuItem>()
                    .Select(item => item.Text!.Replace("&", string.Empty))
                    .ToArray();
            }
            finally
            {
                MethodInfo closeAllNotes = typeof(TrayApplicationContext)
                    .GetMethod("CloseAllNotes", BindingFlags.Instance | BindingFlags.NonPublic)!;
                closeAllNotes.Invoke(context, null);
                context.Dispose();
            }
        });

        Assert.Contains("Support", labels);
        Assert.Contains("Help", labels);
        Assert.Contains("New note (Alt+N)", labels);
        Assert.True(Array.IndexOf(labels, "Help") > Array.IndexOf(labels, "Support"));
        Assert.Equal("https://github.com/abukres/StickyNotes", TrayApplicationContext.SupportUrl);
    }
}
