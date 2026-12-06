# Shared code

> **Last updated:** 2026-12-05

Display Control and Snapshot are built on the same base: the same compiler, window chrome, controls, display scaling, update flow and design rules. This document lists which files the two repositories share and how a change to one of them reaches the other. The file is itself shared and must be identical in both repositories.

The repositories are expected side by side: `..\display-control` and `..\snapshot`.

## Files that must be identical

A file in this list is byte-for-byte the same in both repositories. A change to one copy is copied to the other in the same task.

| File | What it carries |
| --- | --- |
| `DESIGN.md` | Visual design rules |
| `docs/shared-code.md` | This document |
| `scripts/check-shared.ps1` | The check that this list is still true |
| `LICENSE` | License |
| `.github/workflows/ci.yml` | Self-tests and build on every push |
| `src/Common/DisplayScale.cs` | Live DPI factor of the display a window opens on |
| `src/Common/Elevation.cs` | Windows administrator consent and single-instance permissions |
| `src/Tray/UpdateChecker.cs` | Reads the latest GitHub release |
| `src/Tray/UpdateInstaller.cs` | Downloads the installer, checks SHA256SUMS and runs it in update mode |
| `src/Ui/Theme.cs` | Light/dark and App theme, palette, type ramp, window chrome, rounded drawing |
| `src/Ui/ThemedForm.cs` | Base window, the exe's icon and the display-scale change event |
| `src/Ui/ThemedButton.cs` | Standard, accent and subtle buttons |
| `src/Ui/ThemedComboBox.cs` | Themed drop-down list |
| `src/Ui/ThemedMenu.cs` | Themed context menu with icon glyphs |
| `src/Ui/ToggleSwitch.cs` | On/off switch |
| `src/Ui/InputFrame.cs` | Text-field frame |
| `src/Ui/NumberBox.cs` | Digits-only box with a range |
| `src/Ui/StackPanel.cs` | Scrolling page column |
| `src/Ui/SettingCard.cs` | One settings row |
| `src/Ui/TextLabels.cs` | Page title, section header and note labels |
| `src/Ui/WrappingLabel.cs` | Label that grows to fit wrapped text |

## Files that follow the same pattern but differ

These files do the same job in both apps and keep the same shape, but carry app-specific values. When the pattern changes in one app, make the same change in the other by hand.

| File | Why it differs |
| --- | --- |
| `src/Common/AppInfo.cs` | App name, version, repository URL, installer file prefix |
| `src/Common/Loc.cs` | Each app's own strings; the shared keys (`settings.*`, `update.*`, `menu.*`) keep the same wording |
| `src/Common/NativeMethods.cs` | Each app declares only the Windows calls it uses |
| `src/Ui/Glyphs.cs` | Each app names only the icons it uses |
| `src/Program.cs` | Display Control starts hidden with `--background`; Snapshot with `--startup` |
| `src/Settings/AppSettings.cs`, `src/Settings/SettingsPage.cs` | Each app's own settings; the App theme, language and startup rows behave the same |
| `src/Tray/TrayApplicationContext.cs`, `src/Tray/TrayIcons.cs` | Each app's tray menu and icon; the update check and install flow is the same |
| `src/Settings/StartupRegistration.cs` | Same Run value; Snapshot also refreshes an outdated value |
| `installer/*.iss` | App name, id and startup argument; install location, update mode and old-copy removal are the same |
| `build.ps1`, `.github/workflows/release.yml`, `assets/*` | Exe name and referenced assemblies |
| `ARCHITECTURE.md`, `AGENTS.md`, `README.md`, `RELEASING.md`, `PRIVACY.md`, `CHANGELOG.md` | Each app's own documents, with matching sections |

Files that exist in only one repository (for example Display Control's `Monitors/` or Snapshot's `Capture/`) belong to that app. When the second app needs one of them, copy it unchanged and add it to the identical list above.

## Changing a shared file

1. Make the change in the repository you are working in.
2. Copy the file to the sibling repository.
3. Run `.\build.ps1 -Test` in both repositories.
4. Run `.\scripts\check-shared.ps1`. It compares every file in the identical list with the sibling repository and fails on any difference.
5. Commit both repositories. Each app's `CHANGELOG.md` lists the change when users can see it.

Never fix a shared file in one repository only: that is how the two apps drift apart.
