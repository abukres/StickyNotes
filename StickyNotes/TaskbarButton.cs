using System.Runtime.InteropServices;

namespace StickyNotes;

/// <summary>
/// Adds or removes a window's taskbar button without recreating its handle, so notes stay
/// reachable from the taskbar after focus moves elsewhere.
/// </summary>
internal static class TaskbarButton
{
    [ThreadStatic]
    private static ITaskbarList? _taskbarList;

    [ThreadStatic]
    private static bool _initialized;

    public static void Show(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero) return;

        ITaskbarList? taskbarList = GetTaskbarList();
        if (taskbarList is null) return;

        try
        {
            taskbarList.AddTab(windowHandle);
        }
        catch (COMException)
        {
        }
    }

    public static void Hide(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero) return;

        ITaskbarList? taskbarList = GetTaskbarList();
        if (taskbarList is null) return;

        try
        {
            taskbarList.DeleteTab(windowHandle);
        }
        catch (COMException)
        {
        }
    }

    private static ITaskbarList? GetTaskbarList()
    {
        if (_initialized) return _taskbarList;
        _initialized = true;

        try
        {
            var taskbarList = (ITaskbarList)new TaskbarList();
            if (taskbarList.HrInit() >= 0)
            {
                _taskbarList = taskbarList;
            }
        }
        catch (COMException)
        {
            _taskbarList = null;
        }

        return _taskbarList;
    }

    [ComImport]
    [Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
    private class TaskbarList
    {
    }

    [ComImport]
    [Guid("56FDF342-FD6D-11d0-958A-006097C9A090")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList
    {
        [PreserveSig]
        int HrInit();

        [PreserveSig]
        int AddTab(IntPtr hwnd);

        [PreserveSig]
        int DeleteTab(IntPtr hwnd);

        [PreserveSig]
        int ActivateTab(IntPtr hwnd);

        [PreserveSig]
        int SetActiveAlt(IntPtr hwnd);
    }
}
