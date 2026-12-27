using System.Reflection;
using Xunit;

namespace StickyNotes.Tests;

public class NoteEditorBehaviorTests
{
    [Fact]
    public void SelectedText_WithNewlines_ProducesSingleLineBreaks()
    {
        string result = UiThread.Run(() =>
        {
            using var box = new RichTextBox();
            box.SelectedText = "line one\nline two";
            return box.Text;
        });

        string normalized = result.Replace("\r\n", "\n").Replace('\r', '\n');
        Assert.Equal("line one\nline two", normalized);
    }

    [Fact]
    public void RenderedRtf_CanBeEditedBackToPlainSource()
    {
        string source = "# Title\n\nSome **bold** text";
        string rtf = StickyNotes.Markdown.MarkdownRtfRenderer.ToRtf(source);

        string roundTripped = UiThread.Run(() =>
        {
            using var box = new RichTextBox();
            box.Rtf = rtf;
            box.Text = source;
            return box.Text;
        });

        string normalized = roundTripped.Replace("\r\n", "\n").Replace('\r', '\n');
        Assert.Equal("# Title\n\nSome **bold** text", normalized);
    }

    [Fact]
    public void TypedMarkdown_StaysPlainTextUntilCtrlE()
    {
        var result = UiThread.Run(() =>
        {
            var settings = new NoteSettings();
            using var form = new NoteForm(settings);
            settings.Width = form.Width;
            settings.Height = form.Height;
            var editor = Assert.IsType<NoteEditor>(form.Controls[0]);
            _ = editor.Handle;

            editor.Text = "- ";
            PumpFor(900);
            bool readOnlyAfterDashSpace = editor.ReadOnly;
            string textAfterDashSpace = editor.Text;

            editor.AppendText("item");
            PumpFor(900);
            bool readOnlyAfterTyping = editor.ReadOnly;
            string textAfterTyping = editor.Text;

            bool handled = PressCtrlE(editor);
            return (readOnlyAfterDashSpace, textAfterDashSpace, readOnlyAfterTyping, textAfterTyping,
                handled, editor.ReadOnly, editor.Text);
        });

        Assert.False(result.readOnlyAfterDashSpace);
        Assert.Equal("- ", result.textAfterDashSpace);
        Assert.False(result.readOnlyAfterTyping);
        Assert.Equal("- item", result.textAfterTyping);
        Assert.True(result.handled);
        Assert.True(result.ReadOnly);
        Assert.DoesNotContain("- ", result.Text);
    }

    [Fact]
    public void SelectAllThenDelete_InRenderedMode_ClearsNote()
    {
        var result = UiThread.Run(() =>
        {
            var settings = new NoteSettings();
            using var form = new NoteForm(settings);
            settings.Width = form.Width;
            settings.Height = form.Height;
            var editor = Assert.IsType<NoteEditor>(form.Controls[0]);
            _ = editor.Handle;

            editor.Text = "# Title\n\nSome **bold** text";
            Assert.True(PressCtrlE(editor));
            Assert.True(editor.ReadOnly);

            editor.SelectAll();
            MethodInfo onKeyDown = typeof(NoteForm).GetMethod("OnKeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!;
            onKeyDown.Invoke(form, new object[] { new KeyEventArgs(Keys.Delete) });

            return (editor.ReadOnly, editor.TextLength, editor.Text);
        });

        Assert.False(result.ReadOnly);
        Assert.Equal(0, result.TextLength);
        Assert.Equal(string.Empty, result.Text);
    }

    [Fact]
    public void CtrlE_TogglesBetweenRenderedAndEditModes()
    {
        var result = UiThread.Run(() =>
        {
            var settings = new NoteSettings();
            using var form = new NoteForm(settings);
            settings.Width = form.Width;
            settings.Height = form.Height;
            var editor = Assert.IsType<NoteEditor>(form.Controls[0]);
            _ = editor.Handle;

            editor.Text = "**Changes**";
            Assert.True(PressCtrlE(editor));
            Assert.True(editor.ReadOnly);

            bool handledEdit = PressCtrlE(editor);
            string editText = editor.Text;
            bool readOnlyInEditMode = editor.ReadOnly;

            bool handledRender = PressCtrlE(editor);
            return (handledEdit, readOnlyInEditMode, editText, handledRender, editor.ReadOnly, editor.Text.Trim());
        });

        Assert.True(result.handledEdit);
        Assert.False(result.readOnlyInEditMode);
        Assert.Equal("**Changes**", result.editText);
        Assert.True(result.handledRender);
        Assert.True(result.ReadOnly);
        Assert.Equal("Changes", result.Item6);
    }

    private static bool PressCtrlE(NoteEditor editor)
    {
        MethodInfo processCmdKey = typeof(NoteEditor)
            .GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Message msg = Message.Create(editor.Handle, 0x0100, (IntPtr)0x45, IntPtr.Zero);
        return (bool)processCmdKey.Invoke(editor, new object[] { msg, Keys.Control | Keys.E })!;
    }

    private static void PumpFor(int milliseconds)
    {
        long deadline = Environment.TickCount64 + milliseconds;
        while (Environment.TickCount64 < deadline)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }
}
