using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Drop-down list drawn in the Windows 11 style; the closed box is painted over the native one after each WM_PAINT.
class ThemedComboBox : ComboBox
{
    const int WM_PAINT = 0x000F;
    const int WM_MOUSEWHEEL = 0x020A;
    const int CornerRadius = 4;
    const int ItemPadding = 12;

    bool isHovered;
    readonly PopupFrame popupFrame = new PopupFrame();

    public bool FitDropDownWidth { get; set; }

    public ThemedComboBox()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        Font = Theme.Body;
        BackColor = Theme.Input;
        ForeColor = Theme.Text;
        ItemHeight = DisplayScale.Scale(30);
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

    protected override void OnDropDown(EventArgs e)
    {
        if (FitDropDownWidth)
        {
            int widest = 0;
            foreach (object item in Items)
                widest = Math.Max(widest, TextRenderer.MeasureText(GetItemText(item), Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width);
            int frameAndPadding = 2 * (1 + DisplayScale.Scale(ItemPadding));
            DropDownWidth = Math.Max(Width, Math.Min(widest + frameAndPadding, Screen.FromControl(this).WorkingArea.Width));
        }
        var info = new NativeMethods.ComboBoxInfo { Size = Marshal.SizeOf(typeof(NativeMethods.ComboBoxInfo)) };
        if (NativeMethods.GetComboBoxInfo(Handle, ref info)) popupFrame.Attach(info.ListHandle);
        Invalidate();
        base.OnDropDown(e);
    }

    protected override void OnDropDownClosed(EventArgs e)
    {
        Invalidate();
        base.OnDropDownClosed(e);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        popupFrame.Detach();
        base.OnHandleDestroyed(e);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool isHighlighted = (e.State & DrawItemState.Selected) == DrawItemState.Selected && (e.State & DrawItemState.ComboBoxEdit) == 0;
        using (var background = new SolidBrush(Theme.Card))
            e.Graphics.FillRectangle(background, e.Bounds);
        if (isHighlighted)
        {
            Rectangle highlight = Rectangle.Inflate(e.Bounds, -DisplayScale.Scale(4), -DisplayScale.Scale(2));
            Theme.FillRounded(e.Graphics, highlight, DisplayScale.Scale(CornerRadius), Theme.SubtleHover, Color.Transparent);
        }
        Rectangle textBounds = Rectangle.Inflate(e.Bounds, -DisplayScale.Scale(ItemPadding), 0);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, textBounds, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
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

    // Leave input, scrolling, placement and accessibility to the native list; style only its outer frame.
    sealed class PopupFrame : NativeWindow
    {
        const int WM_NCPAINT = 0x0085;
        const int WM_WINDOWPOSCHANGED = 0x0047;
        const int WM_PRINT = 0x0317;
        const int PRF_NONCLIENT = 0x0002;
        Size roundedSize;

        public void Attach(IntPtr handle)
        {
            if (Handle != handle)
            {
                Detach();
                if (handle != IntPtr.Zero) AssignHandle(handle);
            }
            RoundWindow();
        }

        public void Detach()
        {
            if (Handle != IntPtr.Zero) ReleaseHandle();
            roundedSize = Size.Empty;
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == WM_WINDOWPOSCHANGED) RoundWindow();
            if (message.Msg == WM_NCPAINT)
            {
                IntPtr dc = NativeMethods.GetWindowDC(Handle);
                if (dc == IntPtr.Zero) return;
                try { PaintFrame(dc); }
                finally { NativeMethods.ReleaseDC(Handle, dc); }
            }
            if (message.Msg == WM_PRINT && (message.LParam.ToInt64() & PRF_NONCLIENT) != 0)
                PaintFrame(message.WParam);
        }

        Size WindowSize()
        {
            NativeMethods.NativeRect rect;
            return NativeMethods.GetWindowRect(Handle, out rect)
                ? new Size(rect.Right - rect.Left, rect.Bottom - rect.Top) : Size.Empty;
        }

        static IntPtr CreateRegion(Size size)
        {
            int diameter = DisplayScale.Scale(CornerRadius * 2);
            return NativeMethods.CreateRoundRectRgn(0, 0, size.Width, size.Height, diameter, diameter);
        }

        void RoundWindow()
        {
            Size size = WindowSize();
            if (size.IsEmpty || size == roundedSize) return;
            IntPtr region = CreateRegion(size);
            if (region == IntPtr.Zero) return;
            roundedSize = size; // SetWindowRgn can synchronously notify us of the position change.
            if (NativeMethods.SetWindowRgn(Handle, region, true) != 0) return; // Windows owns the region now.
            NativeMethods.DeleteObject(region);
            roundedSize = Size.Empty;
        }

        void PaintFrame(IntPtr dc)
        {
            if (dc == IntPtr.Zero || roundedSize.IsEmpty) return;
            IntPtr region = CreateRegion(roundedSize);
            IntPtr brush = NativeMethods.CreateSolidBrush(ColorTranslator.ToWin32(Theme.ControlBorder));
            if (region != IntPtr.Zero && brush != IntPtr.Zero)
                NativeMethods.FrameRgn(dc, region, brush, 1, 1);
            if (brush != IntPtr.Zero) NativeMethods.DeleteObject(brush);
            if (region != IntPtr.Zero) NativeMethods.DeleteObject(region);
        }
    }
}
