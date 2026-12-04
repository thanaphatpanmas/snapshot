using System;
using System.Drawing;
using System.Windows.Forms;

// Context menus (tray, thumbnails, recent captures) in the Windows 11 style: rounded highlight, theme colours, optional icon glyphs.
static class ThemedMenu
{
    static Bitmap blankIcon;

    // Menu items only reserve and paint an icon slot when they have an image, so each gets this blank one and the glyph is drawn over it.
    // It is wider than the glyph so the icon has room on both sides and the text doesn't crowd it.
    static Bitmap BlankIcon
    {
        get
        {
            var size = new Size(DisplayScale.Scale(28), DisplayScale.Scale(16));
            // Items built for a previous scale keep the old one, so it is left to the garbage collector.
            if (blankIcon == null || blankIcon.Size != size) blankIcon = new Bitmap(size.Width, size.Height);
            return blankIcon;
        }
    }

    static int MenuPadding
    {
        get { return DisplayScale.Scale(6); }
    }

    public static ContextMenuStrip Create()
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new Renderer(),
            Font = Theme.Body,
            ShowImageMargin = true,
            ShowCheckMargin = false,
            Padding = new Padding(MenuPadding),
            BackColor = Theme.Card,
            ForeColor = Theme.Text
        };
        menu.HandleCreated += delegate { Theme.RoundCorners(menu.Handle); };
        return menu;
    }

    // Sizes are fixed when items are built, so a menu that lives as long as the app (a tray menu) is filled again when
    // it opens at another display scale.
    public static void FitToScale(ContextMenuStrip menu, Action<ToolStripItemCollection> fill)
    {
        if (menu.Tag is float && (float)menu.Tag == DisplayScale.Factor) return;
        Refill(menu, fill);
    }

    public static void Refill(ContextMenuStrip menu, Action<ToolStripItemCollection> fill)
    {
        menu.Tag = DisplayScale.Factor;
        menu.Font = Theme.Body;
        menu.Padding = new Padding(MenuPadding);
        while (menu.Items.Count > 0) menu.Items[0].Dispose(); // disposing an item also removes it
        fill(menu.Items);
    }

    public static ToolStripMenuItem AddItem(ToolStripItemCollection items, string text, string glyph, System.EventHandler onClick)
    {
        ToolStripMenuItem item = CreateItem(text, glyph, onClick);
        items.Add(item);
        return item;
    }

    public static ToolStripMenuItem CreateItem(string text, string glyph, System.EventHandler onClick)
    {
        var item = new ToolStripMenuItem(text) { Tag = glyph, Image = BlankIcon, ImageScaling = ToolStripItemImageScaling.None, Padding = new Padding(DisplayScale.Scale(2), DisplayScale.Scale(6), DisplayScale.Scale(16), DisplayScale.Scale(6)) };
        if (onClick != null) item.Click += onClick;
        item.DropDownOpening += delegate { StyleDropDown(item.DropDown); };
        return item;
    }

    // Sub-menus are separate windows that need the same renderer and rounded corners.
    static void StyleDropDown(ToolStripDropDown dropDown)
    {
        if (dropDown.Renderer is Renderer) return;
        dropDown.Renderer = new Renderer();
        dropDown.BackColor = Theme.Card;
        dropDown.Padding = new Padding(MenuPadding);
        if (dropDown.IsHandleCreated) Theme.RoundCorners(dropDown.Handle);
        else dropDown.HandleCreated += delegate { Theme.RoundCorners(dropDown.Handle); };
    }

    class Renderer : ToolStripProfessionalRenderer
    {
        public Renderer() : base(new Colors()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(Theme.Card))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Theme.ControlBorder))
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var bounds = new Rectangle(0, DisplayScale.Scale(1), e.Item.Width, e.Item.Height - DisplayScale.Scale(2));
            Theme.FillRounded(e.Graphics, bounds, DisplayScale.Scale(4), Theme.SubtleHover, Color.Transparent);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.DisabledText;
            // Centre the text (and the shortcut) on the row so it lines up with the icon.
            Rectangle text = e.TextRectangle;
            e.TextRectangle = new Rectangle(text.X, 0, text.Width, e.Item.Height);
            e.TextFormat = (e.TextFormat & ~(TextFormatFlags.Top | TextFormatFlags.Bottom)) | TextFormatFlags.VerticalCenter;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            var glyph = e.Item.Tag as string;
            var item = e.Item as ToolStripMenuItem;
            if (item != null && item.Checked) glyph = Glyphs.CheckMark;
            if (string.IsNullOrEmpty(glyph)) return;
            Theme.DrawGlyph(e.Graphics, glyph, 11f, e.ImageRectangle, e.Item.Enabled ? Theme.Text : Theme.DisabledText);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            OnRenderItemImage(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.SecondaryText;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(Theme.ControlBorder))
                e.Graphics.DrawLine(pen, DisplayScale.Scale(8), y, e.Item.Width - DisplayScale.Scale(8), y);
        }
    }

    class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Card; } }
        public override Color MenuBorder { get { return Theme.ControlBorder; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Theme.SubtleHover; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Card; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Card; } }
        public override Color SeparatorDark { get { return Theme.ControlBorder; } }
        public override Color SeparatorLight { get { return Theme.ControlBorder; } }
    }
}
