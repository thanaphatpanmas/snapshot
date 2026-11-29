using System;
using System.Globalization;
using System.Windows.Forms;

// Digits-only text box with a range, stepped by the arrow keys or the mouse wheel (replaces NumericUpDown, whose spin buttons can't be themed).
class NumberBox : TextBox
{
    int minimum;
    int maximum = 100;
    int value;

    public event EventHandler ValueChanged;

    public int Minimum { get { return minimum; } set { minimum = value; Value = this.value; } }
    public int Maximum { get { return maximum; } set { maximum = value; Value = this.value; } }

    public int Value
    {
        get { return value; }
        set
        {
            int clamped = Math.Max(minimum, Math.Min(maximum, value));
            bool changed = clamped != this.value;
            this.value = clamped;
            Text = clamped.ToString(CultureInfo.InvariantCulture);
            if (changed && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    public NumberBox()
    {
        ShortcutsEnabled = true;
        Text = "0";
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Up) { Value = value + 1; e.Handled = true; }
        else if (e.KeyCode == Keys.Down) { Value = value - 1; e.Handled = true; }
        else if (e.KeyCode == Keys.Enter) { Commit(); e.Handled = true; e.SuppressKeyPress = true; }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Focused) Value = value + Math.Sign(e.Delta);
    }

    protected override void OnLeave(EventArgs e)
    {
        Commit();
        base.OnLeave(e);
    }

    // Typed text only takes effect when the box is left or Enter is pressed, so "1" isn't clamped while typing "100".
    void Commit()
    {
        int parsed;
        Value = int.TryParse(Text, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) ? parsed : value;
    }
}
