using System;
using System.Windows.Forms;

// Lays its children out in equal-width columns (as many as fit) and grows to fit the rows, for use inside a StackPanel.
class TileGrid : Panel
{
    readonly int minimumTileWidth;
    readonly int tileHeight;
    readonly int gap;

    public TileGrid(int minimumTileWidth, int tileHeight)
    {
        this.minimumTileWidth = DisplayScale.Scale(minimumTileWidth);
        this.tileHeight = DisplayScale.Scale(tileHeight);
        gap = DisplayScale.Scale(8);
        BackColor = Theme.Background;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int columns = Math.Max(1, (Width + gap) / (minimumTileWidth + gap));
        int tileWidth = (Width - (columns - 1) * gap) / columns;
        int index = 0;
        foreach (Control tile in Controls)
        {
            int column = index % columns;
            int row = index / columns;
            tile.SetBounds(column * (tileWidth + gap), row * (tileHeight + gap), tileWidth, tileHeight);
            index++;
        }
        int rows = (Controls.Count + columns - 1) / columns;
        int height = rows == 0 ? 0 : rows * tileHeight + (rows - 1) * gap;
        if (Height != height)
        {
            Height = height;
            if (Parent != null) Parent.PerformLayout();
        }
    }
}
