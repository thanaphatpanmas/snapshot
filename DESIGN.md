# Design system

Shared visual and interaction rules for Thanaphat's small desktop utilities on **Windows and macOS** (Snapshot, Display Control and the ones that follow). The same file sits in every app's repository; change it in one, then copy it to the others so they stay identical. Anything an app does differently goes in that app's ARCHITECTURE.md, with the reason.

The goal: each app looks like a page of the system's own Settings app, so it feels native on both platforms and every app in the family feels the same.

## Principles

1. **Native first.** Use the system's fonts, icons, light/dark mode and accent colour. Never ship a custom theme or brand colour inside the UI. The only theme choice is light or dark (or the system's).
2. **Quiet utility.** The app lives in the notification area (Windows) or the menu bar (macOS). Its window is for setup and detail. The common action takes one click from the tray/menu-bar icon.
3. **Changes apply at once.** No OK/Cancel. A value that isn't valid shows its error on its own card and is not applied.
4. **Nothing changes by accident.** The mouse wheel or trackpad scroll moves the page. It never changes a slider, number box or closed drop-down.
5. **Every string in English and Thai.** Both languages are in one table, and a test fails when a key is missing in either.
6. **Same tokens everywhere.** Use the colours, sizes and spacing below. Don't use one-off values.

## Units

All sizes are in device-independent units: **px at 96 DPI** on Windows (multiply by the scale of the display the window is on, `DisplayScale.Scale`) and **points** on macOS. Windows font sizes are px too, the same type ramp as Windows 11 Settings.

## Colour

Colours follow the app's **App theme** setting: *Use system setting* (the default: the Windows light/dark setting, read when the app starts or a window opens), *Light* or *Dark*. macOS uses the semantic system colours, which already have these values.

| Token | Light | Dark | Use | macOS |
| --- | --- | --- | --- | --- |
| Background | `#F3F3F3` | `#202020` | Window, navigation pane, page, tray flyout | `windowBackgroundColor` |
| Card | `#FBFBFB` | `#2B2B2B` | Setting cards, menus | `controlBackgroundColor` (or grouped Form section) |
| CardHover | `#F6F6F6` | `#323232` | Clickable card under the pointer | system hover |
| CardBorder | `#E5E5E5` | `#1D1D1D` | 1 px card outline | `separatorColor` |
| Control | `#FEFEFE` | `#373737` | Standard button, closed drop-down | `controlColor` |
| ControlHover | `#F9F9F9` | `#3E3E3E` | Standard button under the pointer | system |
| ControlPressed | `#F5F5F5` | `#303030` | Standard button pressed | system |
| ControlBorder | `#D4D4D4` | `#444444` | Control outlines, separators, flyout border | `separatorColor` |
| Input | `#FFFFFF` | `#2D2D2D` | Text and number fields | `textBackgroundColor` |
| SubtleHover | `#EAEAEA` | `#2D2D2D` | Navigation item / menu item hover, selected nav item | `selectedContentBackgroundColor` (unemphasised) |
| SubtlePressed | `#EDEDED` | `#282828` | Navigation item pressed | system |
| Text | `#1A1A1A` | `#FFFFFF` | Titles, labels, values | `labelColor` |
| SecondaryText | `#606060` | `#C8C8C8` | Descriptions, notes, captions, unfilled slider track | `secondaryLabelColor` |
| DisabledText | `#A0A0A0` | `#787878` | Disabled labels | `tertiaryLabelColor` |
| Accent | system | system | Primary button, switch on, slider fill, selection pill, focus underline | `controlAccentColor` |
| OnAccent | `#FFFFFF` | `#000000` | Text/icons on Accent | `alternateSelectedControlTextColor` |
| Danger | `#C42B1C` | `#FF99A4` | Error text on a card | `systemRed` |

- **Accent** comes from the system: on Windows, `AccentPalette` entry 4 in light mode and entry 1 in dark mode (lighter on dark backgrounds). The fallbacks are `#005FB8` (light) and `#60CDFF` (dark).
- Use colour for state only, never to decorate. The exception is content colour that carries meaning, like the red, green and blue dots next to RGB gain controls.
- Never draw text in Accent on Background except for short status lines (for example "Match point saved").

## Typography

| Role | Windows (Segoe UI) | macOS (SF Pro) | Use |
| --- | --- | --- | --- |
| Title | 28 px Semibold | 22 pt Bold (`.title`) | Page title, one per page |
| Subtitle | 20 px Semibold | 15 pt Semibold (`.title3`) | App name in the navigation pane, dialog headings |
| BodyStrong | 14 px Semibold | 13 pt Semibold (`.headline`) | Section headers, the default menu item, display names in the tray flyout |
| Body | 14 px | 13 pt (`.body`) | Labels, values, buttons, menu items |
| Caption | 12 px | 11 pt (`.caption`/`.footnote`) | Descriptions under card titles, notes, version line, small units ("≈ 50 nits") |

- The Windows sizes are the Windows 11 type ramp, so a page matches a page of Settings next to it. Icon sizes below stay in points (`Theme.PointFont`, scaled the same way).

- Thai text uses the same fonts. Windows falls back to Leelawadee UI and macOS to Thonburi automatically. Allow about 20% more width for Thai labels, and check the Thai renders.
- Text that can be long (paths, device ids) is cut with an ellipsis, in the middle for paths and at the end for everything else. Notes wrap; titles and card labels stay on one line.
- Use real typography characters: `…` (not `...`), `×` in resolutions (`3840 × 2160`), `–` in ranges (`0 – 100`), `≈` for estimates, and ` · ` (spaced middle dot) between tags.

## Icons

- **Windows:** Segoe Fluent Icons (Windows 11), falling back to Segoe MDL2 Assets (Windows 10). They share code points, so keep them by name in one `Glyphs` class. **macOS:** SF Symbols, outline weight matching the text.
- Sizes: 12 pt in buttons and nav items (16 px box), 14 pt in setting cards (24 px box), 11 pt in menus.
- Icons are drawn in Text colour (Accent only on accent buttons, where they are OnAccent). Every icon-only button has an accessible name.

| Meaning | Segoe | SF Symbol |
| --- | --- | --- |
| Settings | `E713` | `gearshape` |
| Sync / Check for updates | `E895` | `arrow.triangle.2.circlepath` |
| Refresh | `E72C` | `arrow.clockwise` |
| Display | `E7F4` | `display` |
| Brightness | `E706` | `sun.max` |
| Contrast | `E793` | `circle.lefthalf.filled` |
| Picture | `E91B` | `photo` |
| Folder | `E838` | `folder` |
| Copy | `E8C8` | `doc.on.doc` |
| Save | `E74E` | `square.and.arrow.down` |
| Delete | `E74D` | `trash` |
| Info / About | `E946` | `info.circle` |
| Language / Website | `E774` | `globe` |
| Start with the system | `E7E8` | `power` |
| Open externally | `E8A7` | `arrow.up.forward.square` |
| Close / Exit | `E711` | `xmark` |
| Add / Remove (step) | `E710` / `E738` | `plus` / `minus` |
| Check mark | `E73E` | `checkmark` |
| Drop-down chevron | `E70D` | `chevron.down` |

## Spacing and shape

- Spacing steps: **2, 4, 8, 12, 16, 24, 32**. Use nothing in between.
- Corner radius: **4** for buttons, inputs, drop-downs and menu highlights; **6** for setting cards and cards; **8** for tiles and large clickable cards; windows and flyouts take the system's rounded corners (Windows 11 DWM, macOS default).
- Borders are 1 px. Card outline: CardBorder. Controls, separators and flyouts: ControlBorder.
- Gap between stacked cards: 4. Gap between tiles: 8.

## Layout

### Main window

```
┌──────────────────────────────────────────────────────────────┐
│ App name             │  Page title                           │
│                      │  Note (optional)                      │
│ ▌◻ Nav item          │                                       │
│  ◻ Nav item          │  Section                              │
│  ◻ Nav item          │  ┌ card ─────────────────────────────┐ │
│                      │  │ ◻  Title                  [editor]│ │
│                      │  │    Description                    │ │
│                      │  └───────────────────────────────────┘ │
│ ⚙ Settings           │  ┌ card ...                           │
│ App name 1.2.0       │                                       │
└──────────────────────────────────────────────────────────────┘
```

- Default size 1000 × 680, minimum about 780 × 520. The window opens centred. Closing it leaves the app running in the tray or menu bar.
- **Navigation pane** (Windows): 232–248 wide, Background, padding 8/12. At the top, the app name in Subtitle (52 high). Nav items are subtle buttons 40 high with a 2 gap between them. The selected item has a SubtleHover fill and a 3 × 16 accent pill at its left edge. Settings is pinned to the bottom, with the app name and version in Caption under it. A group label inside the pane (like "Displays") is Caption in SecondaryText, and may have one icon-only action on its right.
- **macOS:** `NavigationSplitView` sidebar (ideal width 220) with the same items, but Settings moves to the standard Settings window (`Settings` scene, ⌘,), and About goes to the app menu.
- **Page:** padding 32 left/right, 24 top, 32 bottom; content no wider than 900. Title (12 below), optional Note, then sections. A section header is BodyStrong, 20 above and 8 below. Pages scroll vertically; only the page scrolls, never the pane.

### Setting card

- At least 64 high, padding 16 on the sides, Card fill, CardBorder outline, radius 6.
- Left to right: a 14 pt icon in a 40-wide column, then the title (Body) with an optional description (Caption, SecondaryText; Danger when it shows an error), then the editor, right-aligned and centred vertically.
- Editor widths: 160 for drop-downs, 260 for wide text, 90 for numbers, 380 for a slider row (`− slider + value`).
- A card group that is a list (match points, recent items) is a plain card holding a scrolling list. A card of read-only facts is a two-column card (label in SecondaryText, value in Text), rows 34 high, with selectable values.

### Tiles

- For a page of actions or items (like Snapshot's Capture and Recent pages): equal-width tiles at least 200 wide, as many columns as fit, 8 apart, radius 8. An action tile has a 20 pt icon in Accent, a title in BodyStrong and an optional detail line (for example the shortcut as key caps).

### Tray flyout and menu-bar window

- A tray flyout opens next to the icon and inside the work area. Each app's click behavior is documented in [ARCHITECTURE.md](ARCHITECTURE.md#notification-area). The flyout is 340–380 wide, Background, with system rounded corners, a drop shadow and a 1 px ControlBorder.
- It closes when it loses focus or on Esc, and a click on the icon that closed it must not reopen it.
- Content first (for example one slider per display), then a separator, then commands as subtle buttons 36 high with icons, then a separator and Exit.
- **macOS:** `MenuBarExtra` with `.window` style and the same content. The menu-bar icon is a monochrome template image.

### Context menu (tray right-click and others)

- Card fill, padding 6, items with 6 above and below and a 28-wide icon column. The hover highlight is a rounded (4) SubtleHover fill. Separators are inset 8.
- The first item opens the main window and is in BodyStrong. A checked item shows a check mark in place of its icon. Disabled items use DisabledText.
- Commands that open a window and need more input end in `…`.

## Controls

| Control | Size | Rules |
| --- | --- | --- |
| Button: Standard | 32 high, 12 side padding | Control fill + ControlBorder. Secondary actions |
| Button: Accent | 32 high | Accent fill, OnAccent text. **At most one per card or flyout**, for the main action |
| Button: Subtle | 32–40 high | No fill until hovered. Navigation items, toolbar and step buttons |
| Icon-only button | 36 × 32 (square 32 inside rows) | Subtle look; accessible name required |
| Toggle switch | 40 × 20 track | "On"/"Off" label to its left so the switch never moves. Accent when on, outline when off. Applies immediately |
| Drop-down | 32 high | Closed box is Control with a chevron. The wheel scrolls the page unless the list is open |
| Text / number field | 32 high | Input fill, ControlBorder, 1 px SecondaryText underline that turns into a 2 px Accent underline when focused. A number field takes digits only, commits on Enter or leaving, and arrow keys step by 1 |
| Slider | 4 px track, 18 px thumb | SecondaryText track, Accent fill up to the thumb. The thumb is a Control-coloured disc with an Accent dot that grows on hover and shrinks while dragged. Arrows ±1, Page Up/Down ±10, Home/End, never the wheel |
| Focus | 1.5 px Text-coloured rounded outline | Shown on keyboard focus only |

## Behaviour

- **Single instance.** Launching the app again brings the running copy's window forward. Starting at sign-in (`--startup` / `--background`) stays in the tray.
- **Errors** show on the card that caused them, in Danger. An unexpected crash is logged and shown once. Ask with a dialog only before replacing or deleting user data.
- **Language changes** rebuild the open windows on the same page. A change of **App theme** replaces the open windows with new ones in the same place, on the same page. A change of the Windows setting (with *Use system setting*) applies to windows opened afterwards.
- **DPI:** every size goes through the scale factor; nothing is written in raw pixels. The factor is read live from the display a window opens on, never from the DPI Windows fixed at sign-in, which goes stale when the scale changes or displays differ. A window moved to a display with another scale is rebuilt for it once it is dropped there.
- **Keyboard:** everything reachable with Tab; Esc closes flyouts and full-screen overlays; F5 (Windows) or ⌘R (macOS) refreshes live data.

## Writing

- Sentence case for window titles, page titles, sections, card titles, buttons and notes ("Start when Windows starts"). Title Case for tray and menu-bar menu items, as the platforms do ("Check for Updates…").
- Say what happens, briefly: "Starts in the notification area, without opening the window." No "please", no exclamation marks.
- Use the platform's words: notification area / tray and Settings on Windows; menu bar and Settings on macOS; "Start when Windows starts" / "Open at Login".
- Every user-visible string goes through the localisation table (`Loc.T` on Windows) with English and Thai on the same row.

## App icon

- Every app in the family uses a **dark rounded tile** (`#303030`, corner radius 18% of the size) with **one white line glyph** (stroke = size / 11, at least 1.5 px, round caps and joins). Use one idea per app and no text. Snapshot: corner brackets. Display Control: a monitor whose screen is half lit.
- Windows: one `.ico` with 16, 20, 24, 32, 40, 48, 64 and 256 px (256 as PNG), generated by `assets/make-icon.ps1` and committed. The tray icon is drawn at runtime at the exact tray size with the same drawing code.
- macOS: an `.iconset` from 16 to 1024 px using the same tile and glyph inside Apple's icon grid. The menu-bar icon is the glyph alone as an 18 pt template image (no tile), so macOS can tint it.

## Checking a change

- Render every window and page in **light and dark**, **English and Thai** (Windows: the `-Test` build writes them to `tests/out/*.png`), and look at them before calling a UI change done.
- Check at 100% and 150% scale (also after changing the scale without signing out, and with displays at different scales), and with the longest real data you expect (long display names, long paths).
