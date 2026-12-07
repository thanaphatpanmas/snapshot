# Snapshot — Architecture

> **Last updated:** 2026-12-07

A macOS-style screenshot and screen-recording tool for Windows: press a hotkey, get a file, and a draggable thumbnail slides into the bottom-right corner of the screen. The app lives in the notification area. A manual launch or **Open Snapshot** in the tray icon's right-click menu opens Home (Capture · Recent · Settings). A left-click on the tray icon shows the captures, in a window in the centre of the screen or a menu where you click (a setting).

- Language/runtime: C# 5 on .NET Framework 4.x (WinForms), compiled with the `csc.exe` that ships with Windows — nothing to install. C# 6+ syntax (`?.`, `$""`, `=>` members) is unavailable with this compiler.
- UI: Windows 11 (Fluent) look drawn by the app's own controls in `Ui/`, following the Windows light/dark setting and accent colour. The visual rules shared with the author's other apps are in [DESIGN.md](DESIGN.md).
- Output: one portable `Snapshot.exe` (version, icon and manifest embedded), optionally wrapped in an Inno Setup installer that installs for all users into `C:\Program Files\Snapshot` by default (the folder can be changed on the first install). Releases are built by GitHub Actions; see [RELEASING.md](RELEASING.md).

## Features and defaults

| Feature | Default hotkey | Where it is implemented |
| --- | --- | --- |
| Capture a dragged area | `Ctrl+Shift+4` | `Capture/RegionSelectorForm` in region mode |
| Capture a window (also `Space` while selecting an area) | `Ctrl+Shift+2` | `RegionSelectorForm` in window mode + `Capture/WindowFinder` |
| Capture the whole screen under the cursor | `Ctrl+Shift+3` | `CaptureController.CaptureScreenUnderCursor` |
| Repeat the last selection | `Ctrl+Shift+1` | `CaptureController.RepeatLastRegion` |
| Copy text from the screen (OCR) | `Ctrl+Shift+6` | `Capture/OcrService` (Windows OCR) |
| Record the screen as GIF (or MP4 with ffmpeg) | `Ctrl+Shift+5` | `Recording/*` |
| Timer delay (3 / 5 / 10 s) | tray window or left-click menu → Timer, Home → Capture | `Capture/CountdownForm` |

All hotkeys are changeable in Home → Settings. While selecting an area: `Space` toggles window mode and `Esc` cancels. The magnifier that follows the pointer and shows its pixel colour (`C` copies the colour) is **off by default**; enable it in Home → Settings → Capture.

After a capture: the file is saved, a shutter sound plays, and a thumbnail slides in. **Also copy to clipboard** in Home → Settings → Capture copies the screenshot image after saving and is off by default. **Screenshot preview duration** in the same section offers 3, 6 (default), 10, 15, 30 or 60 seconds, or **Until dismissed**. The duration applies to new screenshots. Recording previews dismiss after 6 seconds. A timed preview stays open while hovered. Thumbnails stack with the newest at the bottom and the stack closes the oldest when a sixth appears.

| Thumbnail action | Result |
| --- | --- |
| Drag it | The image follows the cursor. The drag offers the file for copying and its quoted Windows path as text for targets such as terminals. Dropping somewhere that refuses it snaps the thumbnail back |
| Click (screenshot) | Opens the Markup editor |
| Click (recording) | Opens the file in the default viewer |
| Right-click | Copy · Copy file path · Open · Markup · Show in Folder · Save As · Move to Recycle Bin · Dismiss. **Copy file path** puts the quoted path on the clipboard for pasting into a terminal. |

## Notification area

| Gesture | Result |
| --- | --- |
| Single left-click | The captures, the timer and the save folder, without app commands. With **When the icon is clicked → Window in the centre of the screen** (default): `Home/TrayDialog`, centred on the display with the pointer: a row per capture with its shortcut, then the timer and save folder cards of Home → Capture, with the app name and a close button at the top. It is 440 × 520 (96-DPI pixels, scaled with the display like every size), the same as Display Control's and Script Tray's, so Capture's large tiles are rows here; a second click brings it forward, and choosing a capture closes it before the capture starts. With **Menu where you click**: the captures menu built by `RebuildMenu` (the actions, Timer, Open Screenshots Folder), opened through `NotifyIcon`'s own `ShowContextMenu` (called by reflection, with the captures menu set as `ContextMenuStrip` only for the call), the same path as a right-click. Like Script Tray, at the author's request. |
| Right-click | WinForms opens the `NotifyIcon.ContextMenuStrip`: the app menu, **Open Snapshot** (BodyStrong) · separator · **Settings…** · **Check for Updates…** · separator · **Exit**. **Open Snapshot** calls `ShowHome(null)`, which opens or restores Home, keeping the current page if the window already exists. |
| Escape or click outside a menu | Dismisses the menu. The window closes on Escape, its close button or a capture, and stays open for the timer and the save folder. |

Closing Home leaves the tray app and its global shortcuts running. **Exit** shuts down the app; it is posted, like menu rebuilds requested from a menu click, so the current handler can finish before its menu is disposed. The window is closed when its display's scale, the theme or the language changes. Both tray menus fill themselves again (`ThemedMenu.FitToScale`) when they open at another scale, the scale of the display with the pointer unless Home is open.

After tray changes, check both a pinned icon and one in the hidden-icons flyout. With each left-click setting, left-click and check that a capture from the window or menu leaves it out of the picture, and that Escape, the close button (window) or an outside click (menu) dismiss it. Right-click for the app menu, and with Home closed and minimized, verify that **Open Snapshot** brings Home forward.

## Data flow

```mermaid
flowchart TD
    Main["Program.Main<br/>single instance, show-Home signal, crash reporting"] --> Tray["TrayApplicationContext<br/>tray icon, menus, tray window, hotkeys, settings owner"]
    Tray --> Hotkeys["HotkeyWindow<br/>RegisterHotKey → WM_HOTKEY"]
    Tray --> Home["HomeForm<br/>Capture · Recent · Settings pages"]
    Home -- "IHomeHost" --> Tray
    Home --> Settings["SettingsPage → AppSettings → SettingsStore (settings.ini)"]
    Hotkeys --> Controller["CaptureController<br/>one capture end to end"]
    Home -- "capture tile" --> Controller

    Controller --> Delay["CountdownForm (if timer > 0)"]
    Delay --> Freeze["ScreenCapture.CopyArea<br/>freeze virtual screen (+ cursor)"]
    Freeze --> Selector["RegionSelectorForm<br/>area / window / magnifier"]

    Selector --> Crop["Crop frozen image"]
    Controller -- "full screen / repeat" --> Crop
    Crop -- "screenshot" --> Save["OutputFiles.SaveScreenshot<br/>template, format, unique name"]
    Crop -- "OCR" --> Ocr["OcrService → clipboard + balloon"]
    Selector -- "record" --> Recorder["ScreenRecorder (worker thread)"]

    Save --> After["clipboard · shutter sound"]
    After --> Stack["ThumbnailStack → ThumbnailForm"]
    Recorder --> Encoder["GifEncoder or FfmpegEncoder"]
    Encoder --> Stack
    Stack -- "click" --> Markup["MarkupEditorForm"]
    Stack -- "drag" --> Drag["DoDragDrop + DragGhostForm"]
```

The screen is frozen **before** the selector appears, so the saved image never contains the overlay, and anything that closes on focus loss (menus, tooltips) is still captured.

## Directory placement patterns

```text
# Depth ladder — start flat, escalate one level only when a real sibling appears.
# Files are grouped by responsibility only once two or more of them share one;
# a folder with a single real file should not exist. One top-level type per file,
# named after the file.
#
# Dependency flow is one-way:
#   Program → Tray → Home → Capture / Thumbnails / Markup / Recording / Settings → Ui → Common
#   (Ui also uses the CaptureAction enum from Settings to pick an icon per action)

[Project Root]/
├── src/
│   ├── Program.cs                      # Entry point: single-instance mutex, "show Home" signal from a second launch, --startup flag, restart as administrator, unhandled-error log + message
│   ├── AssemblyInfo.cs                 # Exe version/product details shown in Explorer; version comes from AppInfo.Version
│   │
│   ├── Common/                         # Shared building blocks with no feature logic of their own
│   │   ├── AtomicSettingsFile.cs       # Stages each settings write beside the destination before replacing it
│   │   ├── AppInfo.cs                  # App name (mutex, registry value, AppData folder), version, repository URL, settings and crash-log paths — the one place to rename or version the app
│   │   ├── NativeMethods.cs            # All user32/gdi32/dwmapi P/Invoke declarations
│   │   ├── Elevation.cs                # "Run as administrator": elevated check, restart through the administrator prompt (--restart), rights on the single-instance objects
│   │   ├── DisplayScale.cs             # Live DPI factor of the display windows open on, for sizes written in pixels
│   │   ├── Loc.cs                      # English/Thai strings, one row per key so a translation can't be half-missing
│   │   ├── NonActivatingPopupForm.cs   # Base for popups that must not steal focus; optional click-through
│   │   ├── ClipboardHelper.cs          # Clipboard writes with retry (image, text, file)
│   │   ├── OutputFiles.cs              # File-name template, unique paths, PNG/JPG/BMP encoding
│   │   └── RecentCaptures.cs           # The last 30 files this app saved (recent.txt), newest first; feeds Home → Recent
│   │
│   ├── Ui/                             # Fluent-style building blocks shared by every window; no feature logic
│   │   ├── Theme.cs                    # Light/dark (App theme setting or Windows) + accent, palette, Windows 11 type ramp, DWM title bar/corners, rounded drawing
│   │   ├── Glyphs.cs                   # Segoe Fluent Icons / MDL2 code points by name (+ one per CaptureAction)
│   │   ├── ThemedForm.cs               # Base window: theme colours, Fluent title bar, the exe's icon, reports a move to a display with another scale
│   │   ├── ThemedButton.cs             # Standard / accent / subtle button with optional icon and selected state (also nav items)
│   │   ├── CardButton.cs               # Clickable card for tiles (Capture actions, Recent captures)
│   │   ├── ToggleSwitch.cs             # On/off switch (a CheckBox underneath)
│   │   ├── InputFrame.cs               # Rounded text-field frame with the accent underline around a borderless TextBox
│   │   ├── NumberBox.cs                # Digits-only box with a range (replaces NumericUpDown)
│   │   ├── ThemedComboBox.cs           # Drop-down list painted in the theme; the wheel scrolls the page unless it is open
│   │   ├── ThemedMenu.cs               # Context-menu factory and renderer (tray, thumbnails, Recent)
│   │   ├── StackPanel.cs               # Scrolling column for pages
│   │   ├── TileGrid.cs                 # Equal-width tile columns that wrap
│   │   ├── SettingCard.cs              # One settings row: icon, title, description, editor on the right
│   │   ├── KeyCaps.cs                  # Draws "Ctrl+Shift+4" as key caps
│   │   ├── WrappingLabel.cs            # Label that grows to fit wrapped text inside a StackPanel
│   │   └── TextLabels.cs               # Page title, section header and note labels
│   │
│   ├── Home/                           # The main window
│   │   ├── HomeForm.cs                 # Navigation pane + one page at a time; rebuilds on language change; closing leaves the app in the tray
│   │   ├── IHomeHost.cs                # What Home needs from the running app (implemented by TrayApplicationContext)
│   │   ├── CapturePage.cs              # One tile per capture action with its shortcut; timer and save folder (those two cards also built for TrayDialog)
│   │   ├── TrayDialog.cs               # The tray icon's left-click window (440 × 520, centred): a row per capture, the timer and save folder, a close button
│   │   └── RecentPage.cs               # Grid of RecentCaptures with previews decoded one at a time in the background
│   │
│   ├── Settings/                       # Everything the user can configure
│   │   ├── AppSettings.cs              # AppSettings (+ enums) and SettingsStore, the INI reader/writer that repairs bad values
│   │   ├── Hotkey.cs                   # Modifiers + key, parse/format ("Ctrl+Shift+4")
│   │   ├── HotkeyBox.cs                # Text box that records the shortcut pressed in it
│   │   ├── SettingsPage.cs             # Home → Settings: cards per setting, applied as soon as valid (no OK button); errors shown on the card
│   │   ├── LeftClickAction.cs          # What a left click on the tray icon shows: the centred window or the menu
│   │   └── StartupRegistration.cs      # "Start with Windows" via the HKCU Run key with --startup (registry is the single source of truth)
│   │
│   ├── Tray/                           # The always-running shell of the app
│   │   ├── TrayApplicationContext.cs   # Tray icon, its left-click window or menu and right-click app menu, hotkey (re)registration, owns settings and the Home window, applies and saves changes
│   │   ├── TrayIcons.cs                # Idle and recording tray icons drawn at runtime at the exact tray size
│   │   ├── HotkeyWindow.cs             # Hidden window that receives WM_HOTKEY
│   │   ├── UpdateChecker.cs            # "Check for Updates": asks the GitHub releases API on click only, compares with AppInfo.Version, finds the installer + SHA256SUMS
│   │   └── UpdateInstaller.cs          # In-app update: download, SHA-256 check, start the installer in update mode, quit once it is running
│   │
│   ├── Capture/                        # Taking a still picture or text from the screen
│   │   ├── CaptureController.cs        # Orchestrates delay → capture → save → clipboard/sound → thumbnail; also OCR and recording start
│   │   ├── ScreenCapture.cs            # CopyFromScreen + optional mouse pointer
│   │   ├── WindowFinder.cs             # Visible top-level window bounds, topmost first (DWM frame, skips cloaked/own windows)
│   │   ├── RegionSelectorForm.cs       # Full-screen overlay on the frozen image: area/window modes, magnifier, colour picker
│   │   ├── CountdownForm.cs            # "Capturing in N…" toast for the timer
│   │   ├── ShutterSound.cs             # Shutter click synthesised in memory
│   │   └── OcrService.cs               # Windows.Media.Ocr called by reflection (this compiler can't reference the WinRT metadata)
│   │
│   ├── Thumbnails/                     # The macOS-style floating preview
│   │   ├── ThumbnailForm.cs            # One preview: slide animation, drag-out, click, context menu, auto-dismiss
│   │   ├── CaptureFileActions.cs       # Copy / open / Markup / show in folder / save as / recycle, and the menu for them (thumbnails + Recent)
│   │   ├── ThumbnailStack.cs           # Stacks up to 5 previews bottom-right, newest lowest
│   │   └── DragGhostForm.cs            # Click-through picture that follows the cursor during a drag
│   │
│   ├── Markup/                         # Editing a saved screenshot
│   │   ├── MarkupEditorForm.cs         # Window and icon toolbar: tools, colour swatches, thickness, undo, copy, save a copy, save
│   │   ├── MarkupCanvas.cs             # Scaled preview of the cropped area and mouse handling; renders the final bitmap
│   │   ├── MarkupAnnotations.cs        # Pen, arrow, rectangle, ellipse, text, pixelate, crop — stored in image coordinates
│   │   ├── CropFrame.cs                # Crop tool's frame: eight handles, hit-testing, resizing and drawing
│   │   └── TextPromptForm.cs           # Small dialog asking for annotation text
│   │
│   └── Recording/                      # Moving pictures
│       ├── ScreenRecorder.cs           # Worker thread: capture loop at the chosen FPS, hands frames to an encoder
│       ├── IFrameEncoder.cs            # AddFrame(frame, timestamp) / Finish(endTimestamp)
│       ├── GifEncoder.cs               # Streaming GIF: fixed 252-colour palette, changed-rectangle frames, own LZW
│       ├── FfmpegEncoder.cs            # Pipes raw frames to ffmpeg.exe for H.264 MP4 (only when ffmpeg is on PATH)
│       └── RecordingFrameForm.cs       # Red outline drawn just outside the recorded region
│
├── tests/
│   └── SelfTests.cs                    # Console harness: asserts logic, renders forms to tests/out/*.png; run with `build.ps1 -Test`
│
├── assets/
│   ├── Snapshot.ico                    # Exe and installer icon (16–256 px), committed
│   ├── make-icon.ps1                   # Regenerates Snapshot.ico; run only when the design changes
│   └── Snapshot.manifest               # Embedded app manifest: per-monitor-v2 DPI, asInvoker, Windows 10/11
│
├── installer/
│   └── Snapshot.iss                    # Inno Setup script: all-users install (Program Files by default, asks for admin), removes an older per-user copy, Start menu, optional startup, uninstaller → dist/
│
├── .github/
│   ├── workflows/ci.yml                # Self-tests + build on every push and pull request
│   ├── workflows/release.yml           # On a v* tag: test, build exe + installer, SHA256SUMS, GitHub release
│   └── ISSUE_TEMPLATE/                 # Bug report (asks for version, Windows, displays, crash log) and feature request
│
├── build.ps1                           # Compiles src/**/*.cs → Snapshot.exe (or tests → SelfTests.exe with -Test; -Output to build elsewhere)
├── docs/
│   ├── preview.png                     # App screenshot shown in the README
│   ├── quick-use.png                   # Quick interaction illustrated in the README
│   ├── overview.md                     # Thai summary of AGENTS.md and ARCHITECTURE.md; not a source of truth
│   └── shared-code.md                  # File ownership and parity across the three apps
│
├── scripts/
│   └── check-shared.ps1                # Checks shared file contents across the three apps
│
├── README.md · CHANGELOG.md · PRIVACY.md · RELEASING.md · LICENSE
├── AGENTS.md                           # Agent workflow, required reads and verification; CLAUDE.md imports it
├── CLAUDE.md                           # @AGENTS.md
├── ARCHITECTURE.md                     # Authoritative file-placement and data-footprint rules
├── DESIGN.md                           # Visual design rules shared with the author's other Windows/macOS apps (identical in both repositories)
└── .gitignore                          # Ignores build outputs: Snapshot.exe, tests/out, the test executable, dist/
```

**Adding a feature:** put it in the folder that owns its responsibility; create a new folder only when two or more files would share a responsibility no existing folder owns. Anything used by two or more feature folders moves to `Common/`. Every user-visible string goes through `Loc.T` and must exist in both languages (the self-test scans the source and fails otherwise).

## Runtime footprint

Settings writes use a temporary `settings.ini.<id>.tmp` file beside the destination. The previous settings stay readable if replacement fails. A process stopped during the write can leave its staging file.

Where the tool reads, writes or registers anything once it is running. This is the complete list.

```text
# Files on disk

%USERPROFILE%\
└── Pictures\                           # Resolved through the Windows "Pictures" known folder, so OneDrive redirection is honored
    └── Screenshots\                    # Default save folder; changeable in Settings; created on first save if missing
        ├── Screenshot {yyyy-MM-dd} at {HH.mm.ss}.png|jpg|bmp   # One per capture; the template and format are configurable
        └── Screen Recording {yyyy-MM-dd} at {HH.mm.ss}.gif|mp4 # One per recording
                                        # Duplicates get " (2)", " (3)"…; the app never deletes files, except "Move to Recycle Bin" on a thumbnail, which the user chooses

%APPDATA%\
└── Snapshot\
    ├── settings.ini                    # Key=Value lines: save folder, file name template, format, JPEG quality, clipboard/sound/cursor/magnifier flags,
                                        # screenshot preview duration (ThumbnailSeconds=0 for Until dismissed), timer delay, language, theme,
                                        # run as administrator, recording options, left click (LeftClick=Dialog|Menu),
                                        # one Hotkey.<Action> line per action.
                                        # Created the first time a setting changes; unreadable lines fall back to defaults
    ├── recent.txt                      # Paths of the last 30 captures, newest first (Home → Recent); rewritten on each capture or delete;
    │                                   # losing it only empties the Recent page
    └── crash.log                       # Written only after an unexpected error (time, version, Windows version, stack trace);
                                        # started afresh once it passes 256 KB; never sent anywhere

[Wherever Snapshot.exe is placed]/    # Portable copy: anywhere. Installer: C:\Program Files\Snapshot\ by default (asks for admin);
                                        # another folder can be chosen on the first install, and updates keep it. There is no per-user install:
                                        # a copy in %LOCALAPPDATA%\Programs from an older installer is uninstalled by the next one
├── Snapshot.exe                        # Reads no sidecar files
├── LICENSE.txt                         # Installer only
└── unins000.exe / .dat                 # Installer only: the uninstaller
```

```text
# Registered with Windows

HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
└── Snapshot = "<path>\Snapshot.exe" --startup  # --startup keeps the Home window closed at sign-in. Written only while "Start when Windows starts" is ticked (or the installer's startup task); unticking or uninstalling deletes the value

HKEY_LOCAL_MACHINE\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6F3C2A1E-…}_is1
                                        # Installer only: the "Installed apps" entry, removed by the uninstaller

# Process-scoped — released on exit

Windows session/
├── Global hotkeys                      # One per action (defaults Ctrl+Shift+1…6); released while a shortcut box in Settings has focus so it can be re-typed;
│                                       # a combination another program owns is reported in a tray balloon, the rest keep working
├── Notification-area icon              # NotifyIcon with the menu; turns into a red dot while recording
├── Named mutex "Snapshot.SingleInstance" # A second launch sets the event below and exits; a copy started with --restart waits up to 30 s for it instead.
│                                       # It and the event grant the user, Administrators and SYSTEM, so a normal launch reaches an elevated copy
├── Named event "Snapshot.ShowHome"     # Set by a second launch; the running copy opens its Home window
├── Named mutex "Snapshot.Updating"     # Created by the installer in update mode once it runs (past UAC); the app quits when it appears,
│                                       # the installer waits up to 30 s for "Snapshot.SingleInstance" to go, installs, and restarts the app as the user
└── Memory only                         # Frozen virtual-screen bitmap + dimmed copy while selecting; scaled thumbnails; markup canvas;
                                        # GIF/MP4 are streamed to disk, so memory does not grow with recording length
```

| Touches | How |
| --- | --- |
| Clipboard | Only when asked: "also copy to clipboard", thumbnail → Copy, Markup → Copy, OCR text, colour picker (`C`) |
| Other programs | Drag hands over the **file path** (`FileDrop`, copy effect); click/Open uses the shell's default for the file type; Show in Folder starts `explorer.exe`; MP4 starts `ffmpeg.exe` as a child that exits with the recording |
| Windows services | OCR uses the on-device Windows OCR engine (no network); needs an OCR language installed in Windows |
| Network | Only when the user clicks **Check for Updates**: one HTTPS GET to `api.github.com/repos/thanaphatpanmas/snapshot/releases/latest`. If an installed copy accepts the update, it downloads `SHA256SUMS.txt` and the installer from this repository's release (redirected to GitHub's download host over HTTPS) and runs it with `/UPDATE=1`; a portable copy opens the release page instead |

**Not used:** background network access, telemetry. Installer downloads use one folder per attempt below %TEMP%\Snapshot-Update and remove partial or mismatched downloads when possible.

## Uninstall

Installed with the installer: **Settings → Apps → Installed apps → Snapshot → Uninstall** (removes the exe, shortcuts and the Run value). Portable copy:

1. Untick "Start when Windows starts" in Settings (removes the Run value), then quit from the tray icon.
2. Delete `Snapshot.exe`.
3. Optionally delete `%APPDATA%\Snapshot` and the images in `Pictures\Screenshots`.

## Decisions and limits

- **Freeze first, select second** — see Data flow. Costs one full-screen copy per capture.
- **Window capture crops the frozen screenshot** at the window's DWM frame. If another window overlaps the chosen one, the overlap is in the picture (PrintWindow would avoid that but renders some apps wrongly).
- **OCR by reflection** — the Windows 11 WinRT metadata is split into many files that this compiler cannot reference, so `OcrService` bridges `IAsyncOperation<T>` to `Task<T>` by hand. It reads the languages in the user's Windows profile; Thai OCR works only if Windows has that language pack.
- **GIF quality** — a fixed 252-colour palette without dithering keeps encoding cheap and streaming; photos look banded, UI recordings look fine. For smoother or smaller output use MP4 (needs `ffmpeg.exe` on PATH; the option is hidden otherwise).
- **MP4 and GIF sizes** are rounded down to even dimensions (encoder requirement).
- **Recording blocks other captures**: while recording, the record hotkey only stops it.
- **Thumbnails, the editor and other windows use the current scale**: that of the display Home last opened on (or the primary display), not each one's own display. Only Home is rebuilt when it moves to a display with another scale. Thumbnails always appear on the primary screen.
- Requires Windows 10 1703 or later (per-monitor v2 DPI awareness, declared in `assets/Snapshot.manifest`).
- **Unhandled errors** on the UI thread are logged and shown, and the app keeps running; errors on other threads are logged and shown before the process ends.
- **Run as administrator** (Settings, off by default): Windows refuses drags from a normal app into one running as administrator (UIPI), so turning it on restarts Snapshot through the administrator prompt; every later start (sign-in, Start menu, after an update) shows the prompt and hands over to an elevated copy started with `--restart`, which never restarts again. Declining the prompt turns the setting back off, or at start-up keeps the normal copy running. Turning it off takes effect at the next start, since an elevated app cannot start itself un-elevated. While elevated, apps that are not elevated may refuse drags, and if a different administrator account approves the prompt, the elevated copy uses that account's settings and folders. Windows Terminal can refuse drops while elevated even when Snapshot is also elevated. Use **Copy file path** and paste the path into the terminal in that case.
- **Not code-signed yet**, so SmartScreen warns on first download; see RELEASING.md for signing options.

## Performance

Recording captures and encodes on a worker. The worker reuses a capture bitmap. GIF keeps two indexed frames and a BGRA scanline and writes changed rectangles directly from the indexed frame. MP4 reuses its byte buffer while piping frames to ffmpeg. Recording memory depends on the capture dimensions and stays bounded with recording duration.

Measure the time to show the region selector separately from recording. For recordings, record format, dimensions, target and actual frame rate, duration, and memory during capture. Measure ffmpeg separately for MP4.

## Testing

```powershell
.\build.ps1 -Test
```

Runs `tests/SelfTests.cs` without touching the mouse or keyboard and without opening visible windows: hotkey parsing, settings round-trip and repair, file naming and encoders, language-key coverage, release-tag parsing for the update check, when to restart as administrator and the rights on the single-instance mutex, the GIF encoder (decoded back with GDI+ and compared pixel by pixel), cropping in Markup (the frame's eight handles, and the canvas's mouse handlers with undo), OCR on rendered text, the recent-captures cap, theme/accent parsing, and rendering of every Home page (English and Thai, light and dark, Settings scrolled screen by screen), the tray window (layout, close button, the app's icon, a capture closing it), Markup, the text prompt, menus (the tray's two), thumbnails and the selector overlay to `tests/out/*.png` for visual inspection (forms are shown far off-screen without activation and captured with PrintWindow).

Not covered automatically: hotkey presses, the administrator prompt and the restart into an elevated copy, clicking through the Home window, the live drag-and-drop with the ghost image, pasting into a terminal, the tray clicks and menus, real recording sessions, the live update request (exercised by hand against a real release: download + checksum, and the installer's update mode with UAC) and the installer — try these by hand after a change. CI runs the same self-tests on `windows-latest` for every push.

## Build

```powershell
.\build.ps1                       # Snapshot.exe in the repository root
.\build.ps1 -Output dist\x.exe    # elsewhere, e.g. while Snapshot.exe is running
ISCC installer\Snapshot.iss       # installer → dist\ (needs Inno Setup 6)
```
