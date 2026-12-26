namespace StickyNotes;

/// <summary>
/// Brings a window to the foreground even when the app does not own the current foreground
/// window (for example when a note is opened from the global hotkey while another app is active).
/// </summary>
internal static class WindowActivation
{
    public static void BringToForeground(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero || !NativeMethods.IsWindow(windowHandle))
        {
            return;
        }

        IntPtr foreground = NativeMethods.GetForegroundWindow();
        if (foreground == windowHandle)
        {
            return;
        }

        if (NativeMethods.IsIconic(windowHandle))
        {
            NativeMethods.ShowWindow(windowHandle, NativeMethods.SW_RESTORE);
        }

        NativeMethods.BringWindowToTop(windowHandle);

        // Windows only lets the foreground process change the foreground window. Attaching to the
        // current foreground thread's input queue grants that permission for the call below.
        uint currentThread = NativeMethods.GetCurrentThreadId();
        uint foregroundThread = foreground == IntPtr.Zero
            ? 0
            : NativeMethods.GetWindowThreadProcessId(foreground, out _);
        bool attached = foregroundThread != 0
            && foregroundThread != currentThread
            && NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);

        try
        {
            NativeMethods.SetForegroundWindow(windowHandle);
        }
        finally
        {
            if (attached)
            {
                NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
            }
        }
    }
}
