using System;
using System.Drawing;
using System.Windows.Forms;

// One row of a Windows 11 settings list: icon, title and description on the left, the editing control on the right.
class SettingCard : Panel
{
    const int CornerRadius = 6;
    const int HorizontalPadding = 16;
    const int MinimumHeight = 64;
    const int GlyphColumn = 40;

    readonly Control editor;
    string title;
    string description;
    bool isDescriptionError;

    public SettingCard(string glyph, string title, string description, Control editor)
    {
        Glyph = glyph;
        this.title = title;
        this.description = description;
        this.editor = editor;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Card;
        Margin = new Padding(0, 0, 0, DisplayScale.Scale(4));
        Height = DisplayScale.Scale(MinimumHeight);
        if (editor != null) Controls.Add(editor);
    }

    public string Glyph { get; set; }

    // Color.Empty draws the glyph in the text colour; the RGB rows show their channel's colour instead.
    public Color GlyphColor { get; set; }

    // Paths are shortened in the middle so the file name stays visible; other text is cut at the end.
    public bool IsDescriptionPath { get; set; }

    public string Description
    {
        get { return description; }
        set { description = value; isDescriptionError = false; Invalidate(); }
    }

    public void ShowError(string message)
    {
        description = message;
        isDescriptionError = true;
        Invalidate();
    }

    int TextLeft { get { return DisplayScale.Scale(HorizontalPadding) + (string.IsNullOrEmpty(Glyph) ? 0 : DisplayScale.Scale(GlyphColumn)); } }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (editor == null) return;
        int padding = DisplayScale.Scale(HorizontalPadding);
        Size size = editor.Size;
        editor.Location = new Point(Width - padding - size.Width, (Height - size.Height) / 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.Clear(Parent != null ? Parent.BackColor : Theme.Background);
        Theme.FillRounded(graphics, new Rectangle(0, 0, Width, Height), DisplayScale.Scale(CornerRadius), Theme.Card, Theme.CardBorder);

        int padding = DisplayScale.Scale(HorizontalPadding);
        if (!string.IsNullOrEmpty(Glyph))
            Theme.DrawGlyph(graphics, Glyph, 14f, new Rectangle(padding, 0, DisplayScale.Scale(24), Height), GlyphColor.IsEmpty ? Theme.Text : GlyphColor);

        int textRight = editor != null ? editor.Left - padding : Width - padding;
        int textWidth = Math.Max(10, textRight - TextLeft);
        bool hasDescription = !string.IsNullOrEmpty(description);
        int titleHeight = TextRenderer.MeasureText("Ag", Theme.Body).Height;
        int descriptionHeight = hasDescription ? TextRenderer.MeasureText("Ag", Theme.Caption).Height : 0;
        int top = (Height - titleHeight - descriptionHeight) / 2;

        TextRenderer.DrawText(graphics, title, Theme.Body, new Rectangle(TextLeft, top, textWidth, titleHeight), Theme.Text,
            TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        if (hasDescription)
            TextRenderer.DrawText(graphics, description, Theme.Caption, new Rectangle(TextLeft, top + titleHeight, textWidth, descriptionHeight),
                isDescriptionError ? Theme.Danger : Theme.SecondaryText,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | (IsDescriptionPath ? TextFormatFlags.PathEllipsis : TextFormatFlags.EndEllipsis));
    }
}
