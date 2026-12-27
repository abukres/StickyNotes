using System.ComponentModel;
using System.Diagnostics;

namespace StickyNotes;

/// <summary>
/// Owns the system tray icon and the open note windows. The app keeps running in the
/// tray even when every note is closed.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    internal const string SupportUrl = "https://github.com/abukres/StickyNotes";

    private const int CascadeOffset = 28;

    private readonly NoteSettings _settings;
    private readonly Icon _icon;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _closeAllItem;
    private readonly GlobalHotKey _newNoteHotKey;
    private readonly SingleInstanceListener _instanceListener;
    private readonly List<NoteForm> _notes = new();
    private int _cascadeStep;

    public TrayApplicationContext()
    {
        _settings = SettingsStore.Load();

        var newNoteItem = new ToolStripMenuItem("&New note (Alt+N)");
        newNoteItem.Click += (_, _) => OpenNote();
        _closeAllItem = new ToolStripMenuItem("Close &all notes");
        _closeAllItem.Click += (_, _) => CloseAllNotes();
        var supportItem = new ToolStripMenuItem("&Support");
        supportItem.Click += (_, _) => OpenSupport();
        var helpItem = new ToolStripMenuItem("&Help");
        helpItem.Click += (_, _) => HelpForm.ShowOrFocus();
        var exitItem = new ToolStripMenuItem("E&xit");
        exitItem.Click += (_, _) => ExitApplication();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            newNoteItem,
            _closeAllItem,
            new ToolStripSeparator(),
            supportItem,
            helpItem,
            new ToolStripSeparator(),
            exitItem,
        });

        _icon = AppIcon.Create();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "Sticky Notes",
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _notifyIcon.MouseClick += OnNotifyIconMouseClick;

        _newNoteHotKey = new GlobalHotKey(HotKeyModifiers.Alt, Keys.N, OpenNote);
        _instanceListener = new SingleInstanceListener(OpenNote);

        UpdateMenu();
        OpenNote();
    }

    private void OnNotifyIconMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Clicks == 1)
        {
            OpenNote();
        }
    }

    private void OpenNote()
    {
        var note = new NoteForm(_settings, OpenNote);
        note.FormClosed += OnNoteClosed;
        PlaceNote(note);
        _notes.Add(note);
        UpdateMenu();
        note.Show();
        note.BringToForeground();
    }

    private void OnNoteClosed(object? sender, FormClosedEventArgs e)
    {
        if (sender is NoteForm note)
        {
            _notes.Remove(note);
            if (_notes.Count == 0)
            {
                _cascadeStep = 0;
            }

            UpdateMenu();
        }
    }

    private void PlaceNote(NoteForm note)
    {
        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        note.Location = NextNoteLocation(area, note.Size, ref _cascadeStep);
    }

    /// <summary>
    /// Centers the first note and shifts every following note right and down so it does not
    /// hide exactly behind the previous one. The cascade restarts once it leaves the working area.
    /// </summary>
    internal static Point NextNoteLocation(Rectangle area, Size noteSize, ref int cascadeStep)
    {
        int x = area.Left + Math.Max(0, (area.Width - noteSize.Width) / 2);
        int y = area.Top + Math.Max(0, (area.Height - noteSize.Height) / 2);

        if (cascadeStep > 0)
        {
            int shiftedX = x + cascadeStep * CascadeOffset;
            int shiftedY = y + cascadeStep * CascadeOffset;
            if (shiftedX + noteSize.Width <= area.Right && shiftedY + noteSize.Height <= area.Bottom)
            {
                x = shiftedX;
                y = shiftedY;
            }
            else
            {
                cascadeStep = 0;
            }
        }

        cascadeStep++;
        return new Point(x, y);
    }

    internal static void OpenSupport()
    {
        try
        {
            Process.Start(new ProcessStartInfo(SupportUrl) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ObjectDisposedException)
        {
            // Opening the support page is non-critical; ignore shell failures.
        }
    }

    private void CloseAllNotes()
    {
        foreach (NoteForm note in _notes.ToArray())
        {
            note.Close();
        }
    }

    private void ExitApplication()
    {
        CloseAllNotes();
        HelpForm.CloseActive();
        _notifyIcon.Visible = false;
        ExitThread();
    }

    private void UpdateMenu()
    {
        _closeAllItem.Enabled = _notes.Count > 0;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _newNoteHotKey.Dispose();
            _instanceListener.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            _icon.Dispose();
        }

        base.Dispose(disposing);
    }
}
