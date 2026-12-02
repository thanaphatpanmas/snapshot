using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

// In-app update: download the release's installer, check it against SHA256SUMS.txt, and hand over to it.
// The installer waits for this app to quit, installs over it and starts it again (see the script in installer\).
static class UpdateInstaller
{
    const long MaxInstallerBytes = 100L * 1024 * 1024;
    const int MaxChecksumBytes = 64 * 1024;
    const int TimeoutMilliseconds = 30000;
    const int ErrorCancelled = 1223; // the user said No to the administrator prompt
    // Created by the installer once it is really running (past the administrator prompt); this app quits when it appears.
    public const string UpdatingMutexName = AppInfo.Name + ".Updating";

    // Only an installed copy can be updated in place; a portable exe has no installer to run over it.
    public static bool CanInstall
    {
        get { return File.Exists(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "unins000.exe")); }
    }

    static bool IsAllUsersInstall
    {
        get
        {
            string folder = Path.GetDirectoryName(Application.ExecutablePath) + "\\";
            return new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
                .Select(Environment.GetFolderPath)
                .Any(root => root.Length > 0 && folder.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase));
        }
    }

    // Blocking; call it off the UI thread. Returns the verified installer path; throws when the download is incomplete or doesn't match.
    public static string Download(UpdateChecker.Release release)
    {
        string folder = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-Update");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, release.InstallerName);

        string expected = ExpectedHash(DownloadText(release.ChecksumsUrl), release.InstallerName);
        if (expected == null) throw new InvalidDataException(Loc.T("update.noChecksum"));
        DownloadFile(release.InstallerUrl, path);
        if (!string.Equals(Sha256Of(path), expected, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
            throw new InvalidDataException(Loc.T("update.badChecksum"));
        }
        return path;
    }

    // Blocking; call it off the UI thread. Starts the installer and returns false (the app keeps running) if the administrator
    // prompt was declined or the installer ended before getting going; true once the installer is running and this app should quit.
    public static bool Launch(string installerPath)
    {
        string arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /UPDATE=1 " + (IsAllUsersInstall ? "/ALLUSERS" : "/CURRENTUSER");
        Process setup;
        try
        {
            setup = Process.Start(new ProcessStartInfo(installerPath, arguments) { UseShellExecute = true });
        }
        catch (Win32Exception error)
        {
            if (error.NativeErrorCode == ErrorCancelled) return false;
            throw;
        }
        using (setup)
        {
            // Inno Setup asks for administrator rights itself (for an all-users install); wait until it is past that point.
            Stopwatch waited = Stopwatch.StartNew();
            while (waited.Elapsed < TimeSpan.FromMinutes(5))
            {
                if (IsUpdatingMutexPresent()) return true;
                if (setup.WaitForExit(250)) return IsUpdatingMutexPresent();
            }
            return false;
        }
    }

    public static string ExpectedHash(string checksums, string fileName)
    {
        foreach (string line in checksums.Split('\n'))
        {
            string[] parts = line.Trim().Split(new[] { ' ', '\t', '*' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[1].Equals(fileName, StringComparison.OrdinalIgnoreCase) && parts[0].Length == 64 && parts[0].All(Uri.IsHexDigit))
                return parts[0].ToLowerInvariant();
        }
        return null;
    }

    public static string Sha256Of(string path)
    {
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
            return string.Concat(sha.ComputeHash(stream).Select(value => value.ToString("x2", CultureInfo.InvariantCulture)));
    }

    // An installer started elevated creates the mutex under the administrator's rights; being refused access still proves it exists.
    static bool IsUpdatingMutexPresent()
    {
        Mutex mutex;
        try
        {
            if (!Mutex.TryOpenExisting(UpdatingMutexName, out mutex)) return false;
            mutex.Dispose();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }

    static HttpWebResponse Get(string url)
    {
        if (!url.StartsWith(UpdateChecker.DownloadUrlPrefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unexpected download location");
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(url);
        request.UserAgent = AppInfo.Name + "-Update";
        request.Timeout = TimeoutMilliseconds;
        request.ReadWriteTimeout = TimeoutMilliseconds;
        // GitHub answers with a redirect to its download host; every hop stays on HTTPS.
        request.AllowAutoRedirect = true;
        var response = (HttpWebResponse)request.GetResponse();
        if (response.ResponseUri.Scheme != Uri.UriSchemeHttps)
        {
            response.Dispose();
            throw new InvalidDataException("Insecure download location");
        }
        return response;
    }

    static string DownloadText(string url)
    {
        using (HttpWebResponse response = Get(url))
        using (var reader = new StreamReader(response.GetResponseStream()))
        {
            var buffer = new char[MaxChecksumBytes];
            int length = reader.ReadBlock(buffer, 0, buffer.Length);
            return new string(buffer, 0, length);
        }
    }

    static void DownloadFile(string url, string path)
    {
        using (HttpWebResponse response = Get(url))
        using (Stream source = response.GetResponseStream())
        using (var target = new FileStream(path, FileMode.Create, FileAccess.Write))
        {
            var buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;
                if (total > MaxInstallerBytes) throw new InvalidDataException("Download is larger than expected");
                target.Write(buffer, 0, read);
            }
        }
    }
}
