using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

// "Capturing in N…" toast for the timer; click-through so it never gets in the way.
class CountdownForm : NonActivatingPopupForm
{
    const int ToastWidth = 240;
    const int ToastHeight = 64;
    const int ToastTopMargin = 24;
    const int ToastGoneDelayMilliseconds = 150;

    string message = string.Empty;

    CountdownForm()
    {
        BackColor = Theme.Card;
        ClientSize = new Size(DisplayScale.Scale(ToastWidth), DisplayScale.Scale(ToastHeight));
        Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(workArea.Left + (workArea.Width - Width) / 2, workArea.Top + DisplayScale.Scale(ToastTopMargin));
    }

    protected override bool IsClickThrough { get { return true; } }

    // Blocks while pumping messages, so the screen is only frozen after the toast has really disappeared.
    public static void Run(int seconds)
    {
        using (var toast = new CountdownForm())
        {
            toast.Show();
            for (int remaining = seconds; remaining > 0; remaining--)
            {
                toast.message = string.Format(Loc.T("countdown"), remaining);
                toast.Invalidate();
                PumpMessagesFor(1000);
            }
        }
        PumpMessagesFor(ToastGoneDelayMilliseconds);
    }

    protected override void OnHandleCreated(System.EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.RoundCorners(Handle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using (var border = new Pen(Theme.ControlBorder))
            e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        int glyphSize = DisplayScale.Scale(28);
        int left = DisplayScale.Scale(20);
        Theme.DrawGlyph(e.Graphics, Glyphs.Timer, 16f, new Rectangle(left, (Height - glyphSize) / 2, glyphSize, glyphSize), Theme.Accent);
        var textBounds = new Rectangle(left + glyphSize + DisplayScale.Scale(12), 0, Width - left - glyphSize - DisplayScale.Scale(20), Height);
        TextRenderer.DrawText(e.Graphics, message, Theme.Subtitle, textBounds, Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    static void PumpMessagesFor(int milliseconds)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < milliseconds)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }
}
