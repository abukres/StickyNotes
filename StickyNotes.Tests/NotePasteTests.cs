using System.Reflection;
using System.Runtime.InteropServices;
using Xunit;

namespace StickyNotes.Tests;

[Collection("Clipboard")]
public class NotePasteTests
{
    [Fact]
    public void CtrlV_PastesPlainTextWithoutClipboardFormatting()
    {
        var (handled, readOnly, text, bold, color) = UiThread.Run(() =>
        {
            SetRichClipboardText("Hello", Color.Red);
            using var form = CreateNote(out NoteEditor editor);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            editor.SelectAll();
            return (ctrlVHandled, editor.ReadOnly, editor.Text, editor.SelectionFont?.Bold ?? false, editor.SelectionColor);
        });

        Assert.True(handled);
        Assert.False(readOnly);
        Assert.Equal("Hello", text);
        Assert.False(bold);
        Assert.Equal(Color.FromArgb(24, 24, 24).ToArgb(), color.ToArgb());
    }

    [Fact]
    public void CtrlV_PastesMarkdownAsPlainText()
    {
        var (handled, readOnly, text, bold) = UiThread.Run(() =>
        {
            SetClipboardText("**Changes**");
            using var form = CreateNote(out NoteEditor editor);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            editor.SelectAll();
            return (ctrlVHandled, editor.ReadOnly, editor.Text, editor.SelectionFont?.Bold ?? false);
        });

        Assert.True(handled);
        Assert.False(readOnly);
        Assert.Equal("**Changes**", text);
        Assert.False(bold);
    }

    [Fact]
    public void CtrlQ_PastesWithClipboardFormatting()
    {
        var (handled, text, bold, color) = UiThread.Run(() =>
        {
            SetRichClipboardText("Hello", Color.Red);
            using var form = CreateNote(out NoteEditor editor);

            bool ctrlQHandled = PressKey(editor, Keys.Control | Keys.Q);
            editor.Select(0, "Hello".Length);
            return (ctrlQHandled, editor.Text.Trim(), editor.SelectionFont?.Bold ?? false, editor.SelectionColor);
        });

        Assert.True(handled);
        Assert.Equal("Hello", text);
        Assert.True(bold);
        Assert.Equal(Color.Red.ToArgb(), color.ToArgb());
    }

    [Fact]
    public void CtrlQ_PastesMarkdownRendered()
    {
        var (handled, readOnly, text) = UiThread.Run(() =>
        {
            SetClipboardText("**Changes**");
            using var form = CreateNote(out NoteEditor editor);

            bool ctrlQHandled = PressKey(editor, Keys.Control | Keys.Q);
            return (ctrlQHandled, editor.ReadOnly, editor.Text.Trim());
        });

        Assert.True(handled);
        Assert.True(readOnly);
        Assert.Equal("Changes", text);
    }

    private static NoteForm CreateNote(out NoteEditor editor)
    {
        var settings = new NoteSettings();
        var form = new NoteForm(settings);
        settings.Width = form.Width;
        settings.Height = form.Height;
        editor = Assert.IsType<NoteEditor>(form.Controls[0]);
        _ = editor.Handle;
        return form;
    }

    private static bool PressKey(NoteEditor editor, Keys keyData)
    {
        MethodInfo processCmdKey = typeof(NoteEditor)
            .GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Message msg = Message.Create(editor.Handle, 0x0100, IntPtr.Zero, IntPtr.Zero);
        return (bool)processCmdKey.Invoke(editor, new object[] { msg, keyData })!;
    }

    private static void SetClipboardText(string text)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, text);
        data.SetData(DataFormats.Text, text);
        SetClipboard(data);
    }

    private static void SetRichClipboardText(string text, Color color)
    {
        using var box = new RichTextBox();
        box.Text = text;
        box.SelectAll();
        using var boldFont = new Font(box.Font, FontStyle.Bold);
        box.SelectionFont = boldFont;
        box.SelectionColor = color;

        var data = new DataObject();
        data.SetData(DataFormats.Rtf, box.Rtf);
        data.SetData(DataFormats.UnicodeText, text);
        data.SetData(DataFormats.Text, text);
        SetClipboard(data);
    }

    private static void SetClipboard(IDataObject data)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(data, true);
                return;
            }
            catch (ExternalException) when (attempt < 10)
            {
                Thread.Sleep(50);
            }
        }
    }
}
