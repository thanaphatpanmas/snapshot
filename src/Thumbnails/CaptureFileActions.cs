using Microsoft.VisualBasic.FileIO;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

// What can be done with a saved screenshot or recording; shared by the floating thumbnails and the Recent page.
static class CaptureFileActions
{
    public static bool IsRecording(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension == ".gif" || extension == ".mp4";
    }

    // onClosing runs before Markup or delete, for callers that should disappear afterwards.
    public static ContextMenuStrip BuildMenu(string path, AppSettings settings, Action onClosing)
    {
        bool isRecording = IsRecording(path);
        ContextMenuStrip menu = ThemedMenu.Create();
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.copy"), Glyphs.Copy, delegate { Copy(path); });
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.copyPath"), Glyphs.Copy, delegate { ClipboardHelper.SetText(QuotedPath(path)); });
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.open"), Glyphs.OpenExternal, delegate { Open(path); });
        if (!isRecording)
            ThemedMenu.AddItem(menu.Items, Loc.T("thumb.edit"), Glyphs.Pen, delegate { OpenMarkup(path, settings); onClosing(); });
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.showInFolder"), Glyphs.Folder, delegate { ShowInFolder(path); });
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.saveAs"), Glyphs.SaveAs, delegate { SaveCopyAs(path); });
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("thumb.delete"), Glyphs.Delete, delegate { if (MoveToRecycleBin(path)) onClosing(); });
        return menu;
    }

    public static DataObject CreateDragData(string path)
    {
        var data = new DataObject(DataFormats.FileDrop, new[] { path });
        data.SetText(QuotedPath(path));
        return data;
    }

    static string QuotedPath(string path)
    {
        return "\"" + path + "\"";
    }

    public static void Copy(string path)
    {
        if (IsRecording(path))
        {
            ClipboardHelper.SetFile(path);
            return;
        }
        using (var image = new Bitmap(path))
            ClipboardHelper.SetImage(image);
    }

    public static void Open(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    // Screenshots open in Markup, recordings in the default player.
    public static void OpenDefault(string path, AppSettings settings)
    {
        if (IsRecording(path)) Open(path);
        else OpenMarkup(path, settings);
    }

    public static void OpenMarkup(string path, AppSettings settings)
    {
        new MarkupEditorForm(path, settings).Show();
    }

    public static void ShowInFolder(string path)
    {
        Process.Start("explorer.exe", "/select,\"" + path + "\"");
    }

    public static void SaveCopyAs(string path)
    {
        string extension = Path.GetExtension(path);
        using (var dialog = new SaveFileDialog { FileName = Path.GetFileName(path), Filter = "*" + extension + "|*" + extension, InitialDirectory = Path.GetDirectoryName(path) })
        {
            if (dialog.ShowDialog() == DialogResult.OK)
                File.Copy(path, dialog.FileName, true);
        }
    }

    // False when the user cancelled the shell's confirmation.
    public static bool MoveToRecycleBin(string path)
    {
        try
        {
            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        RecentCaptures.Remove(path);
        return true;
    }
}
