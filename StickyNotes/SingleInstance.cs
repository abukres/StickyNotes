namespace StickyNotes;

/// <summary>
/// Keeps the app to a single process (and a single system tray icon) per user session. A second
/// launch signals the running instance to open a note instead of starting another copy.
/// </summary>
internal static class SingleInstance
{
    internal const string DefaultMutexName = @"Local\StickyNotes.SingleInstance";
    internal const string ActivationMessageName = "StickyNotes.Activate";

    public static Mutex? TryAcquire(string mutexName = DefaultMutexName)
    {
        var mutex = new Mutex(initiallyOwned: true, mutexName, out bool createdNew);
        if (createdNew)
        {
            return mutex;
        }

        mutex.Dispose();
        return null;
    }

    public static void SignalRunningInstance(string messageName = ActivationMessageName)
    {
        int message = (int)NativeMethods.RegisterWindowMessage(messageName);
        if (message != 0)
        {
            NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, message, IntPtr.Zero, IntPtr.Zero);
        }
    }
}

/// <summary>
/// Hidden top-level window that listens for the activation message broadcast by a second launch.
/// </summary>
internal sealed class SingleInstanceListener : NativeWindow, IDisposable
{
    private readonly Action _activation;
    private readonly int _message;

    public SingleInstanceListener(Action activation, string messageName = SingleInstance.ActivationMessageName)
    {
        _activation = activation;
        _message = (int)NativeMethods.RegisterWindowMessage(messageName);
        CreateHandle(new CreateParams());
    }

    protected override void WndProc(ref Message m)
    {
        if (_message != 0 && m.Msg == _message)
        {
            _activation();
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        DestroyHandle();
    }
}
