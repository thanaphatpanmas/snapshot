using System.Drawing;
using System.Windows.Forms;

// Plain text blocks for page titles, section headers and notes in a StackPanel.
static class TextLabels
{
    public static Label Title(string text)
    {
        return Create(text, Theme.Title, Theme.Text, new Padding(0, 0, 0, DisplayScale.Scale(12)));
    }

    public static Label Section(string text)
    {
        return Create(text, Theme.BodyStrong, Theme.Text, new Padding(0, DisplayScale.Scale(20), 0, DisplayScale.Scale(8)));
    }

    // Notes wrap: some explanations are a few sentences long.
    public static Label Note(string text)
    {
        return new WrappingLabel
        {
            Text = text,
            Font = Theme.Caption,
            ForeColor = Theme.SecondaryText,
            BackColor = Theme.Background,
            Height = TextRenderer.MeasureText(text.Length == 0 ? "Ag" : text, Theme.Caption).Height + DisplayScale.Scale(4),
            Margin = new Padding(0, 0, 0, DisplayScale.Scale(8))
        };
    }

    static Label Create(string text, Font font, Color color, Padding margin)
    {
        return new Label
        {
            Text = text,
            Font = font,
            ForeColor = color,
            BackColor = Theme.Background,
            AutoSize = false,
            AutoEllipsis = true,
            UseMnemonic = false,
            Height = TextRenderer.MeasureText(text.Length == 0 ? "Ag" : text, font).Height + DisplayScale.Scale(4),
            Margin = margin
        };
    }
}
