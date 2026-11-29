using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Home → Recent: the app's own list of its last captures (at most RecentCaptures.MaxEntries), with previews decoded in the background.
class RecentPage : StackPanel
{
    const int TileMinimumWidth = 200;
    const int TileHeight = 168;
    const int PreviewHeight = 112;

    readonly IHomeHost host;
    readonly CancellationTokenSource loading = new CancellationTokenSource();
    readonly Dictionary<string, Bitmap> previews = new Dictionary<string, Bitmap>();
    readonly Dictionary<string, CardButton> tiles = new Dictionary<string, CardButton>();

    public RecentPage(IHomeHost host)
    {
        this.host = host;
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 1100;

        Controls.Add(TextLabels.Title(Loc.T("home.recent")));
        List<string> paths = RecentCaptures.Load().FindAll(File.Exists);
        if (paths.Count == 0)
        {
            Controls.Add(TextLabels.Note(string.Format(Loc.T("home.recentEmpty"), host.Settings.GetHotkey(CaptureAction.Region))));
            return;
        }
        Controls.Add(TextLabels.Note(string.Format(Loc.T("home.recentHint"), RecentCaptures.MaxEntries)));

        var grid = new TileGrid(TileMinimumWidth, TileHeight) { Margin = new Padding(0, DisplayScale.Scale(8), 0, 0) };
        foreach (string path in paths)
        {
            CardButton tile = CreateTile(path);
            tiles[path] = tile;
            grid.Controls.Add(tile);
        }
        Controls.Add(grid);
        LoadPreviewsInBackground(paths, SynchronizationContext.Current);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            loading.Cancel();
            foreach (Bitmap preview in previews.Values) preview.Dispose();
            previews.Clear();
        }
        base.Dispose(disposing);
    }

    CardButton CreateTile(string path)
    {
        var tile = new CardButton { AccessibleName = Path.GetFileName(path) };
        string details = Path.GetExtension(path).TrimStart('.').ToUpperInvariant() + "  ·  " + SafeLastWrite(path);
        tile.Activated += delegate { CaptureFileActions.OpenDefault(path, host.Settings); };
        tile.MouseUp += (sender, e) => { if (e.Button == MouseButtons.Right) ShowMenu(tile, path, e.Location); };
        tile.PaintContent += (graphics, bounds) => PaintTile(graphics, bounds, path, details);
        return tile;
    }

    void PaintTile(Graphics graphics, Rectangle bounds, string path, string details)
    {
        int padding = DisplayScale.Scale(8);
        var previewBounds = new Rectangle(padding, padding, bounds.Width - 2 * padding, DisplayScale.Scale(PreviewHeight));
        Theme.FillRounded(graphics, previewBounds, DisplayScale.Scale(4), Theme.Background, Color.Transparent);

        Bitmap preview;
        if (previews.TryGetValue(path, out preview))
        {
            float scale = Math.Min((float)previewBounds.Width / preview.Width, (float)previewBounds.Height / preview.Height);
            var size = new Size((int)(preview.Width * scale), (int)(preview.Height * scale));
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(preview, new Rectangle(previewBounds.X + (previewBounds.Width - size.Width) / 2, previewBounds.Y + (previewBounds.Height - size.Height) / 2, size.Width, size.Height));
        }
        else
        {
            Theme.DrawGlyph(graphics, CaptureFileActions.IsRecording(path) ? Glyphs.Video : Glyphs.Picture, 20f, previewBounds, Theme.SecondaryText);
        }

        int textTop = previewBounds.Bottom + DisplayScale.Scale(6);
        int textWidth = bounds.Width - 2 * padding;
        TextRenderer.DrawText(graphics, Path.GetFileName(path), Theme.Caption, new Rectangle(padding, textTop, textWidth, DisplayScale.Scale(18)), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(graphics, details, Theme.Caption, new Rectangle(padding, textTop + DisplayScale.Scale(18), textWidth, DisplayScale.Scale(18)), Theme.SecondaryText,
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    static string SafeLastWrite(string path)
    {
        try { return File.GetLastWriteTime(path).ToString("g"); }
        catch (IOException) { return string.Empty; }
    }

    void ShowMenu(Control tile, string path, Point location)
    {
        ContextMenuStrip menu = CaptureFileActions.BuildMenu(path, host.Settings, delegate { });
        menu.Closed += delegate { BeginInvoke(new Action(menu.Dispose)); };
        menu.Show(tile, location);
    }

    // Decodes one preview at a time off the UI thread; each is shown as soon as it is ready.
    void LoadPreviewsInBackground(List<string> paths, SynchronizationContext uiContext)
    {
        CancellationToken token = loading.Token;
        int maxWidth = DisplayScale.Scale(TileMinimumWidth * 2);
        int maxHeight = DisplayScale.Scale(PreviewHeight * 2);
        Task.Factory.StartNew(() =>
        {
            foreach (string path in paths)
            {
                if (token.IsCancellationRequested) return;
                if (Path.GetExtension(path).Equals(".mp4", StringComparison.OrdinalIgnoreCase)) continue;
                Bitmap preview = TryDecodePreview(path, maxWidth, maxHeight);
                if (preview == null) continue;
                string loadedPath = path;
                uiContext.Post(delegate
                {
                    if (token.IsCancellationRequested) { preview.Dispose(); return; }
                    previews[loadedPath] = preview;
                    tiles[loadedPath].Invalidate();
                }, null);
            }
        }, token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    static Bitmap TryDecodePreview(string path, int maxWidth, int maxHeight)
    {
        try
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (Image image = Image.FromStream(stream, false, false))
            {
                float scale = Math.Min(1f, Math.Min((float)maxWidth / image.Width, (float)maxHeight / image.Height));
                var preview = new Bitmap(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
                using (Graphics graphics = Graphics.FromImage(preview))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.DrawImage(image, 0, 0, preview.Width, preview.Height);
                }
                return preview;
            }
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (ArgumentException) { return null; } // not a readable image
        catch (OutOfMemoryException) { return null; } // GDI+ reports some corrupt files this way
    }
}
