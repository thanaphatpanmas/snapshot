using System;
using System.Drawing;
using System.Windows.Forms;

// Base for every regular window: theme colours, Fluent title bar and sizes written in 96-DPI pixels via DisplayScale.
class ThemedForm : Form
{
    const int WM_DPICHANGED = 0x02E0;
    const int WM_ENTERSIZEMOVE = 0x0231;
    const int WM_EXITSIZEMOVE = 0x0232;

    readonly float layoutFactor = DisplayScale.Factor;
    bool isMoving;
    bool dpiChangePending;

    static Icon appIcon;

    // Raised once the window rests on a display whose scale differs from the one it was built for; the owner rebuilds it.
    public event Action ScaleChanged;

    protected ThemedForm()
    {
        AutoScaleMode = AutoScaleMode.None; // sizes are already scaled with DisplayScale
        Icon = AppIcon;
        Theme.ApplyWindowChrome(this);
    }

    // The exe's own icon, for every window: without it Alt+Tab and the taskbar show the WinForms default.
    public static Icon AppIcon
    {
        get
        {
            if (appIcon == null) appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            return appIcon;
        }
    }

    public float LayoutFactor
    {
        get { return layoutFactor; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindowChrome(this);
    }

    // Rebuilding while the window is being dragged would end the drag, so it waits for the drop.
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_ENTERSIZEMOVE) isMoving = true;
        else if (m.Msg == WM_EXITSIZEMOVE)
        {
            isMoving = false;
            if (dpiChangePending) BeginInvoke((Action)RaiseScaleChanged);
        }
        else if (m.Msg == WM_DPICHANGED)
        {
            dpiChangePending = true;
            if (!isMoving) BeginInvoke((Action)RaiseScaleChanged);
        }
        base.WndProc(ref m);
    }

    void RaiseScaleChanged()
    {
        if (!dpiChangePending || IsDisposed) return;
        dpiChangePending = false;
        if (NativeMethods.GetDpiForWindow(Handle) / 96f != layoutFactor && ScaleChanged != null) ScaleChanged();
    }
}
