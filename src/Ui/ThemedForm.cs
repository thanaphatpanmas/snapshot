using System;
using System.Windows.Forms;

// Base for every regular window: theme colours, Fluent title bar and sizes written in 96-DPI pixels via DisplayScale.
class ThemedForm : Form
{
    protected ThemedForm()
    {
        AutoScaleMode = AutoScaleMode.None; // sizes are already scaled with DisplayScale
        Theme.ApplyWindowChrome(this);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyWindowChrome(this);
    }
}
