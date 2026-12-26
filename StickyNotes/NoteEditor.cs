namespace StickyNotes;

/// <summary>
/// RichTextBox that forwards paste requests to the owning note so pasted markdown can be rendered.
/// </summary>
internal sealed class NoteEditor : RichTextBox
{
    public event EventHandler? PasteRequested;

    public event EventHandler? ToggleRenderModeRequested;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // RichTextBox consumes Ctrl+E itself (paragraph centering), so it must be intercepted
        // here before the base control swallows it.
        if (keyData == (Keys.Control | Keys.E) && ToggleRenderModeRequested is not null)
        {
            ToggleRenderModeRequested(this, EventArgs.Empty);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_PASTE)
        {
            PasteRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref m);
    }
}
