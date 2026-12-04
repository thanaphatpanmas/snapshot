using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

enum SelectionMode
{
    Region,
    Window
}

// Full-screen overlay over a frozen screenshot: drag an area, or press Space to pick a whole window.
class RegionSelectorForm : Form
{
    const int MinimumSelectionSize = 5;
    const int LoupePixels = 11;
    const int LoupePixelSize = 10;
    const int LoupeCaptionHeight = 26;
    const int LoupeCursorGap = 24;
    const int HintTopMargin = 16;
    const int HintPadding = 10;
    // Room around the selection for the size label below it and the corner handles.
    static readonly Size SelectionRepaintPadding = new Size(DisplayScale.Scale(140), DisplayScale.Scale(56));
    static readonly Color PillColor = Color.FromArgb(200, 24, 24, 24);

    readonly Bitmap screenshot;
    readonly Bitmap dimmedScreenshot;
    readonly Rectangle virtualScreen;
    readonly List<Rectangle> windowBounds;
    readonly bool showMagnifier;
    SelectionMode mode;
    Point cursorPoint;
    Point dragStart;
    bool isDragging;
    Rectangle selection;
    Rectangle hoveredWindow;
    Rectangle loupeBounds;
    string loupeNotice;

    public Rectangle SelectedRegion { get { return selection; } }

    public RegionSelectorForm(Bitmap screenshot, Rectangle virtualScreen, List<Rectangle> windowScreenBounds, SelectionMode initialMode, bool showMagnifier)
    {
        this.screenshot = screenshot;
        this.virtualScreen = virtualScreen;
        this.showMagnifier = showMagnifier;
        mode = initialMode;
        windowBounds = windowScreenBounds
            .Select(bounds => new Rectangle(bounds.X - virtualScreen.X, bounds.Y - virtualScreen.Y, bounds.Width, bounds.Height))
            .ToList();
        dimmedScreenshot = CreateDimmedCopy(screenshot);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = virtualScreen;
        Icon = ThemedForm.AppIcon;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = virtualScreen; // DPI changes can resize the form after it is first shown
        Activate();
        cursorPoint = PointToClient(Cursor.Position);
        if (mode == SelectionMode.Window) UpdateHoveredWindow();
        RefreshLoupe();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) dimmedScreenshot.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Escape:
                DialogResult = DialogResult.Cancel;
                break;
            case Keys.Space:
                ToggleMode();
                break;
            case Keys.C:
                CopyColorUnderCursor();
                break;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        if (mode == SelectionMode.Window)
        {
            if (hoveredWindow.IsEmpty) return;
            selection = Rectangle.Intersect(hoveredWindow, ClientRectangle);
            DialogResult = DialogResult.OK;
            return;
        }
        dragStart = e.Location;
        isDragging = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        cursorPoint = e.Location;
        loupeNotice = null;

        Rectangle previousHighlight = CurrentHighlight();
        if (mode == SelectionMode.Window) UpdateHoveredWindow();
        else if (isDragging) UpdateSelection(e.Location);

        Rectangle dirtyArea = Rectangle.Union(previousHighlight, CurrentHighlight());
        dirtyArea.Inflate(SelectionRepaintPadding);
        Invalidate(dirtyArea);
        RefreshLoupe();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!isDragging) return;
        isDragging = false;
        bool isBigEnough = selection.Width >= MinimumSelectionSize && selection.Height >= MinimumSelectionSize;
        DialogResult = isBigEnough ? DialogResult.OK : DialogResult.Cancel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.DrawImage(dimmedScreenshot, ClientRectangle);

        Rectangle highlight = CurrentHighlight();
        if (highlight.Width > 0 && highlight.Height > 0)
        {
            graphics.DrawImage(screenshot, highlight, highlight, GraphicsUnit.Pixel);
            DrawOutline(graphics, highlight);
            DrawSizeLabel(graphics, highlight);
        }
        if (!loupeBounds.IsEmpty) DrawLoupe(graphics);
        DrawHint(graphics);
    }

    Rectangle CurrentHighlight()
    {
        return mode == SelectionMode.Window ? hoveredWindow : selection;
    }

    void ToggleMode()
    {
        mode = mode == SelectionMode.Region ? SelectionMode.Window : SelectionMode.Region;
        isDragging = false;
        selection = Rectangle.Empty;
        hoveredWindow = Rectangle.Empty;
        if (mode == SelectionMode.Window) UpdateHoveredWindow();
        RefreshLoupe();
        Invalidate();
    }

    void UpdateHoveredWindow()
    {
        hoveredWindow = windowBounds.FirstOrDefault(bounds => bounds.Contains(cursorPoint));
    }

    void UpdateSelection(Point current)
    {
        Rectangle dragged = Rectangle.FromLTRB(
            Math.Min(dragStart.X, current.X), Math.Min(dragStart.Y, current.Y),
            Math.Max(dragStart.X, current.X), Math.Max(dragStart.Y, current.Y));
        selection = Rectangle.Intersect(dragged, ClientRectangle);
    }

    void CopyColorUnderCursor()
    {
        if (!showMagnifier || mode != SelectionMode.Region) return;
        string hex = ColorToHex(PixelAt(cursorPoint));
        ClipboardHelper.SetText(hex);
        loupeNotice = string.Format(Loc.T("selector.colorCopied"), hex);
        Invalidate(loupeBounds);
    }

    Color PixelAt(Point point)
    {
        int x = Math.Max(0, Math.Min(screenshot.Width - 1, point.X));
        int y = Math.Max(0, Math.Min(screenshot.Height - 1, point.Y));
        return screenshot.GetPixel(x, y);
    }

    static string ColorToHex(Color color)
    {
        return string.Format("#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
    }

    void RefreshLoupe()
    {
        Rectangle previous = loupeBounds;
        loupeBounds = showMagnifier && mode == SelectionMode.Region ? ComputeLoupeBounds() : Rectangle.Empty;
        if (!previous.IsEmpty) Invalidate(previous);
        if (!loupeBounds.IsEmpty) Invalidate(loupeBounds);
    }

    Rectangle ComputeLoupeBounds()
    {
        int pixelSize = DisplayScale.Scale(LoupePixelSize);
        int size = pixelSize * LoupePixels;
        int height = size + DisplayScale.Scale(LoupeCaptionHeight);
        int gap = DisplayScale.Scale(LoupeCursorGap);

        int x = cursorPoint.X + gap;
        int y = cursorPoint.Y + gap;
        if (x + size > ClientSize.Width) x = cursorPoint.X - gap - size;
        if (y + height > ClientSize.Height) y = cursorPoint.Y - gap - height;
        return new Rectangle(x, y, size, height);
    }

    void DrawOutline(Graphics graphics, Rectangle bounds)
    {
        bool isWindow = mode == SelectionMode.Window;
        using (var outline = new Pen(isWindow ? Theme.Accent : Color.White, isWindow ? DisplayScale.Scale(3) : 1))
            graphics.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        if (isWindow) return;
        // Small corner handles make the selection read as a frame, as in the Windows and macOS tools.
        int handle = DisplayScale.Scale(6);
        using (var brush = new SolidBrush(Color.White))
            foreach (Point corner in new[] { new Point(bounds.Left, bounds.Top), new Point(bounds.Right, bounds.Top), new Point(bounds.Left, bounds.Bottom), new Point(bounds.Right, bounds.Bottom) })
                graphics.FillRectangle(brush, corner.X - handle / 2, corner.Y - handle / 2, handle, handle);
    }

    void DrawSizeLabel(Graphics graphics, Rectangle bounds)
    {
        string text = bounds.Width + " × " + bounds.Height;
        Size textSize = TextRenderer.MeasureText(text, Theme.Caption);
        int gap = DisplayScale.Scale(8);
        var labelSize = new Size(textSize.Width + DisplayScale.Scale(12), textSize.Height + DisplayScale.Scale(6));
        int labelTop = bounds.Bottom + gap;
        if (labelTop + labelSize.Height > ClientSize.Height) labelTop = bounds.Top - gap - labelSize.Height;
        if (labelTop < 0) labelTop = bounds.Top + gap;
        var labelBounds = new Rectangle(bounds.Left, labelTop, labelSize.Width, labelSize.Height);
        DrawPill(graphics, labelBounds, text, Theme.Caption);
    }

    void DrawLoupe(Graphics graphics)
    {
        int half = LoupePixels / 2;
        var squareBounds = new Rectangle(loupeBounds.X, loupeBounds.Y, loupeBounds.Width, loupeBounds.Width);
        var sourceBounds = new Rectangle(cursorPoint.X - half, cursorPoint.Y - half, LoupePixels, LoupePixels);

        float radius = DisplayScale.Scale(8);
        Theme.FillRounded(graphics, loupeBounds, radius, Color.FromArgb(24, 24, 24), Color.Transparent);
        GraphicsState state = graphics.Save();
        using (GraphicsPath clip = Theme.RoundedRectangle(squareBounds, radius))
            graphics.SetClip(clip);
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.DrawImage(screenshot, squareBounds, sourceBounds, GraphicsUnit.Pixel);
        graphics.Restore(state);

        int cellSize = squareBounds.Width / LoupePixels;
        using (var cellOutline = new Pen(Color.White))
            graphics.DrawRectangle(cellOutline, squareBounds.X + half * cellSize, squareBounds.Y + half * cellSize, cellSize, cellSize);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var frame = new Pen(Color.White, DisplayScale.Scale(2)))
        using (GraphicsPath outline = Theme.RoundedRectangle(new RectangleF(loupeBounds.X + 1, loupeBounds.Y + 1, loupeBounds.Width - 2, loupeBounds.Height - 2), radius))
            graphics.DrawPath(frame, outline);
        graphics.SmoothingMode = SmoothingMode.None;

        Color color = PixelAt(cursorPoint);
        string caption = loupeNotice ?? string.Format("{0}  {1},{2},{3}", ColorToHex(color), color.R, color.G, color.B);
        var captionBounds = new Rectangle(loupeBounds.X, squareBounds.Bottom, loupeBounds.Width, loupeBounds.Bottom - squareBounds.Bottom);
        TextRenderer.DrawText(graphics, caption, Theme.Caption, captionBounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    void DrawHint(Graphics graphics)
    {
        string hint = Loc.T(mode == SelectionMode.Region ? "selector.hint.region" : "selector.hint.window");
        if (showMagnifier && mode == SelectionMode.Region) hint += "  ·  " + Loc.T("selector.hint.copyColor");
        Rectangle primary = Screen.PrimaryScreen.Bounds;
        Size textSize = TextRenderer.MeasureText(hint, Theme.Body);
        int padding = DisplayScale.Scale(HintPadding);
        int centerX = primary.X - virtualScreen.X + primary.Width / 2;
        var hintBounds = new Rectangle(centerX - textSize.Width / 2 - 2 * padding, primary.Y - virtualScreen.Y + DisplayScale.Scale(HintTopMargin),
            textSize.Width + 4 * padding, textSize.Height + 2 * padding);
        DrawPill(graphics, hintBounds, hint, Theme.Body);
    }

    static void DrawPill(Graphics graphics, Rectangle bounds, string text, Font font)
    {
        Theme.FillRounded(graphics, bounds, bounds.Height / 2f, PillColor, Color.FromArgb(60, 255, 255, 255));
        TextRenderer.DrawText(graphics, text, font, bounds, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }

    static Bitmap CreateDimmedCopy(Bitmap source)
    {
        var dimmed = new Bitmap(source);
        using (Graphics graphics = Graphics.FromImage(dimmed))
        using (var overlay = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
            graphics.FillRectangle(overlay, 0, 0, dimmed.Width, dimmed.Height);
        return dimmed;
    }
}
