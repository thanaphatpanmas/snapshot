using System;
using System.Drawing;
using System.Windows.Forms;

enum ButtonLook
{
    Standard,   // bordered, for secondary actions
    Accent,     // filled with the accent colour, for the main action
    Subtle      // no background until hovered: toolbars and navigation
}

// Owner-drawn button in the Windows 11 style, with an optional icon glyph and a "selected" state for toggles and navigation.
class ThemedButton : Button
{
    const int CornerRadius = 4;
    const int HorizontalPadding = 12;
    const int GlyphTextGap = 8;
    const float GlyphSize = 12f;

    bool isHovered;
    bool isPressed;
    ButtonLook look;
    string glyph;
    bool isSelected;
    bool showsSelectionBar;

    public ThemedButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        Font = Theme.Body;
        Cursor = Theme.HandCursor;
        Height = DisplayScale.Scale(32);
    }

    public ButtonLook Look
    {
        get { return look; }
        set { look = value; Invalidate(); }
    }

    public string Glyph
    {
        get { return glyph; }
        set { glyph = value; Invalidate(); }
    }

    // Draws a toggled-on background; with ShowsSelectionBar it also draws the accent pill used by navigation items.
    public bool IsSelected
    {
        get { return isSelected; }
        set { isSelected = value; Invalidate(); }
    }

    public bool ShowsSelectionBar
    {
        get { return showsSelectionBar; }
        set { showsSelectionBar = value; Invalidate(); }
    }

    // Icon-only buttons are square; the text becomes the tooltip.
    public bool IsIconOnly { get; set; }

    public float GlyphPointSize { get; set; }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int height = DisplayScale.Scale(32);
        if (IsIconOnly) return new Size(height + DisplayScale.Scale(4), height);
        int width = TextRenderer.MeasureText(Text, Font).Width + 2 * DisplayScale.Scale(HorizontalPadding);
        if (!string.IsNullOrEmpty(glyph)) width += DisplayScale.Scale(16 + GlyphTextGap);
        return new Size(width, height);
    }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; isPressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { isPressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { isPressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        Color parentBack = Parent != null ? Parent.BackColor : Theme.Background;
        graphics.Clear(parentBack);

        Color fill, border, foreground;
        ResolveColors(parentBack, out fill, out border, out foreground);
        var bounds = new Rectangle(0, 0, Width, Height);
        if (fill != parentBack || border.A > 0) Theme.FillRounded(graphics, bounds, DisplayScale.Scale(CornerRadius), fill, border);

        if (isSelected && showsSelectionBar)
        {
            int barHeight = DisplayScale.Scale(16);
            var bar = new Rectangle(0, (Height - barHeight) / 2, DisplayScale.Scale(3), barHeight);
            Theme.FillRounded(graphics, bar, bar.Width / 2f, Theme.Accent, Color.Transparent);
        }

        DrawContent(graphics, foreground);

        if (Focused && ShowFocusCues)
        {
            using (var focus = new Pen(Theme.Text, 1.5f))
            using (var path = Theme.RoundedRectangle(new RectangleF(1, 1, Width - 3, Height - 3), DisplayScale.Scale(CornerRadius)))
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.DrawPath(focus, path);
            }
        }
    }

    void ResolveColors(Color parentBack, out Color fill, out Color border, out Color foreground)
    {
        foreground = Enabled ? Theme.Text : Theme.DisabledText;
        border = Color.Transparent;
        switch (look)
        {
            case ButtonLook.Accent:
                fill = !Enabled ? Theme.ControlBorder : isPressed ? Theme.Blend(Theme.Accent, parentBack, 0.2) : isHovered ? Theme.Blend(Theme.Accent, parentBack, 0.1) : Theme.Accent;
                foreground = Enabled ? Theme.OnAccent : Theme.DisabledText;
                break;
            case ButtonLook.Subtle:
                fill = isPressed ? Theme.SubtlePressed : isHovered || isSelected ? Theme.SubtleHover : parentBack;
                break;
            default:
                fill = isPressed ? Theme.ControlPressed : isHovered || isSelected ? Theme.ControlHover : Theme.Control;
                border = Theme.ControlBorder;
                break;
        }
    }

    void DrawContent(Graphics graphics, Color foreground)
    {
        bool hasGlyph = !string.IsNullOrEmpty(glyph);
        float glyphSize = GlyphPointSize > 0 ? GlyphPointSize : GlyphSize;
        if (IsIconOnly)
        {
            Theme.DrawGlyph(graphics, glyph ?? string.Empty, glyphSize, ClientRectangle, foreground);
            return;
        }

        int padding = DisplayScale.Scale(HorizontalPadding);
        bool alignLeft = look == ButtonLook.Subtle;
        int glyphWidth = hasGlyph ? DisplayScale.Scale(16) : 0;
        int gap = hasGlyph ? DisplayScale.Scale(GlyphTextGap) : 0;
        int textWidth = TextRenderer.MeasureText(Text, Font).Width;
        int contentWidth = glyphWidth + gap + textWidth;
        int left = alignLeft ? padding : Math.Max(padding / 2, (Width - contentWidth) / 2);

        if (hasGlyph) Theme.DrawGlyph(graphics, glyph, glyphSize, new Rectangle(left, 0, glyphWidth, Height), foreground);
        var textBounds = new Rectangle(left + glyphWidth + gap, 0, Width - left - glyphWidth - gap - padding / 2, Height);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
    }
}
