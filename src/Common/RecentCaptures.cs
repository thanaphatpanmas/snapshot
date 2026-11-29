using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The last captures this app saved, newest first, capped so the Recent page never has to scan the (unbounded) save folder.
static class RecentCaptures
{
    public const int MaxEntries = 30;

    static readonly object Sync = new object();

    public static event Action Changed;

    public static string FilePath
    {
        get { return Path.Combine(AppInfo.SettingsFolder, "recent.txt"); }
    }

    public static List<string> Load()
    {
        return Load(FilePath);
    }

    public static List<string> Load(string path)
    {
        lock (Sync)
        {
            try
            {
                if (!File.Exists(path)) return new List<string>();
                return File.ReadLines(path).Where(line => line.Length > 0).Take(MaxEntries).ToList();
            }
            catch (IOException) { return new List<string>(); }
            catch (UnauthorizedAccessException) { return new List<string>(); }
        }
    }

    public static void Add(string capturePath)
    {
        Update(FilePath, entries => entries.Insert(0, capturePath));
    }

    public static void Remove(string capturePath)
    {
        Update(FilePath, entries => entries.RemoveAll(entry => string.Equals(entry, capturePath, StringComparison.OrdinalIgnoreCase)));
    }

    // Losing the list is harmless (the files stay in the save folder), so write failures are ignored.
    public static void Update(string path, Action<List<string>> change)
    {
        lock (Sync)
        {
            List<string> entries = Load(path);
            change(entries);
            List<string> kept = entries.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxEntries).ToList();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, kept);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        Action handler = Changed;
        if (handler != null) handler();
    }
}
