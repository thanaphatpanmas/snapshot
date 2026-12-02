using System;
using System.Drawing;

// Forms are sized in pixels, so every hard-coded size is multiplied by the scale of the display the windows are on.
// The scale is read live from that display: the "system" DPI Windows hands out is frozen at sign-in and goes stale
// when the scale changes later or when displays use different scales.
static class DisplayScale
{
    const int MonitorDefaultToNearest = 2;
    static float factor = DpiAt(Point.Empty) / 96f;

    public static float Factor
    {
        get { return factor; }
    }

    public static int Scale(int pixelsAt96Dpi)
    {
        return (int)Math.Round(pixelsAt96Dpi * factor);
    }

    // Windows built from now on are laid out for this display (the one a window is about to open on).
    public static void UseDisplayAt(Point point)
    {
        UseDpi(DpiAt(point));
    }

    public static void UseDpi(uint dpi)
    {
        if (dpi > 0) factor = dpi / 96f;
    }

    static uint DpiAt(Point point)
    {
        uint dpiX, dpiY;
        IntPtr monitor = NativeMethods.MonitorFromPoint(point, MonitorDefaultToNearest);
        return NativeMethods.GetDpiForMonitor(monitor, NativeMethods.MonitorDpiEffective, out dpiX, out dpiY) == 0 ? dpiX : 96;
    }
}
