using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

enum MarkupTool
{
    Pen,
    Arrow,
    Rectangle,
    Ellipse,
    Text,
    Blur,
    Crop
}

// Shows the image scaled to fit and records annotations in image coordinates.
class MarkupCanvas : Control
{
    readonly Bitmap source;
    readonly List<Annotation> annotations = new List<Annotation>();
    Annotation inProgress;
    Point dragStart;
    float zoom = 1f;
    Point origin;
    MarkupTool tool;
    CropEdges cropDragEdges;
    Rectangle cropDragFrame;
    bool isCropDragging;

    // The crop tool shows the whole picture so the frame can grow again; the other tools show the cropped area.
    public MarkupTool Tool
    {
        get { return tool; }
        set
        {
            tool = value;
            Cursor = Cursors.Cross;
            UpdateLayout();
            Invalidate();
        }
    }
    public Color StrokeColor { get; set; }
    public float StrokeWidth { get; set; }
    public Func<string> RequestText { get; set; }
    public event EventHandler Changed;

    public bool HasAnnotations { get { return annotations.Count > 0; } }

    public MarkupCanvas(Bitmap source)
    {
        this.source = source;
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(45, 45, 45);
        Cursor = Cursors.Cross;
        StrokeColor = Color.Red;
        StrokeWidth = 4f;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) source.Dispose();
        base.Dispose(disposing);
    }

    public void Undo()
    {
        if (annotations.Count == 0) return;
        annotations.RemoveAt(annotations.Count - 1);
        UpdateLayout();
        Invalidate();
        RaiseChanged();
    }

    // The saved picture is the original pixels plus every annotation, never the scaled preview.
    public Bitmap RenderResult()
    {
        Rectangle crop = CurrentCrop();
        var result = new Bitmap(crop.Width, crop.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(result))
        {
            graphics.TranslateTransform(-crop.X, -crop.Y);
            graphics.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
            DrawAnnotations(graphics);
        }
        return result;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateLayout();
    }

    // Annotations stay in full-image coordinates; a crop only changes which part is shown and saved.
    Rectangle CurrentCrop()
    {
        for (int i = annotations.Count - 1; i >= 0; i--)
        {
            var crop = annotations[i] as CropAnnotation;
            if (crop != null) return crop.Bounds;
        }
        return new Rectangle(Point.Empty, source.Size);
    }

    Rectangle ShownArea()
    {
        return Tool == MarkupTool.Crop ? new Rectangle(Point.Empty, source.Size) : CurrentCrop();
    }

    void UpdateLayout()
    {
        Size shown = ShownArea().Size;
        // Room for the crop handles that sit on the picture's edges.
        int margin = Tool == MarkupTool.Crop ? DisplayScale.Scale(12) : 0;
        zoom = Math.Min(1f, Math.Min((ClientSize.Width - 2 * margin) / (float)shown.Width, (ClientSize.Height - 2 * margin) / (float)shown.Height));
        if (zoom <= 0) zoom = 1f;
        origin = new Point((int)((ClientSize.Width - shown.Width * zoom) / 2), (int)((ClientSize.Height - shown.Height * zoom) / 2));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        Rectangle shown = ShownArea();
        graphics.TranslateTransform(origin.X, origin.Y);
        graphics.ScaleTransform(zoom, zoom);
        graphics.TranslateTransform(-shown.X, -shown.Y);
        graphics.SetClip(shown);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height));
        DrawAnnotations(graphics);
        if (inProgress != null) DrawWithQuality(graphics, inProgress);
        graphics.ResetClip();
        if (Tool == MarkupTool.Crop) CropFrame.Draw(graphics, shown, isCropDragging ? cropDragFrame : CurrentCrop(), 1f / zoom);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        dragStart = ToImagePoint(e.Location);
        if (Tool == MarkupTool.Crop)
        {
            cropDragEdges = CropFrame.HitTest(CurrentCrop(), dragStart, HandleTolerance());
            cropDragFrame = CurrentCrop();
            isCropDragging = true;
            Capture = true;
            return;
        }
        if (Tool == MarkupTool.Text)
        {
            AddText(dragStart);
            return;
        }
        inProgress = CreateAnnotation(dragStart);
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (isCropDragging)
        {
            cropDragFrame = DraggedCropFrame(ToImagePoint(e.Location));
            Invalidate();
            return;
        }
        if (Tool == MarkupTool.Crop) Cursor = CropFrame.CursorFor(CropFrame.HitTest(CurrentCrop(), ToImagePoint(e.Location), HandleTolerance()));
        if (inProgress == null) return;
        inProgress.Drag(dragStart, ToImagePoint(e.Location));
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (isCropDragging)
        {
            FinishCropDrag(DraggedCropFrame(ToImagePoint(e.Location)));
            return;
        }
        if (inProgress == null) return;
        annotations.Add(inProgress);
        inProgress = null;
        Capture = false;
        Invalidate();
        RaiseChanged();
    }

    // Each finished adjustment of the frame is one undo step.
    void FinishCropDrag(Rectangle frame)
    {
        isCropDragging = false;
        Capture = false;
        Invalidate();
        if (frame.Width < CropFrame.MinimumSize || frame.Height < CropFrame.MinimumSize || frame == CurrentCrop()) return;
        annotations.Add(new CropAnnotation(frame));
        RaiseChanged();
    }

    // A press on a handle or inside the frame adjusts it; a press elsewhere draws a new frame.
    Rectangle DraggedCropFrame(Point current)
    {
        var whole = new Rectangle(Point.Empty, source.Size);
        Rectangle start = CurrentCrop();
        if (cropDragEdges == CropEdges.None)
            return Rectangle.Intersect(Rectangle.FromLTRB(Math.Min(dragStart.X, current.X), Math.Min(dragStart.Y, current.Y), Math.Max(dragStart.X, current.X), Math.Max(dragStart.Y, current.Y)), whole);
        return CropFrame.Adjust(start, cropDragEdges, new Size(current.X - dragStart.X, current.Y - dragStart.Y), whole);
    }

    float HandleTolerance()
    {
        return DisplayScale.Scale(8) / zoom;
    }

    Point ToImagePoint(Point clientPoint)
    {
        Point shownOrigin = ShownArea().Location;
        return new Point((int)Math.Round((clientPoint.X - origin.X) / zoom) + shownOrigin.X, (int)Math.Round((clientPoint.Y - origin.Y) / zoom) + shownOrigin.Y);
    }

    Annotation CreateAnnotation(Point start)
    {
        switch (Tool)
        {
            case MarkupTool.Arrow: return new ArrowAnnotation(StrokeColor, StrokeWidth);
            case MarkupTool.Rectangle: return new RectangleAnnotation(StrokeColor, StrokeWidth);
            case MarkupTool.Ellipse: return new EllipseAnnotation(StrokeColor, StrokeWidth);
            case MarkupTool.Blur: return new PixelateAnnotation();
            default: return new PenAnnotation(StrokeColor, StrokeWidth, start);
        }
    }

    void AddText(Point location)
    {
        string text = RequestText == null ? null : RequestText();
        if (string.IsNullOrWhiteSpace(text)) return;
        annotations.Add(new TextAnnotation(StrokeColor, StrokeWidth, location, text));
        Invalidate();
        RaiseChanged();
    }

    void DrawAnnotations(Graphics graphics)
    {
        foreach (Annotation annotation in annotations)
            DrawWithQuality(graphics, annotation);
    }

    void DrawWithQuality(Graphics graphics, Annotation annotation)
    {
        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        annotation.Draw(graphics, source);
        graphics.Restore(state);
    }

    void RaiseChanged()
    {
        EventHandler handler = Changed;
        if (handler != null) handler(this, EventArgs.Empty);
    }
}
