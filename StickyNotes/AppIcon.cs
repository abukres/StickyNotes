namespace StickyNotes;

/// <summary>
/// Creates the sticky note icon shown in the system tray.
/// </summary>
internal static class AppIcon
{
    private static readonly Color BodyColor = Color.FromArgb(255, 255, 180);
    private static readonly Color BorderColor = Color.FromArgb(220, 30, 30);

    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(BodyColor);
            using var borderBrush = new SolidBrush(BorderColor);
            const int border = 3;
            graphics.FillRectangle(borderBrush, 0, 0, 32, border);
            graphics.FillRectangle(borderBrush, 0, 32 - border, 32, border);
            graphics.FillRectangle(borderBrush, 0, 0, border, 32);
            graphics.FillRectangle(borderBrush, 32 - border, 0, border, 32);
        }

        IntPtr handle = bitmap.GetHicon();
        try
        {
            using Icon temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }
}
