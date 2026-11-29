using System.Drawing;
using System.Windows.Forms;

// Draws a shortcut such as Ctrl+Shift+4 as separate key caps, the way Windows 11 shows keyboard shortcuts.
static class KeyCaps
{
    const int Gap = 4;
    const int HorizontalPadding = 6;

    public static Size Measure(Hotkey hotkey, Font font)
    {
        if (hotkey == null) return Size.Empty;
        int width = 0;
        int height = 0;
        foreach (string key in hotkey.ToString().Split('+'))
        {
            Size text = TextRenderer.MeasureText(key, font);
            width += text.Width + 2 * DisplayScale.Scale(HorizontalPadding) + DisplayScale.Scale(Gap);
            height = text.Height + DisplayScale.Scale(4);
        }
        return new Size(width - DisplayScale.Scale(Gap), height);
    }

    public static void Draw(Graphics graphics, Hotkey hotkey, Font font, Point location, Color background)
    {
        if (hotkey == null) return;
        int x = location.X;
        foreach (string key in hotkey.ToString().Split('+'))
        {
            Size text = TextRenderer.MeasureText(key, font);
            var cap = new Rectangle(x, location.Y, text.Width + 2 * DisplayScale.Scale(HorizontalPadding), text.Height + DisplayScale.Scale(4));
            Theme.FillRounded(graphics, cap, DisplayScale.Scale(4), background, Theme.ControlBorder);
            TextRenderer.DrawText(graphics, key, font, cap, Theme.SecondaryText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            x = cap.Right + DisplayScale.Scale(Gap);
        }
    }
}
