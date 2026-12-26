using System.Drawing;
using Xunit;

namespace StickyNotes.Tests;

public class NotePlacementTests
{
    private static readonly Rectangle WorkArea = new(0, 0, 1920, 1040);
    private static readonly Size NoteSize = new(400, 500);

    [Fact]
    public void FirstNote_IsCenteredInWorkingArea()
    {
        int step = 0;

        Point location = TrayApplicationContext.NextNoteLocation(WorkArea, NoteSize, ref step);

        Assert.Equal(760, location.X);
        Assert.Equal(270, location.Y);
    }

    [Fact]
    public void NextNote_IsShiftedRightAndDownFromPrevious()
    {
        int step = 0;

        Point first = TrayApplicationContext.NextNoteLocation(WorkArea, NoteSize, ref step);
        Point second = TrayApplicationContext.NextNoteLocation(WorkArea, NoteSize, ref step);

        Assert.True(second.X > first.X);
        Assert.True(second.Y > first.Y);
    }

    [Fact]
    public void Cascade_StaysInsideWorkingAreaAndNeverRepeatsPosition()
    {
        int step = 0;
        Point previous = default;

        for (int i = 0; i < 40; i++)
        {
            Point location = TrayApplicationContext.NextNoteLocation(WorkArea, NoteSize, ref step);

            Assert.InRange(location.X, WorkArea.Left, WorkArea.Right - NoteSize.Width);
            Assert.InRange(location.Y, WorkArea.Top, WorkArea.Bottom - NoteSize.Height);
            Assert.NotEqual(previous, location);
            previous = location;
        }
    }
}
