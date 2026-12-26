namespace StickyNotes;

/// <summary>
/// Registers a system-wide hotkey on a hidden message window so the shortcut works even
/// when none of the note windows has focus.
/// </summary>
internal sealed class GlobalHotKey : NativeWindow, IDisposable
{
    internal const int HotKeyId = 1;

    private static readonly IntPtr MessageWindowParent = new(-3);

    private readonly Action _callback;
    private readonly uint _modifiers;
    private readonly uint _virtualKey;
    private bool _registered;

    public GlobalHotKey(HotKeyModifiers modifiers, Keys key, Action callback)
    {
        _callback = callback;
        _modifiers = (uint)modifiers | NativeMethods.MOD_NOREPEAT;
        _virtualKey = (uint)key;
        CreateHandle(new CreateParams { Parent = MessageWindowParent });
        _registered = NativeMethods.RegisterHotKey(Handle, HotKeyId, _modifiers, _virtualKey);
    }

    public bool IsRegistered => _registered;

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt64() == HotKeyId)
        {
            _callback();
            return;
        }

        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(Handle, HotKeyId);
            _registered = false;
        }

        DestroyHandle();
    }
}

[Flags]
internal enum HotKeyModifiers : uint
{
    None = 0,
    Alt = 0x0001,
    Control = 0x0002,
    Shift = 0x0004,
    Windows = 0x0008,
}
