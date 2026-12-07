# Changelog

All notable changes are listed here. Versions follow [Semantic Versioning](https://semver.org/). The release workflow copies the section for the tagged version into the GitHub release notes.

## [Unreleased]

- Keep the previous settings file if saving is interrupted or Windows cannot replace it.
- Give each installer download its own temporary folder and remove partial downloads on failure.

## [1.7.0] - 2026-12-06

- Choose how long screenshot previews stay in the bottom-right corner, or keep them visible until dismissed.
- Copy the file path from a capture's right-click menu to paste it into a terminal.
- Dragging a thumbnail offers the quoted file path as text so terminals can insert it directly.
- Reduce memory churn during screen recording by reusing capture and encoding buffers.
- Match the background of settings switches to the card under the pointer.

## [1.6.1] - 2026-12-05

- Adjust a crop from any side or corner: with the crop tool, Markup shows a frame with eight handles. Drag inside the frame to move it, or outside it to draw a new one.

## [1.6.0] - 2026-12-05

- Crop screenshots in Markup: pick the crop tool and drag over the part to keep. Undo brings the rest back.
- Give open drop-downs a rounded, themed border and more space around each option.
- Keep dialog header buttons square on hover and add space between the title and controls.

## [1.5.1] - 2026-12-04

- The tray menus (right-click, and left-click with **Menu where you click**) follow the display's scale: after you change the scale in Windows they open at the new size, without restarting Snapshot

## [1.5.0] - 2026-12-04

- **Left-click opens a window in the centre of the screen** with a row for every capture and its shortcut, the timer and the screenshots folder, and a close button at the top right. Choosing a capture closes it first. Settings → **When the icon is clicked** shows a menu where you click instead
- Right-clicking the tray icon shows only **Open Snapshot**, **Settings…**, **Check for Updates…** and **Exit**
- Every window shows the Snapshot icon, in Alt+Tab too

## [1.4.2] - 2026-12-04

- Left-clicking the tray icon now opens the tray menu, the same as right-clicking. Open the Home window with **Open Snapshot** in the menu

## [1.4.1] - 2026-12-03

- The hand pointer over buttons, drop-downs and switches is now Windows' own, so it no longer shrinks on a display scaled above 100% or ignores the pointer size you chose

## [1.4.0] - 2026-12-03

- **Run as administrator** under Settings, so you can drag captures into apps running as administrator, such as an administrator terminal (Windows blocks that from normal apps). Turning it on restarts Snapshot, and Windows asks for permission each time Snapshot starts. Turning it off takes effect the next time Snapshot starts
- Scrolling the mouse wheel over a number box in Settings (JPEG quality, frame rate, longest recording) scrolls the page instead of changing the number
- Long notes in Settings wrap onto more lines instead of being cut off

## [1.3.1] - 2026-12-03

- The installer installs into `C:\Program Files\Snapshot` by default (you can still pick another folder on the first install) and asks for administrator rights; the "only for me" install into your user folder is gone. A copy an older installer put in `%LOCALAPPDATA%\Programs` is uninstalled during the upgrade, and "Start when Windows starts" is kept

## [1.3.0] - 2026-12-03

- **App theme** under Settings: Use system setting, Light or Dark. The Home window switches at once
- Text and spacing now match Windows Settings at any scale: Snapshot reads the display's current scale instead of the one from when you signed in, so it no longer opens too small after a scale change, and Home rebuilds for a display with another scale when you drag it there. Type sizes follow the Windows 11 ramp (14 px text, 28 px page titles)

## [1.2.0] - 2026-11-29

- Updates install from inside the app: Check for Updates downloads the new installer, verifies its SHA-256 against the release's SHA256SUMS.txt, installs over the current version and restarts Snapshot. Settings are kept. Portable copies still open the download page

## [1.1.0] - 2026-11-29

- New Home window (Start menu or tray icon): Capture page with a tile and shortcut for every action, Recent page with the last 30 captures, and Settings
- Settings moved into Home and apply immediately, Windows 11 style; invalid values are shown on their card instead of a dialog
- Windows 11 look throughout, following the Windows light/dark mode and accent colour: Markup toolbar with icons and colour swatches, rounded thumbnails, menus with icons, selection size and hints as pills, rounded magnifier, countdown toast
- Launching Snapshot while it is running opens its Home window; starting with Windows stays quietly in the tray

## [1.0.0] - 2026-11-29

First public release.

- Capture an area, a window, the whole screen, or the last area again, each with its own global shortcut
- Copy text from the screen with the built-in Windows OCR
- Record the screen as GIF, or as MP4 when ffmpeg is installed
- Floating thumbnails that can be dragged into other apps, opened in Markup, copied or deleted
- Markup editor: pen, arrow, rectangle, ellipse, text and blur
- Timer, magnifier with colour picker, configurable file names, formats and shortcuts
- English and Thai interface
- "Check for Updates" in the tray menu
- Unexpected errors are written to `%APPDATA%\Snapshot\crash.log` and shown instead of closing silently
- Installer (per-user, no administrator rights) and portable exe
