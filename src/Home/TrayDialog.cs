using System;
using System.Drawing;
using System.Windows.Forms;

// The tray icon's left click with Settings → "When the icon is clicked" → window (the default): a row per capture with its
// shortcut, then the timer and the save folder of Home → Capture, in a window centred on the display with the pointer, the
// same size as Display Control's and Script Tray's (440 × 520). Choosing a capture closes it first, so it is not in the
// picture; the close button or Esc closes it too.
class TrayDialog : ThemedForm
{
    const int EdgeMargin = 16;
    const int ControlHeight = 32;
    const int DialogWidth = 440;
    const int DialogHeight = 520;
    const int RowHeight = 44;
    const int RowGap = 4;

    readonly IHomeHost host;
    readonly Action<CaptureAction> capture;

    public TrayDialog(IHomeHost host, Action<CaptureAction> capture)
    {
        this.host = host;
        this.capture = capture;
        Text = AppInfo.Name;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        KeyPreview = true;
        ClientSize = new Size(DisplayScale.Scale(DialogWidth), DisplayScale.Scale(DialogHeight));
        Padding = new Padding(DisplayScale.Scale(EdgeMargin));

        var body = new StackPanel { Dock = DockStyle.Fill }; // scrolls if the text is larger than these sizes allow
        foreach (CaptureAction action in AppSettings.AllActions)
            body.Controls.Add(CreateRow(action));
        Control delay = CapturePage.CreateDelayCard(host);
        delay.Margin = new Padding(0, DisplayScale.Scale(8), 0, 0);
        body.Controls.Add(delay);
        Control folder = CapturePage.CreateFolderCard(host);
        folder.Margin = new Padding(0, DisplayScale.Scale(RowGap), 0, 0);
        body.Controls.Add(folder);
        Controls.Add(body);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = DisplayScale.Scale(8) });
        Controls.Add(CreateHeader());

        StartPosition = FormStartPosition.Manual;
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
    }

    // Glyph, name and shortcut in one row; Record turns into Stop while a recording runs, as on Home → Capture.
    CardButton CreateRow(CaptureAction action)
    {
        bool isStop = action == CaptureAction.Record && host.IsRecording;
        string title = Loc.T(isStop ? "action.StopRecording" : "action." + action);
        Hotkey hotkey = host.Settings.GetHotkey(action);
        var row = new CardButton { AccessibleName = title, Height = DisplayScale.Scale(RowHeight), Margin = new Padding(0, 0, 0, DisplayScale.Scale(RowGap)) };
        row.Activated += delegate
        {
            capture(action); // waits for the window to be gone
            BeginInvoke(new Action(Close)); // after the row's click has been handled
        };
        row.PaintContent += (graphics, bounds) =>
        {
            int padding = DisplayScale.Scale(12);
            Theme.DrawGlyph(graphics, isStop ? Glyphs.Stop : Glyphs.For(action), 14f, new Rectangle(padding, 0, DisplayScale.Scale(24), bounds.Height), isStop ? Theme.Danger : Theme.Accent);
            Size caps = KeyCaps.Measure(hotkey, Theme.Caption);
            int textLeft = padding + DisplayScale.Scale(36);
            TextRenderer.DrawText(graphics, title, Theme.Body, new Rectangle(textLeft, 0, bounds.Width - textLeft - caps.Width - 2 * padding, bounds.Height), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            KeyCaps.Draw(graphics, hotkey, Theme.Caption, new Point(bounds.Width - padding - caps.Width, (bounds.Height - caps.Height) / 2), row.CurrentFill);
        };
        return row;
    }

    // As in Script Tray's picker: the title on the left and the close button on the right, in one row.
    Control CreateHeader()
    {
        int controlHeight = DisplayScale.Scale(ControlHeight);
        int gapBelow = DisplayScale.Scale(4);
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = controlHeight + gapBelow,
            Padding = new Padding(0, 0, 0, gapBelow)
        };
        var closeButton = new ThemedButton
        {
            Glyph = Glyphs.Close,
            Look = ButtonLook.Subtle,
            IsIconOnly = true,
            AccessibleName = Loc.T("tray.close"),
            Size = new Size(controlHeight, controlHeight),
            Dock = DockStyle.Right
        };
        closeButton.Click += delegate { Close(); };
        var title = new Label
        {
            Text = AppInfo.Name,
            Dock = DockStyle.Fill,
            Font = Theme.Subtitle,
            ForeColor = Theme.Text,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        header.Controls.Add(title);
        header.Controls.Add(closeButton);
        return header;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode != Keys.Escape) return;
        e.Handled = true;
        e.SuppressKeyPress = true;
        Close();
    }

    // A thin outline, since the window has no frame (Windows 11 adds its own rounded border and shadow on top).
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(Theme.ControlBorder))
            e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }
}
