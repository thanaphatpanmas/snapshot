using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// The Settings page of the Home window. Like Windows Settings, every change is applied as soon as it is valid; there is no OK button.
class SettingsPage : StackPanel
{
    static readonly int[] DelayChoices = { 0, 3, 5, 10 };
    const int WideEditor = 260;
    const int NarrowEditor = 160;
    const int NumberEditor = 90;

    readonly AppSettings working;
    readonly Action<AppSettings> apply;
    readonly Action<bool> hotkeyEditingChanged;
    readonly Func<bool, bool> setRunAsAdministrator;
    bool isLoading;

    readonly ThemedButton browseButton = new ThemedButton();
    readonly TextBox templateBox = new TextBox();
    readonly ThemedComboBox formatBox = new ThemedComboBox();
    readonly NumberBox jpegQualityBox = new NumberBox { Minimum = 1, Maximum = 100 };
    readonly ThemedComboBox languageBox = new ThemedComboBox();
    readonly ThemedComboBox themeBox = new ThemedComboBox();
    readonly ThemedComboBox leftClickBox = new ThemedComboBox { FitDropDownWidth = true };
    readonly ToggleSwitch startupSwitch = new ToggleSwitch();
    readonly ToggleSwitch adminSwitch = new ToggleSwitch();
    readonly ToggleSwitch cursorSwitch = new ToggleSwitch();
    readonly ToggleSwitch magnifierSwitch = new ToggleSwitch();
    readonly ToggleSwitch shutterSwitch = new ToggleSwitch();
    readonly ToggleSwitch clipboardSwitch = new ToggleSwitch();
    readonly ThemedComboBox thumbnailDurationBox = new ThemedComboBox();
    readonly ThemedComboBox delayBox = new ThemedComboBox();
    readonly ThemedComboBox recordFormatBox = new ThemedComboBox();
    readonly NumberBox framesPerSecondBox = new NumberBox { Minimum = 1, Maximum = 30 };
    readonly NumberBox maxSecondsBox = new NumberBox { Minimum = 1, Maximum = 600 };
    readonly Dictionary<CaptureAction, HotkeyBox> hotkeyBoxes = new Dictionary<CaptureAction, HotkeyBox>();
    readonly Dictionary<CaptureAction, SettingCard> hotkeyCards = new Dictionary<CaptureAction, SettingCard>();
    readonly List<int> delayValues;
    SettingCard folderCard;
    SettingCard templateCard;
    SettingCard jpegQualityCard;

    public SettingsPage(AppSettings current, Action<AppSettings> apply, Action<bool> hotkeyEditingChanged, Func<bool, bool> setRunAsAdministrator, Action checkForUpdates)
    {
        working = current.Clone();
        this.apply = apply;
        this.hotkeyEditingChanged = hotkeyEditingChanged;
        this.setRunAsAdministrator = setRunAsAdministrator;
        delayValues = DelayChoices.Concat(new[] { working.DelaySeconds }).Distinct().OrderBy(seconds => seconds).ToList();
        Padding = new Padding(DisplayScale.Scale(32), DisplayScale.Scale(24), DisplayScale.Scale(32), DisplayScale.Scale(32));
        MaxContentWidth = 900;

        isLoading = true;
        Controls.Add(TextLabels.Title(Loc.T("settings.title")));
        AddGeneralSection();
        AddCaptureSection();
        AddHotkeySection();
        AddRecordingSection();
        AddAboutSection(checkForUpdates);
        LoadValues();
        isLoading = false;
    }

    void AddGeneralSection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.general")));

        browseButton.Text = Loc.T("settings.browse");
        browseButton.Size = browseButton.GetPreferredSize(System.Drawing.Size.Empty);
        browseButton.Click += delegate { BrowseForFolder(); };
        folderCard = AddCard(Glyphs.Folder, "settings.saveFolder", working.SaveFolder, browseButton);
        folderCard.IsDescriptionPath = true;

        templateCard = AddCard(Glyphs.Text, "settings.fileName", string.Empty, Frame(templateBox, WideEditor));
        templateBox.TextChanged += delegate { UpdatePreview(); Apply(); };

        formatBox.Items.AddRange(new object[] { "PNG", "JPG", "BMP" });
        AddCard(Glyphs.Picture, "settings.format", null, Sized(formatBox, NarrowEditor));
        formatBox.SelectedIndexChanged += delegate
        {
            jpegQualityBox.Enabled = formatBox.SelectedIndex == (int)ImageFileFormat.Jpg;
            if (jpegQualityCard != null) jpegQualityCard.Invalidate();
            UpdatePreview();
            Apply();
        };

        jpegQualityCard = AddCard(Glyphs.Sliders, "settings.jpegQuality", Loc.T("settings.jpegQualityHint"), Frame(jpegQualityBox, NumberEditor));
        jpegQualityBox.ValueChanged += delegate { Apply(); };

        languageBox.Items.AddRange(new object[] { "English", "ไทย" });
        AddCard(Glyphs.Globe, "settings.language", null, Sized(languageBox, NarrowEditor));
        languageBox.SelectedIndexChanged += delegate { Apply(); };

        themeBox.Items.AddRange(new object[] { Loc.T("settings.themeSystem"), Loc.T("settings.themeLight"), Loc.T("settings.themeDark") });
        AddCard(Glyphs.Palette, "settings.theme", Loc.T("settings.themeHint"), Sized(themeBox, NarrowEditor));
        themeBox.SelectedIndexChanged += delegate { Apply(); };

        // Same order as LeftClickAction.
        leftClickBox.Items.AddRange(new object[] { Loc.T("settings.leftClickDialog"), Loc.T("settings.leftClickMenu") });
        AddCard(Glyphs.Mouse, "settings.leftClick", Loc.T("settings.leftClickHint"), Sized(leftClickBox, WideEditor));
        leftClickBox.SelectedIndexChanged += delegate { Apply(); };

        AddCard(Glyphs.Power, "settings.startup", null, startupSwitch);
        startupSwitch.CheckedChanged += delegate { if (!isLoading) StartupRegistration.SetEnabled(startupSwitch.Checked); };

        AddCard(Glyphs.Shield, "settings.runAsAdmin", Loc.T("settings.runAsAdminHint"), adminSwitch);
        adminSwitch.CheckedChanged += delegate { if (!isLoading) SetRunAsAdministrator(); };
    }

    void AddCaptureSection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.capture")));
        AddSwitchCard(Glyphs.Pointer, "settings.includeCursor", null, cursorSwitch);
        AddSwitchCard(Glyphs.Zoom, "settings.magnifier", Loc.T("settings.magnifierHint"), magnifierSwitch);
        AddSwitchCard(Glyphs.Volume, "settings.shutter", null, shutterSwitch);
        AddSwitchCard(Glyphs.Copy, "settings.clipboard", null, clipboardSwitch);

        foreach (int seconds in AppSettings.ThumbnailDurationChoices)
            thumbnailDurationBox.Items.Add(seconds == 0 ? Loc.T("settings.thumbnailUntilDismissed") : string.Format(Loc.T("menu.timer.seconds"), seconds));
        thumbnailDurationBox.AccessibleName = Loc.T("settings.thumbnailDuration");
        AddCard(Glyphs.Picture, "settings.thumbnailDuration", null, Sized(thumbnailDurationBox, NarrowEditor));
        thumbnailDurationBox.SelectedIndexChanged += delegate { Apply(); };

        foreach (int seconds in delayValues)
            delayBox.Items.Add(seconds == 0 ? Loc.T("menu.timer.off") : string.Format(Loc.T("menu.timer.seconds"), seconds));
        AddCard(Glyphs.Timer, "settings.timer", null, Sized(delayBox, NarrowEditor));
        delayBox.SelectedIndexChanged += delegate { Apply(); };
    }

    void AddHotkeySection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.hotkeys")));
        Controls.Add(TextLabels.Note(Loc.T("settings.hotkeysHint")));
        foreach (CaptureAction action in AppSettings.AllActions)
        {
            var box = new HotkeyBox();
            box.GotFocus += delegate { hotkeyEditingChanged(true); };
            box.LostFocus += delegate { hotkeyEditingChanged(false); };
            box.TextChanged += delegate { Apply(); };
            hotkeyBoxes[action] = box;
            hotkeyCards[action] = AddCard(Glyphs.For(action), "action." + action, null, Frame(box, NarrowEditor + 20));
        }

        var resetButton = new ThemedButton { Text = Loc.T("settings.hotkeysReset") };
        resetButton.Size = resetButton.GetPreferredSize(System.Drawing.Size.Empty);
        resetButton.Click += delegate { ResetHotkeys(); };
        AddCard(Glyphs.Undo, "settings.hotkeysResetTitle", null, resetButton);
    }

    void AddRecordingSection()
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.tab.recording")));
        bool hasFfmpeg = FfmpegEncoder.FindOnPath() != null;
        recordFormatBox.Items.Add("GIF");
        if (hasFfmpeg) recordFormatBox.Items.Add("MP4");
        AddCard(Glyphs.Video, "settings.recordFormat", hasFfmpeg ? null : Loc.T("settings.ffmpegMissing"), Sized(recordFormatBox, NarrowEditor));
        recordFormatBox.SelectedIndexChanged += delegate { Apply(); };

        AddCard(Glyphs.Sliders, "settings.recordFps", null, Frame(framesPerSecondBox, NumberEditor));
        framesPerSecondBox.ValueChanged += delegate { Apply(); };
        AddCard(Glyphs.Timer, "settings.recordMaxSeconds", null, Frame(maxSecondsBox, NumberEditor));
        maxSecondsBox.ValueChanged += delegate { Apply(); };
    }

    void AddAboutSection(Action checkForUpdates)
    {
        Controls.Add(TextLabels.Section(Loc.T("settings.about")));
        var updateButton = new ThemedButton { Text = Loc.T("menu.checkUpdates"), Glyph = Glyphs.Sync };
        updateButton.Size = updateButton.GetPreferredSize(System.Drawing.Size.Empty);
        updateButton.Click += delegate { checkForUpdates(); };
        var card = new SettingCard(Glyphs.Info, AppInfo.Name + " " + AppInfo.Version, Loc.T("settings.aboutDescription"), updateButton);
        Controls.Add(card);

        var siteButton = new ThemedButton { Text = Loc.T("settings.openWebsite"), Glyph = Glyphs.OpenExternal };
        siteButton.Size = siteButton.GetPreferredSize(System.Drawing.Size.Empty);
        siteButton.Click += delegate { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(AppInfo.RepositoryUrl) { UseShellExecute = true }); };
        Controls.Add(new SettingCard(Glyphs.Globe, Loc.T("settings.website"), AppInfo.RepositoryUrl, siteButton));
    }

    SettingCard AddCard(string glyph, string titleKey, string description, Control editor)
    {
        var card = new SettingCard(glyph, Loc.T(titleKey), description, editor);
        Controls.Add(card);
        return card;
    }

    void AddSwitchCard(string glyph, string titleKey, string description, ToggleSwitch toggle)
    {
        AddCard(glyph, titleKey, description, toggle);
        toggle.CheckedChanged += delegate { Apply(); };
    }

    static InputFrame Frame(TextBox box, int width)
    {
        return new InputFrame(box) { Width = DisplayScale.Scale(width) };
    }

    static Control Sized(Control control, int width)
    {
        control.Width = DisplayScale.Scale(width);
        return control;
    }

    void LoadValues()
    {
        templateBox.Text = working.FileNameTemplate;
        formatBox.SelectedIndex = (int)working.Format;
        jpegQualityBox.Value = working.JpegQuality;
        jpegQualityBox.Enabled = working.Format == ImageFileFormat.Jpg;
        languageBox.SelectedIndex = working.Language == "th" ? 1 : 0;
        themeBox.SelectedIndex = (int)working.Theme;
        leftClickBox.SelectedIndex = (int)working.LeftClick;
        startupSwitch.Checked = StartupRegistration.IsEnabled;
        adminSwitch.Checked = working.RunAsAdministrator;

        cursorSwitch.Checked = working.IncludeCursor;
        magnifierSwitch.Checked = working.ShowMagnifier;
        shutterSwitch.Checked = working.PlayShutterSound;
        clipboardSwitch.Checked = working.CopyToClipboard;
        thumbnailDurationBox.SelectedIndex = Array.IndexOf(AppSettings.ThumbnailDurationChoices, working.ThumbnailSeconds);
        delayBox.SelectedIndex = delayValues.IndexOf(working.DelaySeconds);

        foreach (CaptureAction action in AppSettings.AllActions)
            hotkeyBoxes[action].Hotkey = working.GetHotkey(action);

        recordFormatBox.SelectedIndex = (int)working.RecordFormat < recordFormatBox.Items.Count ? (int)working.RecordFormat : 0;
        framesPerSecondBox.Value = working.RecordFramesPerSecond;
        maxSecondsBox.Value = working.RecordMaxSeconds;
        UpdatePreview();
    }

    // Kept out of Apply: the app may restart as administrator, or the prompt may be declined and the switch go back off.
    void SetRunAsAdministrator()
    {
        working.RunAsAdministrator = setRunAsAdministrator(adminSwitch.Checked);
        if (adminSwitch.Checked == working.RunAsAdministrator) return;
        isLoading = true;
        adminSwitch.Checked = working.RunAsAdministrator;
        isLoading = false;
    }

    void ResetHotkeys()
    {
        AppSettings defaults = AppSettings.CreateDefault();
        foreach (CaptureAction action in AppSettings.AllActions)
            hotkeyBoxes[action].Hotkey = defaults.GetHotkey(action);
        Apply();
    }

    void BrowseForFolder()
    {
        using (var dialog = new FolderBrowserDialog { Description = Loc.T("settings.browseDescription"), SelectedPath = working.SaveFolder })
        {
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
            string error = TryCreateFolder(dialog.SelectedPath);
            if (error != null)
            {
                folderCard.ShowError(string.Format(Loc.T("settings.error.folder"), error));
                return;
            }
            working.SaveFolder = dialog.SelectedPath;
            folderCard.Description = dialog.SelectedPath;
            Apply();
        }
    }

    void UpdatePreview()
    {
        if (formatBox.SelectedIndex < 0 || templateCard == null) return;
        if (templateBox.Text.Trim().Length == 0)
        {
            templateCard.ShowError(Loc.T("settings.error.template"));
            return;
        }
        string example = OutputFiles.BuildFileName(templateBox.Text, DateTime.Now) + OutputFiles.ExtensionOf((ImageFileFormat)formatBox.SelectedIndex);
        templateCard.Description = string.Format(Loc.T("settings.fileNameExample"), example);
    }

    // Copies the controls into the settings and hands a copy to the app; an invalid file name or duplicate shortcut is shown on its card and not applied.
    void Apply()
    {
        if (isLoading) return;
        if (templateBox.Text.Trim().Length == 0) return;
        if (!HotkeysAreUnique()) return;

        working.FileNameTemplate = templateBox.Text.Trim();
        working.Format = (ImageFileFormat)formatBox.SelectedIndex;
        working.JpegQuality = jpegQualityBox.Value;
        working.Language = languageBox.SelectedIndex == 1 ? "th" : "en";
        working.Theme = (ThemeChoice)themeBox.SelectedIndex;
        working.LeftClick = (LeftClickAction)leftClickBox.SelectedIndex;
        working.IncludeCursor = cursorSwitch.Checked;
        working.ShowMagnifier = magnifierSwitch.Checked;
        working.PlayShutterSound = shutterSwitch.Checked;
        working.CopyToClipboard = clipboardSwitch.Checked;
        working.ThumbnailSeconds = AppSettings.ThumbnailDurationChoices[thumbnailDurationBox.SelectedIndex];
        working.DelaySeconds = delayValues[delayBox.SelectedIndex];
        foreach (CaptureAction action in AppSettings.AllActions)
            working.SetHotkey(action, hotkeyBoxes[action].Hotkey);
        if (recordFormatBox.Items.Count > 1) working.RecordFormat = (RecordingFormat)recordFormatBox.SelectedIndex; // otherwise keep a saved MP4 choice
        working.RecordFramesPerSecond = framesPerSecondBox.Value;
        working.RecordMaxSeconds = maxSecondsBox.Value;
        apply(working.Clone());
    }

    bool HotkeysAreUnique()
    {
        var owners = new Dictionary<Hotkey, CaptureAction>();
        bool isUnique = true;
        foreach (CaptureAction action in AppSettings.AllActions)
        {
            Hotkey hotkey = hotkeyBoxes[action].Hotkey;
            CaptureAction owner;
            if (owners.TryGetValue(hotkey, out owner))
            {
                hotkeyCards[action].ShowError(string.Format(Loc.T("settings.error.duplicateHotkey"), hotkey));
                isUnique = false;
                continue;
            }
            owners[hotkey] = action;
            hotkeyCards[action].Description = null;
        }
        return isUnique;
    }

    // Returns the problem text, or null when the folder exists or could be created.
    static string TryCreateFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            return null;
        }
        catch (Exception error)
        {
            return error.Message;
        }
    }
}
