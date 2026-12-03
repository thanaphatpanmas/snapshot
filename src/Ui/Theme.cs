using Microsoft.Win32;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

enum ThemeChoice
{
    System,
    Light,
    Dark
}

// Colours, fonts and window chrome that follow the chosen (or the Windows) light/dark mode and accent colour (Windows 11 "Fluent" look).
static class Theme
{
    const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    const int DwmUseImmersiveDarkMode = 20;
    const int DwmWindowCornerPreference = 33;
    const int DwmCaptionColor = 35;
    const int DwmTextColor = 36;
    const int DwmCornerRound = 2;
    static readonly Color DefaultAccentLight = Color.FromArgb(0, 95, 184);
    static readonly Color DefaultAccentDark = Color.FromArgb(96, 205, 255);

    static float fontFactor;
    static Font body, bodyStrong, caption, subtitle, title;
    static Cursor handCursor;

    public static ThemeChoice Choice { get; set; }
    public static bool IsDark { get; private set; }
    public static Color Accent { get; private set; }

    // Windows' own hand pointer, which follows the display scale and the pointer size the user chose. WinForms'
    // Theme.HandCursor is a 32 px cursor of its own and looks smaller than the arrow on a scaled display.
    public static Cursor HandCursor
    {
        get
        {
            if (handCursor == null) handCursor = new Cursor(NativeMethods.LoadCursor(IntPtr.Zero, (IntPtr)NativeMethods.IdcHand));
            return handCursor;
        }
    }

    public static Color Background { get { return IsDark ? Color.FromArgb(32, 32, 32) : Color.FromArgb(243, 243, 243); } }
    public static Color Card { get { return IsDark ? Color.FromArgb(43, 43, 43) : Color.FromArgb(251, 251, 251); } }
    public static Color CardHover { get { return IsDark ? Color.FromArgb(50, 50, 50) : Color.FromArgb(246, 246, 246); } }
    public static Color CardBorder { get { return IsDark ? Color.FromArgb(29, 29, 29) : Color.FromArgb(229, 229, 229); } }
    public static Color Control { get { return IsDark ? Color.FromArgb(55, 55, 55) : Color.FromArgb(254, 254, 254); } }
    public static Color ControlHover { get { return IsDark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(249, 249, 249); } }
    public static Color ControlPressed { get { return IsDark ? Color.FromArgb(48, 48, 48) : Color.FromArgb(245, 245, 245); } }
    public static Color ControlBorder { get { return IsDark ? Color.FromArgb(68, 68, 68) : Color.FromArgb(212, 212, 212); } }
    public static Color Input { get { return IsDark ? Color.FromArgb(45, 45, 45) : Color.FromArgb(255, 255, 255); } }
    public static Color SubtleHover { get { return IsDark ? Color.FromArgb(45, 45, 45) : Color.FromArgb(234, 234, 234); } }
    public static Color SubtlePressed { get { return IsDark ? Color.FromArgb(40, 40, 40) : Color.FromArgb(237, 237, 237); } }
    public static Color Text { get { return IsDark ? Color.White : Color.FromArgb(26, 26, 26); } }
    public static Color SecondaryText { get { return IsDark ? Color.FromArgb(200, 200, 200) : Color.FromArgb(96, 96, 96); } }
    public static Color DisabledText { get { return IsDark ? Color.FromArgb(120, 120, 120) : Color.FromArgb(160, 160, 160); } }
    public static Color OnAccent { get { return IsDark ? Color.Black : Color.White; } }
    public static Color Danger { get { return IsDark ? Color.FromArgb(255, 153, 164) : Color.FromArgb(196, 43, 28); } }

    // The Windows 11 type ramp (as in Settings), in pixels at 96 DPI.
    public static Font Body { get { UpdateFonts(); return body; } }
    public static Font BodyStrong { get { UpdateFonts(); return bodyStrong; } }
    public static Font Caption { get { UpdateFonts(); return caption; } }
    public static Font Subtitle { get { UpdateFonts(); return subtitle; } }
    public static Font Title { get { UpdateFonts(); return title; } }
    public static readonly string IconFontName = FindIconFont();

    static Theme()
    {
        Refresh();
    }

    // Re-reads the Windows settings; windows opened afterwards use the new values.
    public static void Refresh()
    {
        IsDark = Choice == ThemeChoice.System ? ReadAppsUseDarkTheme() : Choice == ThemeChoice.Dark;
        Accent = ReadAccent(IsDark);
    }

    // For the self-tests, which render both themes regardless of the machine's setting.
    public static void Override(bool isDark)
    {
        IsDark = isDark;
        Accent = isDark ? DefaultAccentDark : DefaultAccentLight;
    }

    public static Font IconFont(float size)
    {
        return PointFont(IconFontName, size);
    }

    // Points at the scale of the display the windows are on (a plain point size would use the sign-in DPI).
    public static Font PointFont(string family, float points)
    {
        return new Font(family, points * 96f / 72f * DisplayScale.Factor, GraphicsUnit.Pixel);
    }

    // Fonts already handed to controls stay in use, so the ones for a previous scale are left to the garbage collector.
    static void UpdateFonts()
    {
        if (fontFactor == DisplayScale.Factor) return;
        fontFactor = DisplayScale.Factor;
        body = PixelFont("Segoe UI", 14);
        bodyStrong = PixelFont("Segoe UI Semibold", 14);
        caption = PixelFont("Segoe UI", 12);
        subtitle = PixelFont("Segoe UI Semibold", 20);
        title = PixelFont("Segoe UI Semibold", 28);
    }

    static Font PixelFont(string family, int pixelsAt96Dpi)
    {
        return new Font(family, pixelsAt96Dpi * fontFactor, GraphicsUnit.Pixel);
    }

    // Dark/light title bar, a caption that blends into the window background, and rounded corners on Windows 11.
    public static void ApplyWindowChrome(Form form)
    {
        form.BackColor = Background;
        form.ForeColor = Text;
        form.Font = Body;
        if (!form.IsHandleCreated) return;
        SetDwmInt(form.Handle, DwmUseImmersiveDarkMode, IsDark ? 1 : 0);
        SetDwmInt(form.Handle, DwmWindowCornerPreference, DwmCornerRound);
        SetDwmInt(form.Handle, DwmCaptionColor, ColorTranslator.ToWin32(Background));
        SetDwmInt(form.Handle, DwmTextColor, ColorTranslator.ToWin32(Text));
    }

    public static void RoundCorners(IntPtr windowHandle)
    {
        SetDwmInt(windowHandle, DwmWindowCornerPreference, DwmCornerRound);
    }

    public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        if (diameter <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Fills and outlines a rounded rectangle with anti-aliasing, inset half a pixel so the border is crisp.
    public static void FillRounded(Graphics graphics, Rectangle bounds, float radius, Color fill, Color border)
    {
        SmoothingMode previous = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var area = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        using (GraphicsPath path = RoundedRectangle(area, radius))
        {
            using (var brush = new SolidBrush(fill))
                graphics.FillPath(brush, path);
            if (border.A > 0)
                using (var pen = new Pen(border))
                    graphics.DrawPath(pen, path);
        }
        graphics.SmoothingMode = previous;
    }

    public static void DrawGlyph(Graphics graphics, string glyph, float size, Rectangle bounds, Color color)
    {
        using (Font font = IconFont(size))
            TextRenderer.DrawText(graphics, glyph, font, bounds, color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    public static Color Blend(Color background, Color foreground, double amount)
    {
        return Color.FromArgb(
            (int)(background.R + (foreground.R - background.R) * amount),
            (int)(background.G + (foreground.G - background.G) * amount),
            (int)(background.B + (foreground.B - background.B) * amount));
    }

    // AccentPalette holds 8 RGBA colours from lightest to darkest; Windows uses a light shade on dark backgrounds and a dark one on light.
    public static Color AccentFromPalette(byte[] palette, bool isDark)
    {
        if (palette == null || palette.Length < 32) return isDark ? DefaultAccentDark : DefaultAccentLight;
        int index = isDark ? 1 : 4;
        return Color.FromArgb(palette[index * 4], palette[index * 4 + 1], palette[index * 4 + 2]);
    }

    static bool ReadAppsUseDarkTheme()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeKey))
        {
            object value = key == null ? null : key.GetValue("AppsUseLightTheme");
            return value is int && (int)value == 0;
        }
    }

    static Color ReadAccent(bool isDark)
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AccentKey))
            return AccentFromPalette(key == null ? null : key.GetValue("AccentPalette") as byte[], isDark);
    }

    static string FindIconFont()
    {
        using (var fonts = new InstalledFontCollection())
            return fonts.Families.Any(family => family.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    static void SetDwmInt(IntPtr windowHandle, int attribute, int value)
    {
        // Older Windows versions reject attributes they don't know; the window just keeps the default look.
        NativeMethods.DwmSetWindowAttribute(windowHandle, attribute, ref value, sizeof(int));
    }
}
