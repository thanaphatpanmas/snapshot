using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Windows 11 on/off switch; it is a CheckBox underneath, so Checked/CheckedChanged and keyboard toggling work as usual.
class ToggleSwitch : CheckBox
{
    const int TrackWidth = 40;
    const int TrackHeight = 20;
    const int LabelGap = 12;

    bool isHovered;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        Font = Theme.Body;
        Cursor = Theme.HandCursor;
        Size = GetPreferredSize(Size.Empty);
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        // Wide enough for either label so the switch doesn't move when toggled.
        int labelWidth = Math.Max(TextRenderer.MeasureText(Loc.T("common.on"), Font).Width, TextRenderer.MeasureText(Loc.T("common.off"), Font).Width);
        return new Size(DisplayScale.Scale(TrackWidth + LabelGap) + labelWidth, DisplayScale.Scale(32));
    }

    string StateText { get { return Loc.T(Checked ? "common.on" : "common.off"); } }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(Parent != null ? Parent.BackColor : Theme.Background);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        int trackWidth = DisplayScale.Scale(TrackWidth);
        int trackHeight = DisplayScale.Scale(TrackHeight);
        int labelWidth = TextRenderer.MeasureText(StateText, Font).Width;
        // The switch sits at the right edge with its On/Off text before it, like Windows Settings.
        var track = new Rectangle(Width - trackWidth - 1, (Height - trackHeight) / 2, trackWidth, trackHeight);

        Color trackFill = Checked ? (isHovered ? Theme.Blend(Theme.Accent, Theme.Card, 0.1) : Theme.Accent) : (isHovered ? Theme.ControlHover : Theme.Input);
        Color trackBorder = Checked ? trackFill : Theme.SecondaryText;
        Color knobColor = Checked ? Theme.OnAccent : Theme.SecondaryText;
        if (!Enabled)
        {
            trackFill = Checked ? Theme.Blend(Theme.Accent, Theme.Card, 0.7) : Theme.Input;
            trackBorder = Theme.DisabledText;
            knobColor = Theme.DisabledText;
        }
        Theme.FillRounded(graphics, track, trackHeight / 2f, trackFill, trackBorder);

        float knobSize = trackHeight * (isHovered ? 0.6f : 0.5f);
        float knobX = Checked ? track.Right - trackHeight / 2f - knobSize / 2f : track.Left + trackHeight / 2f - knobSize / 2f;
        float knobY = track.Top + (trackHeight - knobSize) / 2f;
        using (var knob = new SolidBrush(knobColor))
            graphics.FillEllipse(knob, knobX, knobY, knobSize, knobSize);

        var labelBounds = new Rectangle(track.Left - DisplayScale.Scale(LabelGap) - labelWidth, 0, labelWidth, Height);
        TextRenderer.DrawText(graphics, StateText, Font, labelBounds, Enabled ? Theme.Text : Theme.DisabledText,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (Focused && ShowFocusCues)
            using (var focus = new Pen(Theme.Text, 1.5f))
            using (GraphicsPath path = Theme.RoundedRectangle(Rectangle.Inflate(track, 2, 2), trackHeight / 2f + 2))
                graphics.DrawPath(focus, path);
    }
}
