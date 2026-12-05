using System;
using System.IO;

static class AppInfo
{
    public const string Name = "Snapshot";

    // The one place to bump the version: the exe's file version, the installer and the release tag all follow it.
    public const string Version = "1.6.0";

    public const string RepositoryOwner = "thanaphatpanmas";
    // The release's installer is <prefix><version>.exe (OutputBaseFilename in the installer script).
    public const string InstallerPrefix = "Snapshot-Setup-";
    public const string RepositoryName = "snapshot";

    public static string RepositoryUrl
    {
        get { return "https://github.com/" + RepositoryOwner + "/" + RepositoryName; }
    }

    public static string SettingsFolder
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Name); }
    }

    public static string SettingsFilePath
    {
        get { return Path.Combine(SettingsFolder, "settings.ini"); }
    }

    public static string CrashLogPath
    {
        get { return Path.Combine(SettingsFolder, "crash.log"); }
    }
}
