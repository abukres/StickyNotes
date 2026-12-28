using System.Drawing.Imaging;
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

    [Fact]
    public void CtrlV_PastesClipboardImageAndFitsNoteToImage()
    {
        const int imageWidth = 480;
        const int imageHeight = 360;

        var result = UiThread.Run(() =>
        {
            using var image = new Bitmap(imageWidth, imageHeight);
            SetClipboardImage(image);
            using var form = CreateNote(out NoteEditor editor);
            Size before = form.Size;

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            int scale(int logical) => (int)Math.Round(logical * form.DeviceDpi / 96.0, MidpointRounding.AwayFromZero);
            var expected = new Size(
                imageWidth + scale(12) * 2,
                imageHeight + scale(30) + scale(4) + scale(12));
            bool hasImage = editor.Rtf?.Contains("\\pict") == true;
            return (ctrlVHandled, before, size: form.Size, expected, hasImage, text: editor.Text);
        });

        Assert.True(result.ctrlVHandled);
        Assert.NotEqual(result.before, result.size);
        Assert.Equal(result.expected, result.size);
        Assert.True(result.hasImage);
        Assert.Equal(string.Empty, result.text.Trim());
    }

    [Fact]
    public void CtrlV_SmallClipboardImage_KeepsMinimumNoteSize()
    {
        var result = UiThread.Run(() =>
        {
            using var image = new Bitmap(16, 16);
            SetClipboardImage(image);
            using var form = CreateNote(out NoteEditor editor);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            bool hasImage = editor.Rtf?.Contains("\\pict") == true;
            return (ctrlVHandled, form.Size, form.MinimumSize, hasImage);
        });

        Assert.True(result.ctrlVHandled);
        Assert.Equal(result.MinimumSize, result.Size);
        Assert.True(result.hasImage);
    }

    [Fact]
    public void CtrlV_ImageInRenderedNote_LeavesEditModeWithImage()
    {
        var result = UiThread.Run(() =>
        {
            SetClipboardText("**Changes**");
            using var form = CreateNote(out NoteEditor editor);
            Assert.True(PressKey(editor, Keys.Control | Keys.Q));
            Assert.True(editor.ReadOnly);

            using var image = new Bitmap(320, 240);
            SetClipboardImage(image);
            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            bool hasImage = editor.Rtf?.Contains("\\pict") == true;
            return (ctrlVHandled, editor.ReadOnly, hasImage, editor.Text);
        });

        Assert.True(result.ctrlVHandled);
        Assert.False(result.ReadOnly);
        Assert.True(result.hasImage);
        Assert.Contains("Changes", result.Text);
    }

    [Fact]
    public void CtrlV_LargeClipboardImage_FitsNoteToScreenAndShowsImage()
    {
        const int imageWidth = 3200;
        const int imageHeight = 2000;

        var result = UiThread.Run(() =>
        {
            using var image = MakeSolidBitmap(imageWidth, imageHeight, Color.Red);
            SetClipboardImage(image);
            using var form = CreateNote(out NoteEditor editor);
            Rectangle area = Screen.FromControl(form).WorkingArea;

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            string rtf = editor.Rtf ?? string.Empty;
            int inset = Scale(form, 12);
            int vertical = Scale(form, 30) + Scale(form, 4) + Scale(form, 12);
            var display = new Size(form.Size.Width - inset * 2, form.Size.Height - vertical);
            Rectangle painted = MeasurePaintedExtent(editor, Color.Red);
            return (ctrlVHandled, size: form.Size, area, hasImage: rtf.Contains("\\pict"),
                goalWidth: ParseGoal(rtf, "\\picwgoal"), goalHeight: ParseGoal(rtf, "\\pichgoal"),
                display, painted, text: editor.Text);
        });

        Assert.True(result.ctrlVHandled);
        Assert.True(result.hasImage);
        Assert.True(result.size.Width <= result.area.Width);
        Assert.True(result.size.Height <= result.area.Height);
        Assert.InRange(result.goalWidth, 1, 32767);
        Assert.InRange(result.goalHeight, 1, 32767);
        Assert.Equal(string.Empty, result.text.Trim());
        Assert.InRange(result.painted.Width, result.display.Width - 4, result.display.Width + 4);
        Assert.InRange(result.painted.Height, result.display.Height - 4, result.display.Height + 4);
        double imageAspect = (double)imageWidth / imageHeight;
        double displayAspect = (double)result.display.Width / result.display.Height;
        Assert.InRange(displayAspect, imageAspect - 0.02, imageAspect + 0.02);
    }

    [Fact]
    public void CtrlV_BrowserStyleClipboard_PastesImageInsteadOfText()
    {
        var result = UiThread.Run(() =>
        {
            using var image = MakeSolidBitmap(640, 480, Color.Red);
            var data = new DataObject();
            data.SetData("PNG", new MemoryStream(EncodePng(image)));
            data.SetData(DataFormats.Dib, new MemoryStream(BuildDib(640, 480, topDown: false, bpp: 32)));
            data.SetData(DataFormats.Html, "<html><body><img src=\"x\" alt=\"alt text\"></body></html>");
            data.SetData(DataFormats.UnicodeText, "alt text");
            data.SetData(DataFormats.Text, "alt text");
            SetClipboard(data);
            using var form = CreateNote(out NoteEditor editor);
            int inset = Scale(form, 12);
            int vertical = Scale(form, 30) + Scale(form, 4) + Scale(form, 12);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            return (ctrlVHandled, form.Size, expected: new Size(640 + inset * 2, 480 + vertical),
                hasImage: editor.Rtf?.Contains("\\pict") == true, editor.Text);
        });

        Assert.True(result.ctrlVHandled);
        Assert.True(result.hasImage);
        Assert.Equal(result.expected, result.Size);
        Assert.DoesNotContain("alt text", result.Text);
    }

    [Fact]
    public void CtrlV_PngOnlyClipboard_PastesImage()
    {
        var result = UiThread.Run(() =>
        {
            using var image = MakeSolidBitmap(420, 280, Color.Red);
            var data = new DataObject();
            data.SetData("PNG", new MemoryStream(EncodePng(image)));
            SetClipboard(data);
            using var form = CreateNote(out NoteEditor editor);
            int inset = Scale(form, 12);
            int vertical = Scale(form, 30) + Scale(form, 4) + Scale(form, 12);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            return (ctrlVHandled, form.Size, expected: new Size(420 + inset * 2, 280 + vertical),
                hasImage: editor.Rtf?.Contains("\\pict") == true);
        });

        Assert.True(result.ctrlVHandled);
        Assert.True(result.hasImage);
        Assert.Equal(result.expected, result.Size);
    }

    [Fact]
    public void CtrlV_TopDownDibClipboard_PastesImage()
    {
        var result = UiThread.Run(() =>
        {
            var data = new DataObject();
            data.SetData(DataFormats.Dib, new MemoryStream(BuildDib(500, 300, topDown: true, bpp: 24)));
            SetClipboard(data);
            using var form = CreateNote(out NoteEditor editor);
            int inset = Scale(form, 12);
            int vertical = Scale(form, 30) + Scale(form, 4) + Scale(form, 12);

            bool ctrlVHandled = PressKey(editor, Keys.Control | Keys.V);
            Rectangle painted = MeasurePaintedExtent(editor, Color.Red);
            return (ctrlVHandled, form.Size, expected: new Size(500 + inset * 2, 300 + vertical),
                hasImage: editor.Rtf?.Contains("\\pict") == true, painted);
        });

        Assert.True(result.ctrlVHandled);
        Assert.True(result.hasImage);
        Assert.Equal(result.expected, result.Size);
        Assert.InRange(result.painted.Width, 496, 504);
        Assert.InRange(result.painted.Height, 296, 304);
    }

    [Fact]
    public void CtrlQ_BrowserStyleClipboard_PastesImageAndFitsNote()
    {
        var result = UiThread.Run(() =>
        {
            using var image = MakeSolidBitmap(480, 360, Color.Red);
            var data = new DataObject();
            data.SetData("PNG", new MemoryStream(EncodePng(image)));
            data.SetData(DataFormats.Html, "<html><body><img src=\"x\" alt=\"alt text\"></body></html>");
            data.SetData(DataFormats.UnicodeText, "alt text");
            SetClipboard(data);
            using var form = CreateNote(out NoteEditor editor);
            int inset = Scale(form, 12);
            int vertical = Scale(form, 30) + Scale(form, 4) + Scale(form, 12);

            bool ctrlQHandled = PressKey(editor, Keys.Control | Keys.Q);
            return (ctrlQHandled, form.Size, expected: new Size(480 + inset * 2, 360 + vertical),
                hasImage: editor.Rtf?.Contains("\\pict") == true, editor.Text);
        });

        Assert.True(result.ctrlQHandled);
        Assert.True(result.hasImage);
        Assert.Equal(result.expected, result.Size);
        Assert.DoesNotContain("alt text", result.Text);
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

    private static void SetClipboardImage(Image image)
    {
        var data = new DataObject();
        data.SetData(DataFormats.Bitmap, image);
        SetClipboard(data);
    }

    private static Bitmap MakeSolidBitmap(int width, int height, Color color)
    {
        var bitmap = new Bitmap(width, height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(color);
        return bitmap;
    }

    private static byte[] EncodePng(Image image)
    {
        using var stream = new MemoryStream();
        image.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }

    private static byte[] BuildDib(int width, int height, bool topDown, int bpp)
    {
        int bytesPerPixel = bpp / 8;
        int stride = ((width * bytesPerPixel) + 3) & ~3;
        int imageSize = stride * height;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(40);
        writer.Write(width);
        writer.Write(topDown ? -height : height);
        writer.Write((short)1);
        writer.Write((short)bpp);
        writer.Write(0);
        writer.Write(imageSize);
        writer.Write(2835);
        writer.Write(2835);
        writer.Write(0);
        writer.Write(0);
        var pixels = new byte[imageSize];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * stride + x * bytesPerPixel + 2] = 255;
            }
        }

        writer.Write(pixels);
        writer.Flush();
        return stream.ToArray();
    }

    private static int Scale(NoteForm form, int logical) =>
        (int)Math.Round(logical * form.DeviceDpi / 96.0, MidpointRounding.AwayFromZero);

    private static int ParseGoal(string rtf, string token)
    {
        int index = rtf.IndexOf(token, StringComparison.Ordinal);
        if (index < 0) return -1;
        index += token.Length;
        int end = index;
        while (end < rtf.Length && char.IsAsciiDigit(rtf[end]))
        {
            end++;
        }

        return end == index ? -1 : int.Parse(rtf[index..end]);
    }

    private static Rectangle MeasurePaintedExtent(Control control, Color contentColor)
    {
        int width = Math.Max(1, control.Width);
        int height = Math.Max(1, control.Height);
        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        control.DrawToBitmap(bitmap, new Rectangle(0, 0, width, height));
        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[data.Stride * height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            int left = width;
            int top = height;
            int right = -1;
            int bottom = -1;
            for (int y = 0; y < height; y++)
            {
                int row = y * data.Stride;
                for (int x = 0; x < width; x++)
                {
                    int i = row + x * 4;
                    if (Math.Abs(bytes[i + 2] - contentColor.R) < 80 &&
                        Math.Abs(bytes[i + 1] - contentColor.G) < 80 &&
                        Math.Abs(bytes[i] - contentColor.B) < 80)
                    {
                        if (x < left) left = x;
                        if (x > right) right = x;
                        if (y < top) top = y;
                        if (y > bottom) bottom = y;
                    }
                }
            }

            return right < 0 ? Rectangle.Empty : new Rectangle(left, top, right - left + 1, bottom - top + 1);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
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
