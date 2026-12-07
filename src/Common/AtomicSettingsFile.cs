using System;
using System.Collections.Generic;
using System.IO;

static class AtomicSettingsFile
{
    public static void Write(string path, IEnumerable<string> lines)
    {
        path = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string staging = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            using (var file = new FileStream(staging, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(file))
            {
                foreach (string line in lines) writer.WriteLine(line);
                writer.Flush();
                file.Flush(true);
            }

            if (!File.Exists(path))
            {
                try
                {
                    File.Move(staging, path);
                    return;
                }
                catch (IOException)
                {
                    // Another writer may have completed the first save.
                    if (!File.Exists(path)) throw;
                }
            }

            File.Replace(staging, path, null);
        }
        finally
        {
            try { File.Delete(staging); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
