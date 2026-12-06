using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

class ThumbnailForm : NonActivatingPopupForm
{
    const int MaxWidth = 240;
    const int MaxHeight = 160;
    const int ContentPadding = 4;
    const int CornerRadius = 8;
    const int AnimationIntervalMilliseconds = 15;
    const double AnimationEasing = 0.3;

    readonly string filePath;
    readonly bool isRecording;
    readonly AppSettings settings;
    readonly Bitmap thumbnail;
    readonly Timer dismissTimer;
    readonly Timer animationTimer = new Timer { Interval = AnimationIntervalMilliseconds };
    readonly int padding;
    ContextMenuStrip contextMenu;
    Point targetLocation;
    Point mouseDownPoint;
    bool isLeftButtonDown;
    bool isMenuOpen;

    public ThumbnailForm(string filePath, Bitmap image, bool isRecording, AppSettings settings)
    {
        this.filePath = filePath;
        this.isRecording = isRecording;
        this.settings = settings;
        float dpiScale = DisplayScale.Factor;
        padding = DisplayScale.Scale(ContentPadding);
        thumbnail = CreateThumbnail(image, MaxWidth * dpiScale, MaxHeight * dpiScale);

        AllowTransparency = true; // layered from the start so it can be hidden mid-drag without recreating the window
        BackColor = Theme.Card;
        Cursor = Theme.HandCursor;
        ClientSize = new Size(thumbnail.Width + 2 * padding, thumbnail.Height + 2 * padding);

        int dismissAfterSeconds = isRecording ? AppSettings.DefaultThumbnailSeconds : settings.ThumbnailSeconds;
        if (dismissAfterSeconds > 0)
        {
            dismissTimer = new Timer { Interval = dismissAfterSeconds * 1000 };
            dismissTimer.Tick += delegate { Close(); };
        }
        animationTimer.Tick += delegate { StepAnimation(); };
        MouseEnter += delegate { SetDismissTimerEnabled(false); };
        MouseLeave += delegate { if (!isMenuOpen) SetDismissTimerEnabled(true); };
    }

    // Slides toward the target each tick, so new thumbnails glide in and older ones shift over smoothly.
    public void MoveTo(Point target)
    {
        targetLocation = target;
        animationTimer.Start();
    }

    public void StartOffscreenRight()
    {
        Location = new Point(Screen.PrimaryScreen.WorkingArea.Right, targetLocation.Y);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        SetDismissTimerEnabled(true);
    }

    void SetDismissTimerEnabled(bool enabled)
    {
        if (dismissTimer != null) dismissTimer.Enabled = enabled;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            thumbnail.Dispose();
            if (dismissTimer != null) dismissTimer.Dispose();
            animationTimer.Dispose();
            if (contextMenu != null) contextMenu.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var imageBounds = new RectangleF(padding, padding, thumbnail.Width, thumbnail.Height);
        using (GraphicsPath clip = Theme.RoundedRectangle(imageBounds, DisplayScale.Scale(CornerRadius - ContentPadding)))
        using (var texture = new TextureBrush(thumbnail))
        {
            texture.TranslateTransform(padding, padding);
            graphics.FillPath(texture, clip);
        }
        using (var border = new Pen(Theme.ControlBorder))
            graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        if (isRecording) DrawRecordingBadge(graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        isLeftButtonDown = true;
        mouseDownPoint = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!isLeftButtonDown) return;

        Size dragSize = SystemInformation.DragSize;
        if (Math.Abs(e.X - mouseDownPoint.X) < dragSize.Width && Math.Abs(e.Y - mouseDownPoint.Y) < dragSize.Height) return;

        isLeftButtonDown = false;
        SetDismissTimerEnabled(false);
        if (DragThumbnailOut() == DragDropEffects.None)
        {
            Opacity = 1;
            SetDismissTimerEnabled(true);
            return;
        }
        Close();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !isLeftButtonDown) return;
        isLeftButtonDown = false;
        CaptureFileActions.OpenDefault(filePath, settings);
        Close();
    }

    void StepAnimation()
    {
        int deltaX = targetLocation.X - Left;
        int deltaY = targetLocation.Y - Top;
        if (Math.Abs(deltaX) <= 1 && Math.Abs(deltaY) <= 1)
        {
            Location = targetLocation;
            animationTimer.Stop();
            return;
        }
        Location = new Point(Left + EasedStep(deltaX), Top + EasedStep(deltaY));
    }

    static int EasedStep(int distance)
    {
        return Math.Sign(distance) * (int)Math.Ceiling(Math.Abs(distance) * AnimationEasing);
    }

    // Windows draws no image for plain file drags, so a click-through ghost follows the cursor like on macOS.
    DragDropEffects DragThumbnailOut()
    {
        Point imageOrigin = new Point(Left + padding, Top + padding);
        Point grabOffset = new Point(Cursor.Position.X - imageOrigin.X, Cursor.Position.Y - imageOrigin.Y);
        using (var ghost = new DragGhostForm(thumbnail, imageOrigin))
        {
            GiveFeedbackEventHandler followCursor = delegate
            {
                ghost.Location = new Point(Cursor.Position.X - grabOffset.X, Cursor.Position.Y - grabOffset.Y);
            };
            GiveFeedback += followCursor;
            ghost.Show();
            Opacity = 0;
            try
            {
                return DoDragDrop(CaptureFileActions.CreateDragData(filePath), DragDropEffects.Copy);
            }
            finally
            {
                GiveFeedback -= followCursor;
            }
        }
    }

    void ShowContextMenu(Point location)
    {
        SetDismissTimerEnabled(false);
        isMenuOpen = true;
        if (contextMenu != null) contextMenu.Dispose();

        contextMenu = CaptureFileActions.BuildMenu(filePath, settings, CloseAfterMenu);
        ThemedMenu.AddItem(contextMenu.Items, Loc.T("thumb.dismiss"), Glyphs.Close, delegate { CloseAfterMenu(); });
        contextMenu.Closed += delegate
        {
            isMenuOpen = false;
            if (!IsDisposed && !ClientRectangle.Contains(PointToClient(Cursor.Position))) SetDismissTimerEnabled(true);
        };
        contextMenu.Show(this, location);
    }

    // Closing straight from a menu click would dispose the menu that is still running the handler.
    void CloseAfterMenu()
    {
        BeginInvoke(new Action(Close));
    }

    void DrawRecordingBadge(Graphics graphics)
    {
        string label = Path.GetExtension(filePath).TrimStart('.').ToUpperInvariant();
        using (var font = Theme.PointFont("Segoe UI Semibold", 7.5f))
        {
            Size textSize = TextRenderer.MeasureText(label, font);
            int inset = DisplayScale.Scale(6);
            var badgeBounds = new Rectangle(padding + inset, Height - padding - textSize.Height - inset, textSize.Width + DisplayScale.Scale(10), textSize.Height + 2);
            Theme.FillRounded(graphics, badgeBounds, badgeBounds.Height / 2f, Color.FromArgb(220, 196, 43, 28), Color.Transparent);
            TextRenderer.DrawText(graphics, label, font, badgeBounds, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    static Bitmap CreateThumbnail(Bitmap image, float maxWidth, float maxHeight)
    {
        float scale = Math.Min(1f, Math.Min(maxWidth / image.Width, maxHeight / image.Height));
        var thumbnail = new Bitmap(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
        using (Graphics graphics = Graphics.FromImage(thumbnail))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image, new Rectangle(0, 0, thumbnail.Width, thumbnail.Height));
        }
        return thumbnail;
    }
}
