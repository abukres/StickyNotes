using System.Reflection;
using Xunit;

namespace StickyNotes.Tests;

[Collection("GlobalHotKeys")]
public class NoteActivationTests
{
    [Fact]
    public void NewNote_GetsForegroundFocus()
    {
        var result = UiThread.Run(() =>
        {
            var context = new TrayApplicationContext();
            try
            {
                MethodInfo openNote = typeof(TrayApplicationContext)
                    .GetMethod("OpenNote", BindingFlags.Instance | BindingFlags.NonPublic)!;
                openNote.Invoke(context, null);
                Application.DoEvents();

                var notes = (List<NoteForm>)typeof(TrayApplicationContext)
                    .GetField("_notes", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .GetValue(context)!;
                NoteForm latest = notes[^1];

                return (Handle: latest.Handle, Foreground: NativeMethods.GetForegroundWindow(), ContainsFocus: latest.ContainsFocus);
            }
            finally
            {
                MethodInfo closeAllNotes = typeof(TrayApplicationContext)
                    .GetMethod("CloseAllNotes", BindingFlags.Instance | BindingFlags.NonPublic)!;
                closeAllNotes.Invoke(context, null);
                context.Dispose();
            }
        });

        Assert.Equal(result.Handle, result.Foreground);
        Assert.True(result.ContainsFocus);
    }
}
