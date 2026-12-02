using System;
using System.Drawing;
using System.Windows.Forms;

// A label that takes the width its container gives it and grows to fit its wrapped text, for notes inside a StackPanel.
class WrappingLabel : Label
{
    public WrappingLabel()
    {
        AutoSize = false;
        UseMnemonic = false;
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        FitHeight();
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        FitHeight();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        FitHeight();
    }

    void FitHeight()
    {
        if (Width <= 0) return;
        string text = Text.Length == 0 ? "Ag" : Text;
        int height = TextRenderer.MeasureText(text, Font, new Size(Width, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + DisplayScale.Scale(4);
        if (Height != height) Height = height;
    }
}
