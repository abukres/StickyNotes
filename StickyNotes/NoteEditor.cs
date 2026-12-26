namespace StickyNotes;

/// <summary>
/// RichTextBox that forwards paste requests to the owning note so pasted markdown can be rendered.
/// </summary>
internal sealed class NoteEditor : RichTextBox
{
    public event EventHandler? PasteRequested;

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
