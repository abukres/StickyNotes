using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using StickyNotes.Markdown;

namespace StickyNotes;

/// <summary>
/// A single sticky note window: borderless and resizable, it remembers its size,
/// pastes plain text or images with Ctrl+V, and pastes formatted content with Ctrl+Q.
/// </summary>
internal sealed class NoteForm : Form
{
    private static readonly Color BodyColor = Color.FromArgb(255, 255, 180);
    private static readonly Color TitleBarColor = Color.FromArgb(235, 235, 235);
    private static readonly Color DragHandleColor = Color.FromArgb(189, 189, 189);
    private static readonly Color BorderColor = Color.FromArgb(190, 190, 190);
    private static readonly Color CloseGlyphColor = Color.FromArgb(24, 24, 24);
    private static readonly Color CloseHoverColor = Color.FromArgb(216, 216, 216);
    private static readonly Color ClosePressedColor = Color.FromArgb(200, 200, 200);
    private static readonly Color GripColor = Color.FromArgb(191, 191, 191);
    private static readonly Color TextColor = Color.FromArgb(24, 24, 24);
    private static readonly Font EditorFont = new("Segoe UI", 11f);

    private const int LogicalTitleBarHeight = 30;
    private const int LogicalCloseButtonSize = 30;
    private const int LogicalDragHandleWidth = 13;
    private const int LogicalBorderWidth = 1;
    private const int LogicalResizeZone = 6;
    private const int LogicalEditorInset = 12;
    private const int LogicalEditorTopGap = 4;
    private const int LogicalMinWidth = 220;
    private const int LogicalMinHeight = 200;
    private const int LogicalCloseGlyphSize = 11;
    private const int ClipboardRetryCount = 5;
    private const int ClipboardRetryDelayMs = 20;
    private const int MaxPictureGoalTwips = 32767;
    private const int BitmapFileHeaderSize = 14;
    private const int BitmapInfoHeaderSize = 40;
    private const string PngClipboardFormat = "PNG";
    private const string DibV5ClipboardFormat = "Format17";
    private const float LogicalCloseGlyphPenWidth = 2.2f;
    private const int LogicalGripDotSize = 2;
    private const int LogicalGripDotStep = 3;
    private const int LogicalGripOffset = 5;
    private const int GripDotCount = 3;

    private readonly NoteSettings _settings;
    private readonly Action? _newNoteRequested;
    private readonly Icon _icon;
    private readonly NoteEditor _editor;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _pasteItem;
    private readonly ToolStripMenuItem _pasteWithFormattingItem;
    private readonly ToolStripMenuItem _copyItem;
    private readonly ToolStripMenuItem _cutItem;
    private readonly ToolStripMenuItem _selectAllItem;
    private readonly ToolStripMenuItem _toggleModeItem;
    private readonly ToolStripMenuItem _alwaysOnTopItem;

    private string _source = string.Empty;
    private bool _renderMode;
    private bool _closeHovered;
    private bool _closePressed;
    private long _lastEditorClickTick;
    private Point _lastEditorClickPoint;

    public NoteForm(NoteSettings settings, Action? newNoteRequested = null)
    {
        _settings = settings;
        _newNoteRequested = newNoteRequested;
        _icon = AppIcon.Create();

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = true;
        Icon = _icon;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = BodyColor;
        ForeColor = TextColor;
        Text = "Sticky Note";
        SetStyle(
            ControlStyles.UserPaint |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        KeyPreview = true;

        _editor = new NoteEditor
        {
            BorderStyle = BorderStyle.None,
            BackColor = BodyColor,
            ForeColor = TextColor,
            Font = EditorFont,
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            HideSelection = false,
            AcceptsTab = true,
            WordWrap = true,
        };
        _editor.PasteRequested += (_, _) => PasteFromClipboard();
        _editor.PasteWithFormattingRequested += (_, _) => PasteFromClipboardWithFormatting();
        _editor.ToggleRenderModeRequested += (_, _) => ToggleRenderMode();
        _editor.LinkClicked += (_, e) => OpenLink(e.LinkText);
        _editor.MouseDown += OnEditorMouseDown;
        Controls.Add(_editor);

        _pasteItem = new ToolStripMenuItem("&Paste (Ctrl+V)");
        _pasteItem.Click += (_, _) => PasteFromClipboard();
        _pasteWithFormattingItem = new ToolStripMenuItem("Paste with &formatting (Ctrl+Q)");
        _pasteWithFormattingItem.Click += (_, _) => PasteFromClipboardWithFormatting();
        _copyItem = new ToolStripMenuItem("&Copy");
        _copyItem.Click += (_, _) => _editor.Copy();
        _cutItem = new ToolStripMenuItem("Cu&t");
        _cutItem.Click += (_, _) => _editor.Cut();
        _selectAllItem = new ToolStripMenuItem("Select &all");
        _selectAllItem.Click += (_, _) => _editor.SelectAll();
        _toggleModeItem = new ToolStripMenuItem();
        _toggleModeItem.Click += (_, _) => ToggleRenderMode();
        _alwaysOnTopItem = new ToolStripMenuItem("Always on &top (Alt+T)");
        _alwaysOnTopItem.Click += (_, _) => ToggleAlwaysOnTop();
        var supportItem = new ToolStripMenuItem("&Support");
        supportItem.Click += (_, _) => TrayApplicationContext.OpenSupport();
        var helpItem = new ToolStripMenuItem("&Help");
        helpItem.Click += (_, _) => HelpForm.ShowOrFocus();

        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            _pasteItem,
            _pasteWithFormattingItem,
            _copyItem,
            _cutItem,
            _selectAllItem,
            new ToolStripSeparator(),
            _toggleModeItem,
            _alwaysOnTopItem,
            new ToolStripSeparator(),
            supportItem,
            helpItem,
        });
        _contextMenu.Opening += (_, _) => UpdateContextMenu();

        ContextMenuStrip = _contextMenu;
        _editor.ContextMenuStrip = _contextMenu;

        MinimumSize = new Size(Scale(LogicalMinWidth), Scale(LogicalMinHeight));
        Rectangle area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        Size = new Size(
            Math.Clamp(_settings.Width, MinimumSize.Width, Math.Max(MinimumSize.Width, area.Width)),
            Math.Clamp(_settings.Height, MinimumSize.Height, Math.Max(MinimumSize.Height, area.Height)));

        LayoutEditor();
    }

    private int TitleBarHeight => Scale(LogicalTitleBarHeight);

    private Rectangle CloseButtonBounds
    {
        get
        {
            int size = Scale(LogicalCloseButtonSize);
            return new Rectangle(ClientSize.Width - size, 0, size, TitleBarHeight);
        }
    }

    private int Scale(int logical) => (int)Math.Round(logical * DeviceDpi / 96.0, MidpointRounding.AwayFromZero);

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        MinimumSize = new Size(Scale(LogicalMinWidth), Scale(LogicalMinHeight));
        LayoutEditor();
        _editor.Focus();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _editor.Focus();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        TaskbarButton.Hide(Handle);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        TaskbarButton.Show(Handle);
    }

    internal void BringToForeground()
    {
        WindowActivation.BringToForeground(Handle);
        Activate();
        _editor.Focus();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        MinimumSize = new Size(Scale(LogicalMinWidth), Scale(LogicalMinHeight));
        LayoutEditor();
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_editor is not null)
        {
            LayoutEditor();
        }

        Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        PersistSize();
        base.OnFormClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _icon.Dispose();
        }
    }

    private void LayoutEditor()
    {
        int inset = Scale(LogicalEditorInset);
        int top = TitleBarHeight + Scale(LogicalEditorTopGap);
        int width = Math.Max(0, ClientSize.Width - inset * 2);
        int height = Math.Max(0, ClientSize.Height - top - inset);
        _editor.SetBounds(inset, top, width, height);
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case NativeMethods.WM_NCHITTEST:
            {
                base.WndProc(ref m);
                long lp = m.LParam.ToInt64();
                var screenPoint = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                int hit = HitTest(PointToClient(screenPoint));
                if (hit != 0)
                {
                    m.Result = hit;
                }

                return;
            }

            case NativeMethods.WM_NCMOUSEMOVE:
                if (_closeHovered)
                {
                    _closeHovered = false;
                    Invalidate(CloseButtonBounds);
                }

                break;

            case NativeMethods.WM_EXITSIZEMOVE:
                base.WndProc(ref m);
                PersistSize();
                return;
        }

        base.WndProc(ref m);
    }

    private int HitTest(Point point)
    {
        int zone = Scale(LogicalResizeZone);
        bool left = point.X < zone;
        bool right = point.X >= ClientSize.Width - zone;
        bool top = point.Y < zone;
        bool bottom = point.Y >= ClientSize.Height - zone;

        if (top && left) return NativeMethods.HTTOPLEFT;
        if (top && right) return NativeMethods.HTTOPRIGHT;
        if (bottom && left) return NativeMethods.HTBOTTOMLEFT;
        if (bottom && right) return NativeMethods.HTBOTTOMRIGHT;
        if (left) return NativeMethods.HTLEFT;
        if (right) return NativeMethods.HTRIGHT;
        if (top) return NativeMethods.HTTOP;
        if (bottom) return NativeMethods.HTBOTTOM;

        if (point.Y < TitleBarHeight && !CloseButtonBounds.Contains(point))
        {
            return NativeMethods.HTCAPTION;
        }

        return 0;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hovered = CloseButtonBounds.Contains(e.Location);
        if (hovered != _closeHovered)
        {
            _closeHovered = hovered;
            Invalidate(CloseButtonBounds);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_closeHovered)
        {
            _closeHovered = false;
            Invalidate(CloseButtonBounds);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && CloseButtonBounds.Contains(e.Location))
        {
            _closePressed = true;
            Capture = true;
            Invalidate(CloseButtonBounds);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_closePressed) return;

        _closePressed = false;
        Capture = false;
        bool clicked = e.Button == MouseButtons.Left && CloseButtonBounds.Contains(e.Location);
        Invalidate(CloseButtonBounds);
        if (clicked)
        {
            Close();
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (_closePressed && !Capture)
        {
            _closePressed = false;
            Invalidate(CloseButtonBounds);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics graphics = e.Graphics;
        int width = ClientSize.Width;
        int height = ClientSize.Height;
        int border = Math.Max(1, Scale(LogicalBorderWidth));
        int titleHeight = TitleBarHeight;

        // Repaint the full frame on every paint so a resized double buffer can never show stale pixels.
        graphics.ResetClip();
        using (var bodyBrush = new SolidBrush(BodyColor))
        {
            graphics.FillRectangle(bodyBrush, 0, 0, width, height);
        }

        using (var titleBrush = new SolidBrush(TitleBarColor))
        {
            graphics.FillRectangle(titleBrush, 0, 0, width, titleHeight);
        }

        if (TopMost)
        {
            int handleWidth = Scale(LogicalDragHandleWidth);
            using var handleBrush = new SolidBrush(DragHandleColor);
            graphics.FillRectangle(handleBrush, border, border, handleWidth, Math.Max(0, titleHeight - border));
        }

        Rectangle closeBounds = CloseButtonBounds;
        if (_closeHovered || _closePressed)
        {
            using var hoverBrush = new SolidBrush(_closePressed ? ClosePressedColor : CloseHoverColor);
            graphics.FillRectangle(hoverBrush, closeBounds);
        }

        DrawCloseGlyph(graphics, closeBounds);
        DrawResizeGrip(graphics, width, height);

        using var borderPen = new Pen(BorderColor, border);
        float halfBorder = border / 2f;
        graphics.DrawRectangle(borderPen, halfBorder, halfBorder, width - border, height - border);
    }

    private void DrawCloseGlyph(Graphics graphics, Rectangle bounds)
    {
        int glyphSize = Scale(LogicalCloseGlyphSize);
        var glyphRect = new Rectangle(
            bounds.X + (bounds.Width - glyphSize) / 2,
            bounds.Y + (bounds.Height - glyphSize) / 2,
            glyphSize,
            glyphSize);

        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(CloseGlyphColor, (float)(LogicalCloseGlyphPenWidth * DeviceDpi / 96.0))
        {
            StartCap = LineCap.Flat,
            EndCap = LineCap.Flat,
        };
        graphics.DrawLine(pen, glyphRect.Left, glyphRect.Top, glyphRect.Right, glyphRect.Bottom);
        graphics.DrawLine(pen, glyphRect.Right, glyphRect.Top, glyphRect.Left, glyphRect.Bottom);
        graphics.Restore(state);
    }

    private void DrawResizeGrip(Graphics graphics, int width, int height)
    {
        int dot = Math.Max(1, Scale(LogicalGripDotSize));
        int step = Scale(LogicalGripDotStep);
        int offset = Scale(LogicalGripOffset);
        using var brush = new SolidBrush(GripColor);
        for (int i = 0; i < GripDotCount; i++)
        {
            for (int j = 0; j < GripDotCount; j++)
            {
                if (i + j > GripDotCount - 1) continue;
                int x = width - offset - i * step;
                int y = height - offset - j * step;
                graphics.FillRectangle(brush, x, y, dot, dot);
            }
        }
    }

    private void PersistSize()
    {
        if (WindowState != FormWindowState.Normal) return;

        int width = Math.Max(Width, MinimumSize.Width);
        int height = Math.Max(Height, MinimumSize.Height);
        if (_settings.Width == width && _settings.Height == height) return;

        _settings.Width = width;
        _settings.Height = height;
        SettingsStore.Save(_settings);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_renderMode && IsTypingKey(e))
        {
            bool allSelected = _editor.TextLength > 0 &&
                               _editor.SelectionStart == 0 &&
                               _editor.SelectionLength == _editor.TextLength;
            EnterEditMode(allSelected);
            if (allSelected && e.KeyCode is Keys.Delete or Keys.Back)
            {
                _editor.SelectedText = string.Empty;
                _source = string.Empty;
                e.Handled = true;
                e.SuppressKeyPress = true;
            }

            return;
        }

        if (e.Control && e.KeyCode == Keys.E)
        {
            ToggleRenderMode();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
        else if (e.Control && e.KeyCode == Keys.N)
        {
            _newNoteRequested?.Invoke();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    private static bool IsTypingKey(KeyEventArgs e)
    {
        if (e.Control || e.Alt) return false;

        Keys key = e.KeyCode;
        if (key is Keys.Back or Keys.Delete or Keys.Enter or Keys.Tab or Keys.Space) return true;
        if (key is >= Keys.D0 and <= Keys.D9) return true;
        if (key is >= Keys.A and <= Keys.Z) return true;
        if (key is >= Keys.NumPad0 and <= Keys.Divide) return true;
        if (key is >= Keys.OemSemicolon and <= Keys.OemBackslash) return true;
        return false;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Alt | Keys.T))
        {
            ToggleAlwaysOnTop();
            return true;
        }

        if (keyData == (Keys.Alt | Keys.N))
        {
            _newNoteRequested?.Invoke();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ToggleAlwaysOnTop()
    {
        TopMost = !TopMost;
        UpdateAlwaysOnTopItem();
        Invalidate();
    }

    private void UpdateAlwaysOnTopItem()
    {
        _alwaysOnTopItem.Text = "Always on &top (Alt+T)";
        _alwaysOnTopItem.Checked = TopMost;
    }

    private void ToggleRenderMode()
    {
        if (_renderMode)
        {
            EnterEditMode();
        }
        else
        {
            EnterRenderMode();
        }
    }

    private void EnterRenderMode()
    {
        _source = NormalizeNewlines(_editor.Text);
        _renderMode = true;
        _editor.ReadOnly = true;
        _editor.Rtf = MarkdownRtfRenderer.ToRtf(_source);
        ScrollEditorToTop();
    }

    private void EnterEditMode(bool keepSelectAll = false)
    {
        _renderMode = false;
        _editor.ReadOnly = false;
        _editor.Text = _source;
        _editor.SelectAll();
        _editor.SelectionFont = EditorFont;
        _editor.SelectionColor = TextColor;
        _editor.SelectionBackColor = BodyColor;
        if (keepSelectAll)
        {
            _editor.SelectAll();
        }
        else
        {
            _editor.Select(_editor.TextLength, 0);
            _editor.ScrollToCaret();
        }
    }

    private void ScrollEditorToTop()
    {
        _editor.Select(0, 0);
        _editor.ScrollToCaret();
    }

    private void OnEditorMouseDown(object? sender, MouseEventArgs e)
    {
        if (!_renderMode || e.Button != MouseButtons.Left) return;

        long now = Environment.TickCount64;
        bool withinTime = now - _lastEditorClickTick <= SystemInformation.DoubleClickTime;
        bool withinBounds = Math.Abs(e.X - _lastEditorClickPoint.X) <= SystemInformation.DoubleClickSize.Width &&
                            Math.Abs(e.Y - _lastEditorClickPoint.Y) <= SystemInformation.DoubleClickSize.Height;
        bool isDoubleClick = e.Clicks >= 2 || (withinTime && withinBounds);

        _lastEditorClickTick = now;
        _lastEditorClickPoint = e.Location;

        if (isDoubleClick)
        {
            _lastEditorClickTick = 0;
            EnterEditMode();
        }
    }

    private void PasteFromClipboard()
    {
        if (TryPasteClipboardImage()) return;

        string? text = GetClipboardText();
        if (string.IsNullOrEmpty(text)) return;
        InsertPlainText(NormalizeNewlines(text));
    }

    private void PasteFromClipboardWithFormatting()
    {
        if (TryPasteClipboardImage()) return;

        if (ClipboardHasRichFormatting())
        {
            if (_renderMode)
            {
                EnterEditMode();
            }

            _editor.PasteWithFormatting();
            return;
        }

        string? text = GetClipboardText();
        if (string.IsNullOrEmpty(text)) return;

        text = NormalizeNewlines(text);

        if (MarkdownDetector.LooksLikeMarkdown(text))
        {
            if (_renderMode)
            {
                _source = text;
                _editor.Rtf = MarkdownRtfRenderer.ToRtf(_source);
                ScrollEditorToTop();
                return;
            }

            _editor.SelectionFont = EditorFont;
            _editor.SelectionColor = TextColor;
            _editor.SelectionBackColor = BodyColor;
            _editor.SelectedText = text;
            EnterRenderMode();
            return;
        }

        InsertPlainText(text);
    }

    private void InsertPlainText(string text)
    {
        if (_renderMode)
        {
            EnterEditMode();
        }

        _editor.SelectionFont = EditorFont;
        _editor.SelectionColor = TextColor;
        _editor.SelectionBackColor = BodyColor;
        _editor.SelectedText = text;
        _editor.ScrollToCaret();
    }

    private bool TryPasteClipboardImage()
    {
        using Image? image = GetClipboardImage();
        if (image is null) return false;

        Size displaySize = GetImageDisplaySize(image.Size);
        string? rtf = BuildImageRtf(image, displaySize);
        if (rtf is null) return false;

        if (_renderMode)
        {
            EnterEditMode();
        }

        _editor.SelectionFont = EditorFont;
        _editor.SelectionColor = TextColor;
        _editor.SelectionBackColor = BodyColor;
        _editor.SelectedRtf = rtf;
        if (!PictureInsertedAtCaret()) return false;

        _editor.ScrollToCaret();
        ResizeNoteForImage(displaySize);
        return true;
    }

    private bool PictureInsertedAtCaret()
    {
        int caret = _editor.SelectionStart;
        if (caret <= 0) return false;

        _editor.Select(caret - 1, 1);
        bool inserted = _editor.SelectedRtf.Contains("\\pict", StringComparison.Ordinal);
        _editor.Select(caret, 0);
        return inserted;
    }

    private Size GetImageDisplaySize(Size imageSize)
    {
        int inset = Scale(LogicalEditorInset);
        int top = TitleBarHeight + Scale(LogicalEditorTopGap);
        Rectangle area = Screen.FromControl(this).WorkingArea;
        // RichEdit silently drops pictures whose twip goal exceeds a signed 16-bit value.
        int maxGoalPixels = Math.Max(1, MaxPictureGoalTwips * DeviceDpi / 1440);
        int maxWidth = Math.Max(1, Math.Min(area.Width - inset * 2, maxGoalPixels));
        int maxHeight = Math.Max(1, Math.Min(area.Height - top - inset, maxGoalPixels));

        double scale = Math.Min(1.0, Math.Min((double)maxWidth / imageSize.Width, (double)maxHeight / imageSize.Height));
        return new Size(
            Math.Clamp((int)Math.Round(imageSize.Width * scale), 1, maxWidth),
            Math.Clamp((int)Math.Round(imageSize.Height * scale), 1, maxHeight));
    }

    private void ResizeNoteForImage(Size imageSize)
    {
        int inset = Scale(LogicalEditorInset);
        int top = TitleBarHeight + Scale(LogicalEditorTopGap);
        int desiredWidth = imageSize.Width + inset * 2;
        int desiredHeight = imageSize.Height + top + inset;

        Rectangle area = Screen.FromControl(this).WorkingArea;
        int minWidth = MinimumSize.Width;
        int minHeight = MinimumSize.Height;
        int maxWidth = Math.Max(minWidth, area.Width);
        int maxHeight = Math.Max(minHeight, area.Height);
        Size = new Size(
            Math.Clamp(desiredWidth, minWidth, maxWidth),
            Math.Clamp(desiredHeight, minHeight, maxHeight));
        PersistSize();
    }

    private string? BuildImageRtf(Image image, Size displaySize)
    {
        Bitmap? scaled = null;
        try
        {
            Image picture = image;
            if (image.Width > displaySize.Width || image.Height > displaySize.Height)
            {
                scaled = ResizeImage(image, displaySize);
                picture = scaled;
            }

            using var stream = new MemoryStream();
            picture.Save(stream, ImageFormat.Png);
            byte[] bytes = stream.ToArray();

            var builder = new StringBuilder(bytes.Length * 2 + 96);
            builder.Append("{\\rtf1\\ansi\\deff0{\\pict\\pngblip\\picw")
                .Append(picture.Width)
                .Append("\\pich").Append(picture.Height)
                .Append("\\picwgoal").Append(TwipsForPixels(displaySize.Width))
                .Append("\\pichgoal").Append(TwipsForPixels(displaySize.Height))
                .Append(' ');
            foreach (byte value in bytes)
            {
                builder.Append(value.ToString("x2"));
            }

            builder.Append("}}");
            return builder.ToString();
        }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException or NotSupportedException or ArgumentException or OutOfMemoryException)
        {
            return null;
        }
        finally
        {
            scaled?.Dispose();
        }
    }

    private static Bitmap ResizeImage(Image image, Size size)
    {
        var result = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
        try
        {
            using var graphics = Graphics.FromImage(result);
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            using var attributes = new ImageAttributes();
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            graphics.DrawImage(
                image,
                new Rectangle(0, 0, size.Width, size.Height),
                0,
                0,
                image.Width,
                image.Height,
                GraphicsUnit.Pixel,
                attributes);
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    private int TwipsForPixels(int pixels) =>
        Math.Clamp((int)Math.Round(pixels * 1440.0 / DeviceDpi, MidpointRounding.AwayFromZero), 1, MaxPictureGoalTwips);

    private static Image? GetClipboardImage()
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                IDataObject? data = Clipboard.GetDataObject();
                if (data is null) return null;

                Image? image = TryLoadPngImage(data) ?? TryLoadDibImage(data);
                if (image is not null) return image;
                return data.GetDataPresent(DataFormats.Bitmap)
                    ? data.GetData(DataFormats.Bitmap, true) as Image
                    : null;
            }
            catch (ExternalException)
            {
                if (attempt >= ClipboardRetryCount) return null;
                Thread.Sleep(ClipboardRetryDelayMs);
            }
            catch (ThreadStateException)
            {
                return null;
            }
        }
    }

    private static Image? TryLoadPngImage(IDataObject data)
    {
        try
        {
            if (!data.GetDataPresent(PngClipboardFormat)) return null;
            byte[]? bytes = ReadClipboardBytes(data.GetData(PngClipboardFormat));
            if (bytes is null || bytes.Length == 0) return null;

            using var stream = new MemoryStream(bytes, writable: false);
            using Image decoded = Image.FromStream(stream);
            return new Bitmap(decoded);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidOperationException or NotSupportedException or OutOfMemoryException)
        {
            return null;
        }
    }

    private static Image? TryLoadDibImage(IDataObject data)
    {
        try
        {
            object? value = null;
            if (data.GetDataPresent(DataFormats.Dib))
            {
                value = data.GetData(DataFormats.Dib);
            }
            else if (data.GetDataPresent(DibV5ClipboardFormat))
            {
                value = data.GetData(DibV5ClipboardFormat);
            }

            byte[]? bytes = ReadClipboardBytes(value);
            return bytes is null ? null : DecodeDib(bytes);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or InvalidOperationException or NotSupportedException or OutOfMemoryException)
        {
            return null;
        }
    }

    private static Bitmap? DecodeDib(byte[] dib)
    {
        if (dib.Length < BitmapInfoHeaderSize) return null;
        int headerSize = BitConverter.ToInt32(dib, 0);
        if (headerSize < BitmapInfoHeaderSize || headerSize > dib.Length) return null;

        int width = BitConverter.ToInt32(dib, 4);
        int rawHeight = BitConverter.ToInt32(dib, 8);
        short bitCount = BitConverter.ToInt16(dib, 14);
        int compression = BitConverter.ToInt32(dib, 16);
        int colorsUsed = BitConverter.ToInt32(dib, 32);
        if (width <= 0 || rawHeight == 0 || rawHeight == int.MinValue) return null;
        if (bitCount is not (1 or 4 or 8 or 16 or 24 or 32)) return null;
        if (compression is not (0 or 3 or 6)) return null;

        int maskBytes = compression switch
        {
            3 when headerSize == BitmapInfoHeaderSize => 12,
            6 when headerSize == BitmapInfoHeaderSize => 16,
            _ => 0,
        };
        int paletteEntries = bitCount <= 8
            ? (colorsUsed > 0 ? Math.Min(colorsUsed, 1 << bitCount) : 1 << bitCount)
            : 0;
        int pixelOffset = BitmapFileHeaderSize + headerSize + maskBytes + paletteEntries * 4;
        if (pixelOffset > BitmapFileHeaderSize + dib.Length) return null;

        var file = new byte[BitmapFileHeaderSize + dib.Length];
        file[0] = (byte)'B';
        file[1] = (byte)'M';
        WriteInt32(file, 2, file.Length);
        WriteInt32(file, 10, pixelOffset);
        Buffer.BlockCopy(dib, 0, file, BitmapFileHeaderSize, dib.Length);

        try
        {
            using var stream = new MemoryStream(file, writable: false);
            using Image image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or IOException or InvalidOperationException or NotSupportedException or OutOfMemoryException)
        {
            return null;
        }
    }

    private static byte[]? ReadClipboardBytes(object? value)
    {
        if (value is byte[] bytes) return bytes;
        if (value is not Stream stream) return null;

        using (stream)
        {
            if (stream.CanSeek) stream.Position = 0;
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }

    private static void WriteInt32(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }

    private static bool ClipboardHasRichFormatting()
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                IDataObject? data = Clipboard.GetDataObject();
                return data is not null &&
                       (data.GetDataPresent(DataFormats.Rtf) || data.GetDataPresent(DataFormats.Html));
            }
            catch (ExternalException)
            {
                if (attempt >= ClipboardRetryCount) return false;
                Thread.Sleep(ClipboardRetryDelayMs);
            }
            catch (ThreadStateException)
            {
                return false;
            }
        }
    }

    private static string? GetClipboardText()
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (ExternalException)
            {
                if (attempt >= ClipboardRetryCount) return null;
                Thread.Sleep(ClipboardRetryDelayMs);
            }
            catch (ThreadStateException)
            {
                return null;
            }
        }
    }

    private static string NormalizeNewlines(string text) =>
        text.Replace("\r\n", "\n").Replace('\r', '\n');

    private void UpdateContextMenu()
    {
        bool hasSelection = _editor.SelectionLength > 0;
        _pasteItem.Visible = true;
        _cutItem.Visible = !_renderMode;
        _copyItem.Enabled = hasSelection;
        _cutItem.Enabled = hasSelection;
        _selectAllItem.Enabled = _editor.TextLength > 0;
        _toggleModeItem.Text = _renderMode ? "&Edit markdown (Ctrl+E)" : "&Render markdown (Ctrl+E)";
        _toggleModeItem.Enabled = _renderMode || _editor.TextLength > 0;
        UpdateAlwaysOnTopItem();
    }

    private static void OpenLink(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttp &&
            uri.Scheme != Uri.UriSchemeHttps &&
            uri.Scheme != Uri.UriSchemeMailto)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ObjectDisposedException)
        {
            // Opening the link is non-critical; ignore shell failures.
        }
    }
}
