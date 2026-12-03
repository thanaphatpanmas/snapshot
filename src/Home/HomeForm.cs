using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

enum HomePage
{
    Capture,
    Recent,
    Settings
}

// The main window: a navigation pane on the left and one page at a time on the right. Closing it leaves the app running in the tray.
class HomeForm : ThemedForm
{
    const int PaneWidth = 232;

    readonly IHomeHost host;
    readonly Panel pane = new Panel { Dock = DockStyle.Left };
    readonly Panel content = new Panel { Dock = DockStyle.Fill };
    readonly Dictionary<HomePage, ThemedButton> navButtons = new Dictionary<HomePage, ThemedButton>();
    readonly Action recentChanged;
    HomePage currentPage;
    Control currentView;

    public HomeForm(IHomeHost host)
    {
        this.host = host;
        Text = AppInfo.Name;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(DisplayScale.Scale(1000), DisplayScale.Scale(680));
        MinimumSize = new Size(DisplayScale.Scale(760), DisplayScale.Scale(520));

        pane.Width = DisplayScale.Scale(PaneWidth);
        pane.BackColor = Theme.Background;
        pane.Padding = new Padding(DisplayScale.Scale(8), DisplayScale.Scale(12), DisplayScale.Scale(8), DisplayScale.Scale(12));
        content.BackColor = Theme.Background;
        Controls.Add(content);
        Controls.Add(pane);
        BuildPane();

        // The recent list changes while a capture is saved; rebuild after the current event finishes.
        recentChanged = delegate { if (currentPage == HomePage.Recent && IsHandleCreated) BeginInvoke(new Action(RefreshPage)); };
        RecentCaptures.Changed += recentChanged;
        ShowPage(HomePage.Capture);
    }

    public HomePage CurrentPage { get { return currentPage; } }

    public void ShowPage(HomePage page)
    {
        currentPage = page;
        foreach (KeyValuePair<HomePage, ThemedButton> entry in navButtons)
            entry.Value.IsSelected = entry.Key == page;

        Control previous = currentView;
        currentView = CreatePage(page);
        currentView.Dock = DockStyle.Fill;
        content.Controls.Add(currentView);
        if (previous != null)
        {
            content.Controls.Remove(previous);
            previous.Dispose();
        }
    }

    // Rebuilds the visible page from the current settings (after a change made elsewhere, e.g. the tray menu).
    public void RefreshPage()
    {
        if (IsDisposed) return;
        if (currentPage == HomePage.Settings && currentView != null && currentView.ContainsFocus) return; // don't yank the page the user is editing
        ShowPage(currentPage);
    }

    // Texts change with the language, so the whole window is rebuilt.
    public void RebuildForLanguage()
    {
        pane.Controls.Clear();
        navButtons.Clear();
        BuildPane();
        ShowPage(currentPage);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) RecentCaptures.Changed -= recentChanged;
        base.Dispose(disposing);
    }

    Control CreatePage(HomePage page)
    {
        switch (page)
        {
            case HomePage.Recent:
                return new RecentPage(host);
            case HomePage.Settings:
                return new SettingsPage(host.Settings, host.ApplySettings, host.SetHotkeyEditing, host.SetRunAsAdministrator, host.CheckForUpdates);
            default:
                return new CapturePage(host);
        }
    }

    void BuildPane()
    {
        // Docking runs from the last-added control, so whatever is added last sits nearest its edge.
        AddNavButton(HomePage.Settings, Glyphs.Settings, "settings.title", DockStyle.Bottom);
        var version = new Label
        {
            Text = AppInfo.Name + " " + AppInfo.Version,
            Font = Theme.Caption,
            ForeColor = Theme.SecondaryText,
            Dock = DockStyle.Bottom,
            Height = DisplayScale.Scale(24),
            Padding = new Padding(DisplayScale.Scale(12), 0, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pane.Controls.Add(version);

        AddNavButton(HomePage.Recent, Glyphs.History, "home.recent", DockStyle.Top);
        AddNavButton(HomePage.Capture, Glyphs.Camera, "home.capture", DockStyle.Top);

        var brand = new Label
        {
            Text = AppInfo.Name,
            Font = Theme.Subtitle,
            ForeColor = Theme.Text,
            Dock = DockStyle.Top,
            Height = DisplayScale.Scale(52),
            Padding = new Padding(DisplayScale.Scale(12), 0, 0, DisplayScale.Scale(8)),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pane.Controls.Add(brand);
    }

    void AddNavButton(HomePage page, string glyph, string textKey, DockStyle dock)
    {
        var button = new ThemedButton
        {
            Text = Loc.T(textKey),
            Glyph = glyph,
            Look = ButtonLook.Subtle,
            ShowsSelectionBar = true,
            Dock = dock,
            Height = DisplayScale.Scale(40),
            IsSelected = page == currentPage
        };
        button.Click += delegate { ShowPage(page); };
        navButtons[page] = button;
        pane.Controls.Add(button);
        // A thin spacer keeps the buttons from touching.
        pane.Controls.Add(new Panel { Dock = dock, Height = DisplayScale.Scale(2), BackColor = Theme.Background });
    }
}
