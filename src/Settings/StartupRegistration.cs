using Microsoft.Win32;
using System.Windows.Forms;

// The registry is the single source of truth for "run at startup"; it is deliberately not duplicated in the settings file.
static class StartupRegistration
{
    const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string StartupArgument = "--startup";

    public static bool IsEnabled
    {
        get
        {
            using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath))
                return runKey != null && runKey.GetValue(AppInfo.Name) != null;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using (RegistryKey runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath))
        {
            if (enabled) runKey.SetValue(AppInfo.Name, CommandLine);
            else runKey.DeleteValue(AppInfo.Name, false);
        }
    }

    static string CommandLine
    {
        get { return "\"" + Application.ExecutablePath + "\" " + StartupArgument; }
    }

    // Entries written by 1.0.0 lack --startup, so the Home window would open at every sign-in; fix ours, never another copy's.
    public static void RefreshIfOutdated()
    {
        using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
        {
            var current = runKey == null ? null : runKey.GetValue(AppInfo.Name) as string;
            if (current == null || current == CommandLine) return;
            if (current.Trim('"').Equals(Application.ExecutablePath, System.StringComparison.OrdinalIgnoreCase))
                runKey.SetValue(AppInfo.Name, CommandLine);
        }
    }
}
