namespace StickyNotes;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();

        using Mutex? mutex = SingleInstance.TryAcquire();
        if (mutex is null)
        {
            SingleInstance.SignalRunningInstance();
            return;
        }

        using var context = new TrayApplicationContext();
        Application.Run(context);
    }
}
