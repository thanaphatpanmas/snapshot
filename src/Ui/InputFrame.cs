using System;
using System.Drawing;
using System.Windows.Forms;

// Windows 11 text-field frame around a borderless TextBox (or subclass): rounded box with an accent underline while focused.
class InputFrame : Panel
{
    const int CornerRadius = 4;
    const int HorizontalPadding = 10;

    readonly TextBox inner;

    public InputFrame(TextBox inner)
    {
        this.inner = inner;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        inner.BorderStyle = BorderStyle.None;
        inner.Font = Theme.Body;
        inner.BackColor = Theme.Input;
        inner.ForeColor = Theme.Text;
        inner.GotFocus += delegate { Invalidate(); };
        inner.LostFocus += delegate { Invalidate(); };
        inner.EnabledChanged += delegate { Invalidate(); };
        Controls.Add(inner);
        Height = DisplayScale.Scale(32);
        Cursor = Cursors.IBeam;
    }

    public TextBox Inner { get { return inner; } }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        inner.Focus();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int padding = DisplayScale.Scale(HorizontalPadding);
        inner.SetBounds(padding, (Height - inner.Height) / 2, Math.Max(1, Width - 2 * padding), inner.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(Parent != null ? Parent.BackColor : Theme.Background);
        Theme.FillRounded(graphics, new Rectangle(0, 0, Width, Height), DisplayScale.Scale(CornerRadius), Theme.Input, Theme.ControlBorder);

        bool isFocused = inner.Focused;
        int lineHeight = isFocused ? DisplayScale.Scale(2) : 1;
        var line = new Rectangle(DisplayScale.Scale(2), Height - lineHeight, Width - DisplayScale.Scale(4), lineHeight);
        using (var brush = new SolidBrush(isFocused ? Theme.Accent : Theme.SecondaryText))
            graphics.FillRectangle(brush, line);
    }
}
