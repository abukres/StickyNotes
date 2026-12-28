using System.Text;
using StickyNotes.Markdown;

namespace StickyNotes;

/// <summary>
/// Non-modal help window showing the available keyboard shortcuts and what they do.
/// </summary>
internal sealed class HelpForm : Form
{
    private static readonly Color BodyColor = Color.FromArgb(255, 255, 180);
    private static readonly Color TextColor = Color.FromArgb(24, 24, 24);

    internal static readonly (string Shortcut, string Description)[] Shortcuts =
    {
        ("Alt+N", "Open a new note from anywhere"),
        ("Ctrl+N", "Open a new note"),
        ("Alt+T", "Toggle always on top"),
        ("Ctrl+E", "Toggle between rendered Markdown and raw Markdown editing"),
        ("Ctrl+V", "Paste as plain text (removes formatting) or an image"),
        ("Ctrl+Q", "Paste with formatting"),
        ("Ctrl+C", "Copy selected text"),
        ("Ctrl+X", "Cut selected text"),
        ("Ctrl+A", "Select all text"),
        ("Delete / Backspace", "Delete selected text; with all text selected, clears the note"),
        ("Esc", "Close this help window"),
    };

    internal static string HelpMarkdown { get; } = BuildHelpMarkdown();

    private static HelpForm? _active;
    private readonly Icon _icon;

    public HelpForm()
    {
        _icon = AppIcon.Create();
        Text = "Sticky Notes Help";
        Icon = _icon;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        KeyPreview = true;
        BackColor = BodyColor;
        ForeColor = TextColor;
        Padding = new Padding(16);
        ClientSize = new Size(520, 460);

        var content = new RichTextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = BodyColor,
            ForeColor = TextColor,
            ReadOnly = true,
            DetectUrls = false,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            Dock = DockStyle.Fill,
            TabStop = false,
        };
        content.Rtf = MarkdownRtfRenderer.ToRtf(HelpMarkdown);
        Controls.Add(content);
    }

    internal static void ShowOrFocus()
    {
        if (_active is null || _active.IsDisposed)
        {
            _active = new HelpForm();
            _active.FormClosed += (_, _) => _active = null;
            _active.Show();
        }

        WindowActivation.BringToForeground(_active.Handle);
        _active.Activate();
    }

    internal static void CloseActive()
    {
        _active?.Close();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _icon.Dispose();
        }
    }

    private static string BuildHelpMarkdown()
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Sticky Notes Help");
        builder.AppendLine();
        builder.AppendLine("## Keyboard shortcuts");
        builder.AppendLine();
        foreach (var (shortcut, description) in Shortcuts)
        {
            builder.Append("- **").Append(shortcut).Append("** — ").Append(description).AppendLine();
        }
        builder.AppendLine();
        builder.AppendLine("Tip: double-click a rendered note to edit the raw Markdown.");
        return builder.ToString();
    }
}
