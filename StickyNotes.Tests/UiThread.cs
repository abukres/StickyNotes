namespace StickyNotes.Tests;

internal static class UiThread
{
    public static T Run<T>(Func<T> func)
    {
        T result = default!;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = func();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (error != null)
        {
            throw new InvalidOperationException("STA thread failed: " + error, error);
        }

        return result;
    }

    public static string LoadRtfText(string rtf) => Run(() =>
    {
        using var box = new RichTextBox();
        box.Rtf = rtf;
        // RichEdit reports soft line breaks (\line) as vertical tabs.
        return box.Text.Replace("\r\n", "\n").Replace('\r', '\n').Replace('\v', '\n');
    });
}
