using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;

// Asks GitHub for the latest release, only when the user clicks "Check for Updates"; nothing is sent besides the request itself.
// The release lists the installer and SHA256SUMS.txt that UpdateInstaller downloads.
static class UpdateChecker
{
    const int TimeoutMilliseconds = 10000;
    const int MaxResponseBytes = 1024 * 1024;

    public class Release
    {
        public Version Version;
        public string PageUrl;
        public string InstallerName;     // null when the release has no installer (then only the page can be offered)
        public string InstallerUrl;
        public string ChecksumsUrl;
    }

    // Downloads are only ever taken from this repository's own release files.
    public static string DownloadUrlPrefix
    {
        get { return AppInfo.RepositoryUrl + "/releases/download/"; }
    }

    static string LatestReleaseApiUrl
    {
        get { return "https://api.github.com/repos/" + AppInfo.RepositoryOwner + "/" + AppInfo.RepositoryName + "/releases/latest"; }
    }

    // Blocking; call it off the UI thread. Returns null when the repository has no release yet.
    public static Release FetchLatest()
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
        request.UserAgent = AppInfo.Name + "-UpdateCheck"; // GitHub rejects requests without one
        request.Accept = "application/vnd.github+json";
        request.Timeout = TimeoutMilliseconds;
        request.ReadWriteTimeout = TimeoutMilliseconds;
        try
        {
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                var buffer = new char[MaxResponseBytes];
                int length = reader.ReadBlock(buffer, 0, buffer.Length);
                return ParseRelease(new string(buffer, 0, length));
            }
        }
        catch (WebException error)
        {
            var response = error.Response as HttpWebResponse;
            if (response != null && response.StatusCode == HttpStatusCode.NotFound) return null;
            throw;
        }
    }

    public static Release ParseRelease(string json)
    {
        var fields = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
        object tag, url;
        if (fields == null || !fields.TryGetValue("tag_name", out tag) || !fields.TryGetValue("html_url", out url)) return null;
        Version version = ParseTag(tag as string);
        string pageUrl = url as string;
        // Only ever open a page on this project's own GitHub repository.
        if (version == null || pageUrl == null || !pageUrl.StartsWith(AppInfo.RepositoryUrl + "/", StringComparison.OrdinalIgnoreCase)) return null;
        var release = new Release { Version = version, PageUrl = pageUrl };

        object assets;
        // JavaScriptSerializer hands JSON arrays back as an ArrayList.
        if (fields.TryGetValue("assets", out assets) && assets is System.Collections.IEnumerable && !(assets is string))
        {
            string installerName = AppInfo.InstallerPrefix + version.ToString(3) + ".exe";
            foreach (object asset in (System.Collections.IEnumerable)assets)
            {
                var entry = asset as Dictionary<string, object>;
                if (entry == null) continue;
                string name = entry.ContainsKey("name") ? entry["name"] as string : null;
                string downloadUrl = entry.ContainsKey("browser_download_url") ? entry["browser_download_url"] as string : null;
                if (name == null || downloadUrl == null || !downloadUrl.StartsWith(DownloadUrlPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                if (name.Equals(installerName, StringComparison.OrdinalIgnoreCase)) { release.InstallerName = name; release.InstallerUrl = downloadUrl; }
                else if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase)) release.ChecksumsUrl = downloadUrl;
            }
        }
        // Installing without a checksum to compare against is not offered.
        if (release.InstallerUrl == null || release.ChecksumsUrl == null) release.InstallerName = release.InstallerUrl = release.ChecksumsUrl = null;
        return release;
    }

    // Accepts "v1.2.3" or "1.2.3"; anything after a '-' (pre-release label) is ignored.
    public static Version ParseTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return null;
        string text = tag.TrimStart('v', 'V');
        int dash = text.IndexOf('-');
        if (dash >= 0) text = text.Substring(0, dash);
        Version version;
        if (!Version.TryParse(text, out version)) return null;
        // "1.2" and "1.2.0" must compare equal, so missing parts become 0.
        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }

    public static bool IsNewerThanCurrent(Release release)
    {
        return release != null && release.Version > ParseTag(AppInfo.Version);
    }
}
