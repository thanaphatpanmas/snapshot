using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

// Owns everything that lives for the whole session: tray icon and menu, global hotkeys, settings, and the Home window.
class TrayApplicationContext : ApplicationContext, IHomeHost
{
    const int MenuClosingDelayMilliseconds = 250;
    const int HomeMinimizeDelayMilliseconds = 300;
    const int NotificationMilliseconds = 5000;
    static readonly int[] TimerChoices = { 0, 3, 5, 10 };

    readonly HotkeyWindow hotkeys = new HotkeyWindow();
    readonly NotifyIcon trayIcon = new NotifyIcon();
    readonly Icon idleIcon = TrayIcons.CreateIdle();
    readonly Icon recordingIcon = TrayIcons.CreateRecording();
    readonly CaptureController controller;
    AppSettings settings;
    ToolStripMenuItem recordItem;
    HomeForm home;
    bool isEditingHotkeys;
    bool hasExplainedTray;
    bool isUpdating;

    // Left-click opens the same menu as right-click through NotifyIcon's own handler, so Windows still opens and closes it.
    internal static readonly System.Reflection.MethodInfo ShowTrayMenu = typeof(NotifyIcon).GetMethod("ShowContextMenu", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

    public TrayApplicationContext(bool showHome)
    {
        settings = SettingsStore.Load();
        Loc.Language = settings.Language;
        Theme.Choice = settings.Theme;
        Theme.Refresh();
        controller = new CaptureController(settings, ShowNotification);
        controller.RecordingStateChanged += OnRecordingStateChanged;

        trayIcon.Icon = idleIcon;
        trayIcon.Text = TrayTitle;
        trayIcon.MouseClick += (sender, e) => { if (e.Button == MouseButtons.Left) ShowTrayMenu.Invoke(trayIcon, null); };
        RebuildMenu();
        trayIcon.Visible = true;
        RegisterHotkeys();
        StartupRegistration.RefreshIfOutdated();
        if (showHome) ShowHome(null);
    }

    public AppSettings Settings { get { return settings; } }

    public bool IsRecording { get { return controller.IsRecording; } }

    protected override void ExitThreadCore()
    {
        if (home != null) home.Dispose();
        trayIcon.Visible = false;
        trayIcon.Dispose();
        hotkeys.Dispose();
        controller.Shutdown();
        idleIcon.Dispose();
        recordingIcon.Dispose();
        base.ExitThreadCore();
    }

    // Opens (or brings back) the Home window, optionally on a given page.
    public void ShowHome(HomePage? page)
    {
        if (home == null || home.IsDisposed)
        {
            DisplayScale.UseDisplayAt(Cursor.Position); // it opens centred on the display with the pointer
            CreateHome();
        }
        if (page.HasValue && home.CurrentPage != page.Value) home.ShowPage(page.Value);
        if (home.WindowState == FormWindowState.Minimized) home.WindowState = FormWindowState.Normal;
        home.Show();
        home.Activate();
    }

    HomeForm CreateHome()
    {
        var form = new HomeForm(this);
        home = form;
        form.FormClosed += delegate { if (home == form) OnHomeClosed(); };
        form.ScaleChanged += ReplaceHome;
        return form;
    }

    // Sizes and colours are fixed when a window is built, so a new theme or a display with another scale gets a new
    // Home window in the same place, on the same page.
    void ReplaceHome()
    {
        HomeForm old = home;
        if (old == null || old.IsDisposed) return;
        DisplayScale.UseDpi(NativeMethods.GetDpiForWindow(old.Handle));
        float ratio = DisplayScale.Factor / old.LayoutFactor;
        Rectangle bounds = old.WindowState == FormWindowState.Normal ? old.Bounds : old.RestoreBounds;

        HomeForm form = CreateHome();
        form.StartPosition = FormStartPosition.Manual;
        form.Bounds = new Rectangle(bounds.Location, new Size((int)(bounds.Width * ratio), (int)(bounds.Height * ratio)));
        if (old.WindowState == FormWindowState.Maximized) form.WindowState = FormWindowState.Maximized;
        form.ShowPage(old.CurrentPage);
        form.Show();
        old.Close();
        form.Activate();
    }

    void OnHomeClosed()
    {
        home = null;
        if (isEditingHotkeys) SetHotkeyEditing(false); // a shortcut box that had focus never got its LostFocus
        if (hasExplainedTray) return;
        hasExplainedTray = true;
        ShowNotification(AppInfo.Name, Loc.T("notify.stillRunning"));
    }

    void RegisterHotkeys()
    {
        var conflicts = new List<string>();
        foreach (CaptureAction action in AppSettings.AllActions)
        {
            CaptureAction capturedAction = action;
            Hotkey hotkey = settings.GetHotkey(action);
            if (!hotkeys.Register(hotkey, delegate { controller.Capture(capturedAction); }))
                conflicts.Add(hotkey.ToString());
        }
        if (conflicts.Count > 0)
            ShowNotification(AppInfo.Name, string.Format(Loc.T("notify.hotkeyConflict"), string.Join(", ", conflicts.ToArray())));
    }

    void ShowNotification(string title, string message)
    {
        trayIcon.ShowBalloonTip(NotificationMilliseconds, title, message, ToolTipIcon.Info);
    }

    void RebuildMenu()
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        ToolStripMenuItem openItem = ThemedMenu.AddItem(menu.Items, Loc.T("menu.open"), Glyphs.Camera, delegate { ShowHome(null); });
        openItem.Font = Theme.BodyStrong;
        menu.Items.Add(new ToolStripSeparator());
        foreach (CaptureAction action in AppSettings.AllActions)
            menu.Items.Add(CreateActionItem(action));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(CreateTimerMenu());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.openFolder"), Glyphs.Folder, delegate { OpenSaveFolder(); });
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.settings"), Glyphs.Settings, delegate { ShowHome(HomePage.Settings); });
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.checkUpdates"), Glyphs.Sync, delegate { CheckForUpdates(); });
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.exit"), Glyphs.Close, delegate { ExitThread(); });

        ContextMenuStrip previous = trayIcon.ContextMenuStrip;
        trayIcon.ContextMenuStrip = menu;
        if (previous != null) previous.Dispose();
        UpdateRecordingState(controller.IsRecording);
    }

    // A menu must not be disposed from inside its own click handler, so rebuilds triggered by a click wait a moment.
    void RebuildMenuLater()
    {
        SynchronizationContext.Current.Post(delegate { RebuildMenu(); }, null);
    }

    ToolStripMenuItem CreateActionItem(CaptureAction action)
    {
        ToolStripMenuItem item = ThemedMenu.CreateItem(Loc.T("action." + action), Glyphs.For(action), delegate { CaptureAfterMenuCloses(action); });
        item.ShortcutKeyDisplayString = settings.GetHotkey(action).ToString();
        if (action == CaptureAction.Record) recordItem = item;
        return item;
    }

    ToolStripMenuItem CreateTimerMenu()
    {
        ToolStripMenuItem timerMenu = ThemedMenu.CreateItem(Loc.T("menu.timer"), Glyphs.Timer, null);
        foreach (int seconds in TimerChoices)
        {
            int chosenSeconds = seconds;
            string text = seconds == 0 ? Loc.T("menu.timer.off") : string.Format(Loc.T("menu.timer.seconds"), seconds);
            ToolStripMenuItem item = ThemedMenu.AddItem(timerMenu.DropDownItems, text, null, delegate { SetTimerDelay(chosenSeconds); });
            item.Checked = settings.DelaySeconds == seconds;
        }
        return timerMenu;
    }

    // Waits so the closing menu is gone before the screen is frozen.
    void CaptureAfterMenuCloses(CaptureAction action)
    {
        RunAfter(MenuClosingDelayMilliseconds, delegate { controller.Capture(action); });
    }

    // The Home window gets out of the way first, and comes back afterwards unless a recording is running.
    public void CaptureFromHome(CaptureAction action)
    {
        HomeForm window = home;
        if (window != null) window.WindowState = FormWindowState.Minimized;
        RunAfter(HomeMinimizeDelayMilliseconds, delegate
        {
            controller.Capture(action);
            if (window == null || window.IsDisposed || controller.IsRecording) return;
            window.WindowState = FormWindowState.Normal;
            window.RefreshPage();
        });
    }

    static void RunAfter(int milliseconds, Action action)
    {
        var delay = new System.Windows.Forms.Timer { Interval = milliseconds };
        delay.Tick += delegate
        {
            delay.Stop();
            delay.Dispose();
            action();
        };
        delay.Start();
    }

    void SetTimerDelay(int seconds)
    {
        AppSettings changed = settings.Clone();
        changed.DelaySeconds = seconds;
        ApplySettings(changed);
        if (home != null) home.RefreshPage();
    }

    public void OpenSaveFolder()
    {
        Directory.CreateDirectory(settings.SaveFolder);
        Process.Start(new ProcessStartInfo(settings.SaveFolder) { UseShellExecute = true });
    }

    public void ApplySettings(AppSettings changed)
    {
        AppSettings previous = settings;
        settings = changed;
        controller.Settings = settings;
        SaveSettings();
        RebuildMenuLater();

        bool hotkeysChanged = AppSettings.AllActions.Any(action => !previous.GetHotkey(action).Equals(changed.GetHotkey(action)));
        if (hotkeysChanged && !isEditingHotkeys)
        {
            hotkeys.UnregisterAll();
            RegisterHotkeys();
        }
        if (previous.Theme != changed.Theme)
        {
            Theme.Choice = changed.Theme;
            Theme.Refresh();
            if (home != null) SynchronizationContext.Current.Post(delegate { ReplaceHome(); }, null);
        }
        if (previous.Language != changed.Language)
        {
            Loc.Language = changed.Language;
            if (home != null) SynchronizationContext.Current.Post(delegate { if (home != null) home.RebuildForLanguage(); }, null);
        }
    }

    // Global hotkeys would fire instead of being typed into a shortcut box, so they are released while one has focus.
    public void SetHotkeyEditing(bool isEditing)
    {
        isEditingHotkeys = isEditing;
        hotkeys.UnregisterAll();
        if (!isEditing) RegisterHotkeys();
    }

    // Turning it on restarts Snapshot as administrator; returns the setting as it now stands, off again if the prompt was declined.
    public bool SetRunAsAdministrator(bool enabled)
    {
        AppSettings changed = settings.Clone();
        changed.RunAsAdministrator = enabled;
        ApplySettings(changed);
        bool isElevated = Elevation.IsElevated;
        if (!enabled)
        {
            if (isElevated) ShowNotification(AppInfo.Name, Loc.T("notify.adminOffNextStart"));
            return false;
        }
        if (isElevated) return true;
        if (Elevation.TryStartElevated(Elevation.RestartArgument))
        {
            // Called from the switch's own event; quit once it has returned.
            SynchronizationContext.Current.Post(delegate { ExitThread(); }, null);
            return true;
        }
        changed = settings.Clone();
        changed.RunAsAdministrator = false;
        ApplySettings(changed);
        return false;
    }

    void SaveSettings()
    {
        try
        {
            SettingsStore.Save(settings);
        }
        catch (IOException error)
        {
            ShowNotification(Loc.T("notify.error"), error.Message);
        }
        catch (UnauthorizedAccessException error)
        {
            ShowNotification(Loc.T("notify.error"), error.Message);
        }
    }

    static string TrayTitle
    {
        get { return AppInfo.Name + " " + AppInfo.Version; }
    }

    public void CheckForUpdates()
    {
        Task.Factory.StartNew(() => UpdateChecker.FetchLatest())
            .ContinueWith(task => ShowUpdateResult(task), TaskScheduler.FromCurrentSynchronizationContext());
    }

    void ShowUpdateResult(Task<UpdateChecker.Release> task)
    {
        if (task.IsFaulted)
        {
            ShowNotification(Loc.T("update.failed"), task.Exception.GetBaseException().Message);
            return;
        }
        UpdateChecker.Release release = task.Result;
        if (!UpdateChecker.IsNewerThanCurrent(release))
        {
            ShowNotification(AppInfo.Name, string.Format(Loc.T("update.upToDate"), AppInfo.Version));
            return;
        }
        bool canInstall = UpdateInstaller.CanInstall && release.InstallerUrl != null;
        string question = string.Format(Loc.T(canInstall ? "update.availableInstall" : "update.available"), release.Version, AppInfo.Version);
        if (MessageBox.Show(question, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
        if (canInstall) InstallUpdate(release);
        else Process.Start(new ProcessStartInfo(release.PageUrl) { UseShellExecute = true });
    }

    // Download and verification happen in the background; the app quits only once the installer is under way.
    void InstallUpdate(UpdateChecker.Release release)
    {
        if (isUpdating) return;
        isUpdating = true;
        ShowNotification(AppInfo.Name, string.Format(Loc.T("update.downloading"), release.Version));
        Task.Factory.StartNew(() => UpdateInstaller.Launch(UpdateInstaller.Download(release)))
            .ContinueWith(task =>
            {
                isUpdating = false;
                if (task.IsFaulted) ShowNotification(Loc.T("update.failed"), task.Exception.GetBaseException().Message);
                else if (task.Result) ExitThread();
                else ShowNotification(AppInfo.Name, Loc.T("update.cancelled"));
            }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void UpdateRecordingState(bool isRecording)
    {
        trayIcon.Icon = isRecording ? recordingIcon : idleIcon;
        trayIcon.Text = isRecording ? string.Format(Loc.T("tray.recording"), settings.GetHotkey(CaptureAction.Record)) : TrayTitle;
        if (recordItem != null)
        {
            recordItem.Text = Loc.T(isRecording ? "action.StopRecording" : "action.Record");
            recordItem.Tag = isRecording ? Glyphs.Stop : Glyphs.Record;
        }
    }

    void OnRecordingStateChanged(bool isRecording)
    {
        UpdateRecordingState(isRecording);
        if (home != null && home.CurrentPage == HomePage.Capture) home.RefreshPage(); // Record tile ↔ Stop tile
    }
}
