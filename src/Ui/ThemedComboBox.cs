using System;
using System.Drawing;
using System.Windows.Forms;

// Drop-down list drawn in the Windows 11 style; the closed box is painted over the native one after each WM_PAINT.
class ThemedComboBox : ComboBox
{
    const int WM_PAINT = 0x000F;
    const int WM_MOUSEWHEEL = 0x020A;
    const int CornerRadius = 4;

    bool isHovered;

    public ThemedComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        Font = Theme.Body;
        BackColor = Theme.Input;
        ForeColor = Theme.Text;
        ItemHeight = DisplayScale.Scale(26);
        Cursor = Theme.HandCursor;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Dark scrollbars in the drop-down list.
        if (Theme.IsDark) NativeMethods.SetWindowTheme(Handle, "DarkMode_CFD", null);
    }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnSelectedIndexChanged(EventArgs e) { Invalidate(); base.OnSelectedIndexChanged(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool isHighlighted = (e.State & DrawItemState.Selected) == DrawItemState.Selected && (e.State & DrawItemState.ComboBoxEdit) == 0;
        using (var background = new SolidBrush(isHighlighted ? Theme.SubtleHover : Theme.Card))
            e.Graphics.FillRectangle(background, e.Bounds);
        var textBounds = new Rectangle(e.Bounds.X + DisplayScale.Scale(8), e.Bounds.Y, e.Bounds.Width - DisplayScale.Scale(8), e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, textBounds, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    protected override void WndProc(ref Message m)
    {
        // A closed list must not change value while the page is being scrolled past it; the parent scrolls instead.
        if (m.Msg == WM_MOUSEWHEEL && !DroppedDown && Parent != null)
        {
            NativeMethods.SendMessage(Parent.Handle, m.Msg, m.WParam, m.LParam);
            return;
        }
        base.WndProc(ref m);
        if (m.Msg != WM_PAINT) return;
        using (Graphics graphics = Graphics.FromHwnd(Handle))
            PaintClosedBox(graphics);
    }

    void PaintClosedBox(Graphics graphics)
    {
        Color parentBack = Parent != null ? Parent.BackColor : Theme.Background;
        using (var clear = new SolidBrush(parentBack))
            graphics.FillRectangle(clear, ClientRectangle);
        Color fill = !Enabled ? Theme.Input : isHovered || DroppedDown ? Theme.ControlHover : Theme.Control;
        Theme.FillRounded(graphics, ClientRectangle, DisplayScale.Scale(CornerRadius), fill, Theme.ControlBorder);

        int padding = DisplayScale.Scale(10);
        int chevronWidth = DisplayScale.Scale(20);
        string text = SelectedIndex >= 0 ? GetItemText(SelectedItem) : string.Empty;
        var textBounds = new Rectangle(padding, 0, Width - padding - chevronWidth - DisplayScale.Scale(6), Height);
        Color foreground = Enabled ? Theme.Text : Theme.DisabledText;
        TextRenderer.DrawText(graphics, text, Font, textBounds, foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        Theme.DrawGlyph(graphics, Glyphs.ChevronDown, 8f, new Rectangle(Width - chevronWidth - DisplayScale.Scale(6), 0, chevronWidth, Height), Theme.SecondaryText);

        if (Focused && !DroppedDown)
        {
            int lineHeight = DisplayScale.Scale(2);
            using (var accent = new SolidBrush(Theme.Accent))
                graphics.FillRectangle(accent, DisplayScale.Scale(2), Height - lineHeight, Width - DisplayScale.Scale(4), lineHeight);
        }
    }
}
