using System.Drawing;
using System.Reflection;
using Xunit;

namespace StickyNotes.Tests;

public class NoteFormPaintTests
{
    [Fact]
    public void OnPaint_WithPartialClip_RepaintsFullFrame()
    {
        var colors = UiThread.Run(() =>
        {
            var settings = new NoteSettings { Width = 320, Height = 360 };
            using var form = new NoteForm(settings);
            Size size = form.ClientSize;
            var clip = new Rectangle(0, size.Height - 20, size.Width, 20);

            using var buffer = new Bitmap(size.Width, size.Height);
            using (var graphics = Graphics.FromImage(buffer))
            {
                graphics.Clear(Color.Magenta);
                graphics.SetClip(clip);
                MethodInfo onPaint = typeof(NoteForm).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic)!;
                onPaint.Invoke(form, new object[] { new PaintEventArgs(graphics, clip) });
            }

            return (Margin: buffer.GetPixel(5, size.Height / 2), TitleBar: buffer.GetPixel(size.Width / 2, 5));
        });

        Assert.Equal(Color.FromArgb(255, 255, 180), colors.Margin);
        Assert.Equal(Color.FromArgb(235, 235, 235), colors.TitleBar);
    }
}
