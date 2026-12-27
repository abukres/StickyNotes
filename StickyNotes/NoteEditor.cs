namespace StickyNotes;

/// <summary>
/// RichTextBox that forwards paste requests to the owning note so pasted text can be
/// handled as plain text or with formatting.
/// </summary>
internal sealed class NoteEditor : RichTextBox
{
    public event EventHandler? PasteRequested;

    public event EventHandler? PasteWithFormattingRequested;

    public event EventHandler? ToggleRenderModeRequested;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // RichTextBox pastes natively on Ctrl+V, which keeps clipboard formatting; intercept it
        // here so the note can strip that formatting by default.
        if (keyData == (Keys.Control | Keys.V) && PasteRequested is not null)
        {
            PasteRequested(this, EventArgs.Empty);
            return true;
        }

        if (keyData == (Keys.Control | Keys.Q) && PasteWithFormattingRequested is not null)
        {
            PasteWithFormattingRequested(this, EventArgs.Empty);
            return true;
        }

        // RichTextBox consumes Ctrl+E itself (paragraph centering), so it must be intercepted
        // here before the base control swallows it.
        if (keyData == (Keys.Control | Keys.E) && ToggleRenderModeRequested is not null)
        {
            ToggleRenderModeRequested(this, EventArgs.Empty);
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>
    /// Pastes using the native RichEdit paste so clipboard formatting (RTF/HTML) is preserved,
    /// bypassing the plain-text interception in <see cref="WndProc"/>.
    /// </summary>
    public void PasteWithFormatting()
    {
        Message msg = Message.Create(Handle, NativeMethods.WM_PASTE, IntPtr.Zero, IntPtr.Zero);
        base.WndProc(ref msg);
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
