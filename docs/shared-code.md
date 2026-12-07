# Shared code

> **Last updated:** 2026-12-07

Snapshot, Display Control and Script Tray share parts of their WinForms implementation. Use the [Windows boilerplate](../../boilerplates/windows/README.md) for new Windows apps. These three apps share the files listed here while keeping their own releases.

Check out all three repositories side by side. Git line endings may differ.

## Files shared by all three apps

| File | Responsibility |
| --- | --- |
| `DESIGN.md` | Visual design rules |
| `docs/shared-code.md` | Shared file list and workflow |
| `scripts/check-shared.ps1` | Local parity check |
| `LICENSE` | License |
| `.github/workflows/ci.yml` | Self-tests and build |
| `src/Common/AtomicSettingsFile.cs` | Stage settings and publish them together |
| `src/Common/DisplayScale.cs` | Live DPI factor for the display a window opens on |
| `src/Tray/UpdateChecker.cs` | Read the latest GitHub release |
| `src/Tray/UpdateInstaller.cs` | Download, verify and run the installer |
| `src/Ui/Theme.cs` | Light and dark themes, palette, typography and window chrome |
| `src/Ui/ThemedForm.cs` | Form icon and display-scale change event |
| `src/Ui/ThemedButton.cs` | Standard, accent and subtle buttons |
| `src/Ui/ThemedComboBox.cs` | Themed drop-down list |
| `src/Ui/ThemedMenu.cs` | Themed context menu with icon glyphs |
| `src/Ui/ToggleSwitch.cs` | On/off switch |
| `src/Ui/InputFrame.cs` | Text-field frame |
| `src/Ui/StackPanel.cs` | Scrolling page column |
| `src/Ui/SettingCard.cs` | Settings row |
| `src/Ui/TextLabels.cs` | Page title, section header and note labels |
| `src/Ui/WrappingLabel.cs` | Label that grows to fit wrapped text |

## Files shared by Snapshot and Display Control

| File | Responsibility |
| --- | --- |
| `src/Common/Elevation.cs` | Windows consent and single-instance permissions |
| `src/Ui/NumberBox.cs` | Digits-only box with a range |

Script Tray's elevation helper also returns the launched process for its script runner. Keep common fixes aligned when changing it.

## Files that follow the same pattern but differ

| File | App-specific responsibility |
| --- | --- |
| `src/Common/AppInfo.cs`, `src/Common/Loc.cs` | Product and release identity, English and Thai strings |
| `src/Common/NativeMethods.cs`, `src/Ui/Glyphs.cs` | The native calls and icons the app uses |
| `src/Program.cs`, `src/Settings/StartupRegistration.cs` | Launch arguments, single-instance signal and startup registration |
| `src/Settings/AppSettings.cs`, `src/Settings/SettingsPage.cs` | Settings fields and their controls |
| `src/Tray/TrayApplicationContext.cs`, `src/Tray/TrayIcons.cs` | Tray commands and icons |
| `installer/*.iss`, `build.ps1`, `.github/workflows/release.yml`, `assets/*` | Targets, install identities, dependencies and release files |

## Changing a shared file

1. Apply the shared change to each listed app and put user-visible changes in its CHANGELOG.md.
2. Run `.\build.ps1 -Test` in every affected app.
3. Run `.\scripts\check-shared.ps1` from any of the three repository roots. To supply a nonstandard checkout location, pass its path with -Snapshot, -DisplayControl or -ScriptTray.
4. When committing, keep the shared change aligned across the affected repositories.
