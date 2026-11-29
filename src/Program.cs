using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    const long MaxCrashLogBytes = 256 * 1024;
    const string ShowHomeSignalName = AppInfo.Name + ".ShowHome";

    // Per-monitor v2 DPI awareness is declared in assets\Snapshot.manifest.
    [STAThread]
    static void Main(string[] args)
    {
        bool isFirstInstance;
        using (new Mutex(true, AppInfo.Name + ".SingleInstance", out isFirstInstance))
        using (var showHomeSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowHomeSignalName))
        {
            // Launching the app again (Start menu, desktop shortcut) brings the running copy's Home window forward.
            if (!isFirstInstance)
            {
                showHomeSignal.Set();
                return;
            }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { ReportCrash(e.Exception, false); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) { ReportCrash(e.ExceptionObject as Exception, true); };

            Application.EnableVisualStyles();
            // Background work (OCR, recording) reports back through this context, so it must exist before the first capture.
            var uiContext = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(uiContext);
            // Started by Windows at sign-in: stay quietly in the tray.
            bool isStartup = args.Any(argument => argument.Equals(StartupRegistration.StartupArgument, StringComparison.OrdinalIgnoreCase));
            var tray = new TrayApplicationContext(!isStartup);
            ThreadPool.RegisterWaitForSingleObject(showHomeSignal, delegate { uiContext.Post(delegate { tray.ShowHome(null); }, null); }, null, Timeout.Infinite, false);
            Application.Run(tray);
        }
    }

    // A tray app that dies silently just vanishes, so every unexpected error is logged and shown.
    static void ReportCrash(Exception error, bool isFatal)
    {
        string details = error == null ? "Unknown error" : error.ToString();
        try
        {
            Directory.CreateDirectory(AppInfo.SettingsFolder);
            var log = new FileInfo(AppInfo.CrashLogPath);
            if (log.Exists && log.Length > MaxCrashLogBytes) log.Delete();
            File.AppendAllText(AppInfo.CrashLogPath, string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1} {2} on {3}{4}{5}{4}{4}",
                DateTime.Now, AppInfo.Name, AppInfo.Version, Environment.OSVersion.VersionString, Environment.NewLine, details));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        string message = string.Format(Loc.T(isFatal ? "crash.fatal" : "crash.recovered"), error == null ? string.Empty : error.Message, AppInfo.CrashLogPath, AppInfo.RepositoryUrl + "/issues");
        MessageBox.Show(message, AppInfo.Name, MessageBoxButtons.OK, isFatal ? MessageBoxIcon.Error : MessageBoxIcon.Warning);
    }
}
