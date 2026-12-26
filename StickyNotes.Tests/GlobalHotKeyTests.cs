using System.Runtime.InteropServices;
using Xunit;

namespace StickyNotes.Tests;

[Collection("GlobalHotKeys")]
public class GlobalHotKeyTests
{
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [Fact]
    public void AltN_IsRegisteredAsGlobalHotKey()
    {
        bool registered = UiThread.Run(() =>
        {
            using var hotKey = new GlobalHotKey(HotKeyModifiers.Alt, Keys.N, () => { });
            return hotKey.IsRegistered;
        });

        Assert.True(registered);
    }

    [Fact]
    public void HotKeyMessage_InvokesCallback()
    {
        int calls = 0;
        UiThread.Run(() =>
        {
            using var hotKey = new GlobalHotKey(HotKeyModifiers.Alt, Keys.N, () => calls++);
            SendMessage(hotKey.Handle, NativeMethods.WM_HOTKEY, new IntPtr(GlobalHotKey.HotKeyId), IntPtr.Zero);
            SendMessage(hotKey.Handle, NativeMethods.WM_HOTKEY, new IntPtr(GlobalHotKey.HotKeyId + 1), IntPtr.Zero);
            return 0;
        });

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Dispose_ReleasesTheHotKeyRegistration()
    {
        UiThread.Run(() =>
        {
            const HotKeyModifiers modifiers = HotKeyModifiers.Control | HotKeyModifiers.Alt | HotKeyModifiers.Shift;

            var first = new GlobalHotKey(modifiers, Keys.F12, () => { });
            Assert.True(first.IsRegistered);

            using (var duplicate = new GlobalHotKey(modifiers, Keys.F12, () => { }))
            {
                Assert.False(duplicate.IsRegistered);
            }

            first.Dispose();

            using var second = new GlobalHotKey(modifiers, Keys.F12, () => { });
            Assert.True(second.IsRegistered);
            return 0;
        });
    }
}
