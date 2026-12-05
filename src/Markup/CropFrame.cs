using System;
using System.Drawing;
using System.Windows.Forms;

// Which sides of the crop frame a drag moves; all four together means moving the frame.
[Flags]
enum CropEdges
{
    None = 0,
    Left = 1,
    Top = 2,
    Right = 4,
    Bottom = 8,
    Move = Left | Top | Right | Bottom
}

// The crop tool's frame: eight handles on the corners and sides, in image coordinates.
static class CropFrame
{
    public const int MinimumSize = 4;
    const int HandleSize = 8;
    static readonly Color DimColor = Color.FromArgb(110, 0, 0, 0);
    static readonly Color HandleOutline = Color.FromArgb(120, 0, 0, 0);

    // tolerance is how far from a side, in image pixels, still grabs it.
    public static CropEdges HitTest(Rectangle frame, Point point, float tolerance)
    {
        bool inRows = point.Y >= frame.Top - tolerance && point.Y <= frame.Bottom + tolerance;
        bool inColumns = point.X >= frame.Left - tolerance && point.X <= frame.Right + tolerance;
        CropEdges edges = CropEdges.None;
        if (inRows) edges |= Nearer(point.X, frame.Left, frame.Right, tolerance, CropEdges.Left, CropEdges.Right);
        if (inColumns) edges |= Nearer(point.Y, frame.Top, frame.Bottom, tolerance, CropEdges.Top, CropEdges.Bottom);
        if (edges == CropEdges.None && frame.Contains(point)) return CropEdges.Move;
        return edges;
    }

    static CropEdges Nearer(int value, int low, int high, float tolerance, CropEdges lowEdge, CropEdges highEdge)
    {
        float toLow = Math.Abs(value - low);
        float toHigh = Math.Abs(value - high);
        if (toLow <= tolerance && toLow <= toHigh) return lowEdge;
        if (toHigh <= tolerance) return highEdge;
        return CropEdges.None;
    }

    // Moves the chosen sides by offset, keeping the frame inside limit and at least MinimumSize across.
    public static Rectangle Adjust(Rectangle frame, CropEdges edges, Size offset, Rectangle limit)
    {
        if (edges == CropEdges.Move)
        {
            int dx = Clamp(offset.Width, limit.Left - frame.Left, limit.Right - frame.Right);
            int dy = Clamp(offset.Height, limit.Top - frame.Top, limit.Bottom - frame.Bottom);
            return new Rectangle(frame.X + dx, frame.Y + dy, frame.Width, frame.Height);
        }
        int left = frame.Left, top = frame.Top, right = frame.Right, bottom = frame.Bottom;
        if ((edges & CropEdges.Left) != 0) left = Clamp(left + offset.Width, limit.Left, right - MinimumSize);
        if ((edges & CropEdges.Right) != 0) right = Clamp(right + offset.Width, left + MinimumSize, limit.Right);
        if ((edges & CropEdges.Top) != 0) top = Clamp(top + offset.Height, limit.Top, bottom - MinimumSize);
        if ((edges & CropEdges.Bottom) != 0) bottom = Clamp(bottom + offset.Height, top + MinimumSize, limit.Bottom);
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    static int Clamp(int value, int minimum, int maximum)
    {
        return Math.Max(minimum, Math.Min(maximum, value));
    }

    public static Cursor CursorFor(CropEdges edges)
    {
        switch (edges)
        {
            case CropEdges.Left:
            case CropEdges.Right: return Cursors.SizeWE;
            case CropEdges.Top:
            case CropEdges.Bottom: return Cursors.SizeNS;
            case CropEdges.Left | CropEdges.Top:
            case CropEdges.Right | CropEdges.Bottom: return Cursors.SizeNWSE;
            case CropEdges.Right | CropEdges.Top:
            case CropEdges.Left | CropEdges.Bottom: return Cursors.SizeNESW;
            case CropEdges.Move: return Cursors.SizeAll;
            default: return Cursors.Cross;
        }
    }

    // Dims what the crop removes, like the region selector; onePixel keeps lines and handles the same size on screen at any zoom.
    public static void Draw(Graphics graphics, Rectangle shown, Rectangle frame, float onePixel)
    {
        using (var outside = new Region(shown))
        using (var dim = new SolidBrush(DimColor))
        {
            outside.Exclude(frame);
            graphics.FillRegion(dim, outside);
        }
        using (var outline = new Pen(Color.White, onePixel))
            graphics.DrawRectangle(outline, frame);

        float size = DisplayScale.Scale(HandleSize) * onePixel;
        float[] columns = { frame.Left, frame.Left + frame.Width / 2f, frame.Right };
        float[] rows = { frame.Top, frame.Top + frame.Height / 2f, frame.Bottom };
        using (var fill = new SolidBrush(Color.White))
        using (var border = new Pen(HandleOutline, onePixel))
        {
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    if (row == 1 && column == 1) continue;
                    var handle = new RectangleF(columns[column] - size / 2, rows[row] - size / 2, size, size);
                    graphics.FillRectangle(fill, handle);
                    graphics.DrawRectangle(border, handle.X, handle.Y, handle.Width, handle.Height);
                }
        }
    }
}
