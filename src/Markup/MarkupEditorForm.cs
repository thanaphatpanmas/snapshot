using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Opens when a thumbnail is clicked, like Markup on macOS.
class MarkupEditorForm : ThemedForm
{
    const double MaxScreenFraction = 0.9;
    const int ToolbarHeight = 56;
    static readonly float[] StrokeWidths = { 2, 4, 6, 10, 16 };
    static readonly Color[] SwatchColors =
    {
        Color.FromArgb(232, 17, 35), Color.FromArgb(255, 140, 0), Color.FromArgb(255, 214, 0),
        Color.FromArgb(16, 137, 62), Color.FromArgb(0, 120, 215), Color.Black, Color.White
    };

    readonly string filePath;
    readonly AppSettings settings;
    readonly MarkupCanvas canvas;
    readonly ToolTip toolTips = new ToolTip();
    readonly Dictionary<MarkupTool, ThemedButton> toolButtons = new Dictionary<MarkupTool, ThemedButton>();
    readonly List<Swatch> swatches = new List<Swatch>();
    bool isDirty;

    public MarkupEditorForm(string filePath, AppSettings settings)
    {
        this.filePath = filePath;
        this.settings = settings;
        Bitmap source = LoadWithoutLockingFile(filePath);
        canvas = new MarkupCanvas(source) { Dock = DockStyle.Fill, RequestText = PromptForText, BackColor = Theme.Background };
        canvas.Changed += delegate { isDirty = true; };

        Text = string.Format(Loc.T("markup.title"), Path.GetFileName(filePath));
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        KeyPreview = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = ComputeInitialClientSize(source.Size);
        MinimumSize = new Size(DisplayScale.Scale(720), DisplayScale.Scale(400));

        Controls.Add(canvas);
        Controls.Add(BuildToolbar());
        SelectTool(MarkupTool.Pen);
        SelectColor(SwatchColors[0]);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (isDirty && MessageBox.Show(this, Loc.T("markup.discard"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            e.Cancel = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) toolTips.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode == Keys.Z) canvas.Undo();
        else if (e.Control && e.KeyCode == Keys.S) Save();
        else if (e.Control && e.KeyCode == Keys.C) CopyToClipboard();
        else if (e.KeyCode == Keys.Escape) Close();
    }

    Control BuildToolbar()
    {
        var toolbar = new Panel { Dock = DockStyle.Top, Height = DisplayScale.Scale(ToolbarHeight), BackColor = Theme.Background, Padding = new Padding(DisplayScale.Scale(12), 0, DisplayScale.Scale(12), 0) };
        var left = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Theme.Background, Padding = new Padding(0, DisplayScale.Scale(10), 0, 0) };
        var right = new FlowLayoutPanel { Dock = DockStyle.Right, WrapContents = false, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Background, Padding = new Padding(0, DisplayScale.Scale(10), 0, 0) };

        foreach (MarkupTool tool in (MarkupTool[])Enum.GetValues(typeof(MarkupTool)))
        {
            MarkupTool chosen = tool;
            ThemedButton button = IconButton(GlyphFor(tool), Loc.T("markup.tool." + tool), delegate { SelectTool(chosen); });
            toolButtons[tool] = button;
            left.Controls.Add(button);
        }
        left.Controls.Add(Divider());

        foreach (Color color in SwatchColors)
        {
            var swatch = new Swatch(color);
            swatch.Click += delegate { SelectColor(swatch.Color); };
            toolTips.SetToolTip(swatch, Loc.T("markup.color"));
            swatches.Add(swatch);
            left.Controls.Add(swatch);
        }
        left.Controls.Add(IconButton(Glyphs.Palette, Loc.T("markup.moreColors"), delegate { ChooseColor(); }));
        left.Controls.Add(Divider());

        var widthBox = new ThemedComboBox { Width = DisplayScale.Scale(96), Margin = new Padding(DisplayScale.Scale(2), 0, DisplayScale.Scale(2), 0) };
        foreach (float width in StrokeWidths) widthBox.Items.Add(width + " px");
        widthBox.SelectedIndex = 1;
        widthBox.SelectedIndexChanged += delegate { canvas.StrokeWidth = StrokeWidths[widthBox.SelectedIndex]; };
        toolTips.SetToolTip(widthBox, Loc.T("markup.thickness"));
        left.Controls.Add(widthBox);

        // Right-to-left flow: the first added ends up at the far right.
        right.Controls.Add(TextButton(Loc.T("markup.save"), Glyphs.Save, ButtonLook.Accent, delegate { Save(); }));
        right.Controls.Add(TextButton(Loc.T("markup.saveCopy"), null, ButtonLook.Standard, delegate { SaveCopyAs(); }));
        right.Controls.Add(IconButton(Glyphs.Copy, Loc.T("markup.copy") + " (Ctrl+C)", delegate { CopyToClipboard(); }));
        right.Controls.Add(IconButton(Glyphs.Undo, Loc.T("markup.undo") + " (Ctrl+Z)", delegate { canvas.Undo(); }));

        toolbar.Controls.Add(left);
        toolbar.Controls.Add(right);
        return toolbar;
    }

    ThemedButton IconButton(string glyph, string toolTip, Action onClick)
    {
        var button = new ThemedButton { Glyph = glyph, Text = toolTip, IsIconOnly = true, Look = ButtonLook.Subtle, Margin = new Padding(DisplayScale.Scale(1), 0, DisplayScale.Scale(1), 0) };
        button.Size = button.GetPreferredSize(Size.Empty);
        button.Click += delegate { onClick(); };
        toolTips.SetToolTip(button, toolTip);
        return button;
    }

    static ThemedButton TextButton(string text, string glyph, ButtonLook look, Action onClick)
    {
        var button = new ThemedButton { Text = text, Glyph = glyph, Look = look, Margin = new Padding(DisplayScale.Scale(4), 0, 0, 0) };
        button.Size = button.GetPreferredSize(Size.Empty);
        button.Click += delegate { onClick(); };
        return button;
    }

    static Control Divider()
    {
        return new Panel { Width = 1, Height = DisplayScale.Scale(24), BackColor = Theme.ControlBorder, Margin = new Padding(DisplayScale.Scale(8), DisplayScale.Scale(4), DisplayScale.Scale(8), 0) };
    }

    static string GlyphFor(MarkupTool tool)
    {
        switch (tool)
        {
            case MarkupTool.Pen: return Glyphs.Pen;
            case MarkupTool.Arrow: return Glyphs.Arrow;
            case MarkupTool.Rectangle: return Glyphs.Rectangle;
            case MarkupTool.Ellipse: return Glyphs.Ellipse;
            case MarkupTool.Text: return Glyphs.Text;
            default: return Glyphs.Pixelate;
        }
    }

    void SelectTool(MarkupTool selected)
    {
        canvas.Tool = selected;
        foreach (KeyValuePair<MarkupTool, ThemedButton> entry in toolButtons)
            entry.Value.IsSelected = entry.Key == selected;
    }

    void SelectColor(Color color)
    {
        canvas.StrokeColor = color;
        foreach (Swatch swatch in swatches)
            swatch.IsSelected = swatch.Color.ToArgb() == color.ToArgb();
    }

    void ChooseColor()
    {
        using (var dialog = new ColorDialog { Color = canvas.StrokeColor, FullOpen = true })
        {
            if (dialog.ShowDialog(this) == DialogResult.OK) SelectColor(dialog.Color);
        }
    }

    string PromptForText()
    {
        using (var prompt = new TextPromptForm())
            return prompt.ShowDialog(this) == DialogResult.OK ? prompt.EnteredText : null;
    }

    void Save()
    {
        if (!TryWrite(filePath)) return;
        isDirty = false;
    }

    void SaveCopyAs()
    {
        string extension = Path.GetExtension(filePath);
        using (var dialog = new SaveFileDialog { FileName = Path.GetFileNameWithoutExtension(filePath) + " edited" + extension, Filter = "PNG|*.png|JPEG|*.jpg|BMP|*.bmp", InitialDirectory = Path.GetDirectoryName(filePath) })
        {
            if (dialog.ShowDialog(this) == DialogResult.OK) TryWrite(dialog.FileName);
        }
    }

    void CopyToClipboard()
    {
        using (Bitmap result = canvas.RenderResult())
            ClipboardHelper.SetImage(result);
    }

    bool TryWrite(string path)
    {
        try
        {
            using (Bitmap result = canvas.RenderResult())
                OutputFiles.SaveBitmap(result, path, settings);
            return true;
        }
        catch (IOException error)
        {
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (ExternalException error)
        {
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        return false;
    }

    // Decoding from a copy releases the file so Save can overwrite it.
    static Bitmap LoadWithoutLockingFile(string path)
    {
        using (var fromFile = new Bitmap(path))
            return new Bitmap(fromFile);
    }

    static Size ComputeInitialClientSize(Size imageSize)
    {
        Rectangle workArea = Screen.PrimaryScreen.WorkingArea;
        int margin = DisplayScale.Scale(24);
        int width = Math.Max(DisplayScale.Scale(900), imageSize.Width + 2 * margin);
        int height = Math.Max(DisplayScale.Scale(520), imageSize.Height + 2 * margin + DisplayScale.Scale(ToolbarHeight));
        return new Size(Math.Min(width, (int)(workArea.Width * MaxScreenFraction)), Math.Min(height, (int)(workArea.Height * MaxScreenFraction)));
    }

    // Round colour button; the selected one gets a ring.
    class Swatch : Control
    {
        bool isSelected;

        public Swatch(Color color)
        {
            Color = color;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Size = new Size(DisplayScale.Scale(28), DisplayScale.Scale(32));
            Margin = new Padding(0);
            Cursor = Theme.HandCursor;
        }

        public Color Color { get; private set; }

        public bool IsSelected
        {
            get { return isSelected; }
            set { isSelected = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(Parent != null ? Parent.BackColor : Theme.Background);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float size = DisplayScale.Scale(18);
            var dot = new RectangleF((Width - size) / 2f, (Height - size) / 2f, size, size);
            using (var fill = new SolidBrush(Color))
                graphics.FillEllipse(fill, dot);
            using (var outline = new Pen(Theme.ControlBorder))
                graphics.DrawEllipse(outline, dot);
            if (!isSelected) return;
            dot.Inflate(DisplayScale.Scale(3), DisplayScale.Scale(3));
            using (var ring = new Pen(Theme.Text, DisplayScale.Scale(2)))
                graphics.DrawEllipse(ring, dot);
        }
    }
}
