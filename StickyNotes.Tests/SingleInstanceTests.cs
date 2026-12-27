using Xunit;

namespace StickyNotes.Tests;

public class SingleInstanceTests
{
    [Fact]
    public void TryAcquire_OnlyOneCallerWins()
    {
        string mutexName = @"Local\StickyNotesTest." + Guid.NewGuid().ToString("N");

        using Mutex? first = SingleInstance.TryAcquire(mutexName);
        Assert.NotNull(first);

        using (Mutex? second = SingleInstance.TryAcquire(mutexName))
        {
            Assert.Null(second);
        }

        first!.Dispose();

        using Mutex? third = SingleInstance.TryAcquire(mutexName);
        Assert.NotNull(third);
    }

    [Fact]
    public void SignalRunningInstance_NotifiesListener()
    {
        string messageName = "StickyNotes.Test." + Guid.NewGuid().ToString("N");
        int activations = 0;

        UiThread.Run(() =>
        {
            using var listener = new SingleInstanceListener(() => activations++, messageName);
            SingleInstance.SignalRunningInstance(messageName);

            for (int i = 0; i < 100 && activations == 0; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            return activations;
        });

        Assert.Equal(1, activations);
    }
}
