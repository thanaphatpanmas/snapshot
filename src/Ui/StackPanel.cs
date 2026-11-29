using System;
using System.Drawing;
using System.Windows.Forms;

// Scrollable column: children are laid out top to bottom at full width, keeping their own heights and top margins.
class StackPanel : Panel
{
    public StackPanel()
    {
        AutoScroll = true;
        BackColor = Theme.Background;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (Theme.IsDark) NativeMethods.SetWindowTheme(Handle, "DarkMode_Explorer", null); // dark scrollbar
    }

    // Keeps the content readable on wide windows, like Windows Settings.
    public int MaxContentWidth { get; set; }

    protected override void OnLayout(LayoutEventArgs e)
    {
        int scrollY = AutoScrollPosition.Y;
        int width = ClientSize.Width - Padding.Horizontal;
        if (MaxContentWidth > 0) width = Math.Min(width, DisplayScale.Scale(MaxContentWidth));
        int y = Padding.Top;
        foreach (Control child in Controls)
        {
            if (!child.Visible) continue;
            y += child.Margin.Top;
            child.SetBounds(Padding.Left + child.Margin.Left, y + scrollY, width - child.Margin.Horizontal, child.Height);
            y += child.Height + child.Margin.Bottom;
        }
        var contentSize = new Size(0, y + Padding.Bottom);
        if (AutoScrollMinSize != contentSize) AutoScrollMinSize = contentSize;
        base.OnLayout(e); // lets ScrollableControl show or hide the scrollbar
    }
}
