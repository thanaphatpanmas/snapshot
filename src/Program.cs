using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    const long MaxCrashLogBytes = 256 * 1024;
    const string ShowHomeSignalName = AppInfo.Name + ".ShowHome";
    const int RestartWaitMilliseconds = 30000;

    // Per-monitor v2 DPI awareness is declared in assets\Snapshot.manifest.
    [STAThread]
    static void Main(string[] args)
    {
        bool isFirstInstance;
        Mutex instanceMutex;
        try
        {
            instanceMutex = new Mutex(true, AppInfo.Name + ".SingleInstance", out isFirstInstance, Elevation.SharedMutexSecurity());
        }
        catch (UnauthorizedAccessException)
        {
            return; // a copy another account started as administrator is running and can't be signalled
        }
        bool createdSignal;
        using (instanceMutex)
        using (var showHomeSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowHomeSignalName, out createdSignal, Elevation.SharedEventSecurity()))
        {
            // A copy restarting this one (as administrator) waits for it to quit.
            if (!isFirstInstance && Elevation.IsRestart(args)) isFirstInstance = WaitForOwnership(instanceMutex);
            // Launching the app again (Start menu, desktop shortcut) brings the running copy's Home window forward.
            if (!isFirstInstance)
            {
                showHomeSignal.Set();
                return;
            }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { ReportCrash(e.Exception, false); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) { ReportCrash(e.ExceptionObject as Exception, true); };

            // "Run as administrator": hand over to an elevated copy; if the prompt is declined, carry on as before.
            if (Elevation.ShouldRestartElevated(SettingsStore.Load().RunAsAdministrator, Elevation.IsElevated, args)
                && Elevation.TryStartElevated(Elevation.RestartArguments(args)))
                return;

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

    // The old copy never releases the mutex, so it is handed over abandoned when that copy exits.
    static bool WaitForOwnership(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(RestartWaitMilliseconds);
        }
        catch (AbandonedMutexException)
        {
            return true;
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
