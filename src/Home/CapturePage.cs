using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Home → Capture: one big tile per capture action with its shortcut, plus the timer and the save folder. The tray's
// left-click window (TrayDialog) shows the same timer and folder cards.
class CapturePage : StackPanel
{
    static readonly int[] DelayChoices = { 0, 3, 5, 10 };
    const int TileMinimumWidth = 200;
    const int TileHeight = 132;

    public CapturePage(IHomeHost host)
    {
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;

        Controls.Add(TextLabels.Title(Loc.T("home.capture")));
        Controls.Add(TextLabels.Note(Loc.T("home.captureHint")));

        Controls.Add(CreateTiles(host, host.CaptureFromHome));
        Controls.Add(TextLabels.Section(Loc.T("home.options")));
        Controls.Add(CreateDelayCard(host));
        Controls.Add(CreateFolderCard(host));
    }

    static TileGrid CreateTiles(IHomeHost host, Action<CaptureAction> capture)
    {
        var tiles = new TileGrid(TileMinimumWidth, TileHeight) { Margin = new Padding(0, DisplayScale.Scale(8), 0, 0) };
        foreach (CaptureAction action in AppSettings.AllActions)
            tiles.Controls.Add(CreateTile(host, action, capture));
        return tiles;
    }

    public static SettingCard CreateFolderCard(IHomeHost host)
    {
        var folderButton = new ThemedButton { Text = Loc.T("home.openFolder"), Glyph = Glyphs.Folder };
        folderButton.Size = folderButton.GetPreferredSize(Size.Empty);
        folderButton.Click += delegate { host.OpenSaveFolder(); };
        return new SettingCard(Glyphs.Folder, Loc.T("settings.saveFolder"), host.Settings.SaveFolder, folderButton) { IsDescriptionPath = true };
    }

    static CardButton CreateTile(IHomeHost host, CaptureAction action, Action<CaptureAction> capture)
    {
        bool isStop = action == CaptureAction.Record && host.IsRecording;
        string title = Loc.T(isStop ? "action.StopRecording" : "action." + action);
        Hotkey hotkey = host.Settings.GetHotkey(action);
        var tile = new CardButton { AccessibleName = title };
        tile.Activated += delegate { capture(action); };
        tile.PaintContent += (graphics, bounds) =>
        {
            int padding = DisplayScale.Scale(16);
            Color glyphColor = isStop ? Theme.Danger : Theme.Accent;
            Theme.DrawGlyph(graphics, isStop ? Glyphs.Stop : Glyphs.For(action), 20f, new Rectangle(padding, padding, DisplayScale.Scale(28), DisplayScale.Scale(28)), glyphColor);
            int titleTop = padding + DisplayScale.Scale(40);
            TextRenderer.DrawText(graphics, title, Theme.BodyStrong, new Rectangle(padding, titleTop, bounds.Width - 2 * padding, DisplayScale.Scale(22)), Theme.Text,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            Size caps = KeyCaps.Measure(hotkey, Theme.Caption);
            KeyCaps.Draw(graphics, hotkey, Theme.Caption, new Point(padding, bounds.Height - padding - caps.Height), tile.CurrentFill);
        };
        return tile;
    }

    public static SettingCard CreateDelayCard(IHomeHost host)
    {
        AppSettings settings = host.Settings;
        List<int> values = DelayChoices.Concat(new[] { settings.DelaySeconds }).Distinct().OrderBy(seconds => seconds).ToList();
        var delayBox = new ThemedComboBox { Width = DisplayScale.Scale(160) };
        foreach (int seconds in values)
            delayBox.Items.Add(seconds == 0 ? Loc.T("menu.timer.off") : string.Format(Loc.T("menu.timer.seconds"), seconds));
        delayBox.SelectedIndex = values.IndexOf(settings.DelaySeconds);
        delayBox.SelectedIndexChanged += delegate
        {
            AppSettings changed = host.Settings.Clone();
            changed.DelaySeconds = values[delayBox.SelectedIndex];
            host.ApplySettings(changed);
        };
        return new SettingCard(Glyphs.Timer, Loc.T("settings.timer"), Loc.T("home.timerHint"), delayBox);
    }
}
