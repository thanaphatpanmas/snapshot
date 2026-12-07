# Agent Instructions

> **Last updated:** 2026-12-07

Snapshot is a screenshot and screen-recording tool for Windows, living in the notification area: press a hotkey, get a file and a thumbnail. A WinForms app in C# 5 on .NET Framework 4.x, compiled by the `csc.exe` that ships with Windows; there is no package manager and nothing to install. Run commands from the repository root in PowerShell.

Snapshot shares WinForms design, controls and infrastructure with Script Tray and Display Control. [Shared code](docs/shared-code.md) defines which files match and how to verify changes.

## Documentation ownership

Each topic has one authoritative source. Read the relevant source before changing its area; follow its requirements and link to it rather than copying its rules into other documents.

| Source | Owns |
| --- | --- |
| [AGENTS.md](AGENTS.md) | Agent workflow, required reads, verification and document maintenance |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Features and their code, the notification-area design, data flow, file placement, what the app writes to disk and the registry, decisions and limits, testing and building |
| [DESIGN.md](DESIGN.md) | Shared visual design rules: colour, typography, icons, spacing, layout, controls, behaviour and writing |
| [docs/shared-code.md](docs/shared-code.md) | Shared-file ownership and parity check |
| [docs/overview.md](docs/overview.md) | Thai reader summary of `AGENTS.md` and `ARCHITECTURE.md`; not a source of truth |
| [RELEASING.md](RELEASING.md) | Versioning, the release steps, winget, code signing and the Microsoft Store |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each release, for users |
| [PRIVACY.md](PRIVACY.md) | What the app stores and sends; must change with any new file, registry value or network request |
| [README.md](README.md) | Install and use, for users; links to the sources above and is not a source of truth |

These documents define the target standard. Existing code does not override a requirement: if code conflicts with a document, point out the discrepancy rather than weakening the rule to match the code. When documents disagree, follow the owning source and correct the duplicate within the task's scope.

## Updating these documents

- Choose the owning document from [Documentation ownership](#documentation-ownership) and update only it and the references to it. Keep one-off values in code.
- Do not add, remove or materially change a rule, section or contract on your own initiative; propose it and ask first. Keeping existing entries accurate after an authorized change (paths, file maps, renamed values) needs no approval.
- Follow [docs/shared-code.md](docs/shared-code.md) when changing the shared design document or file list.
- Update the visible `Last updated` date in each changed `AGENTS.md`, `ARCHITECTURE.md` or `docs/` document to the Asia/Bangkok date of the edit (`YYYY-MM-DD`). `DESIGN.md` has no date. Do not change dates in untouched documents.
- Whenever `AGENTS.md` or `ARCHITECTURE.md` changes, update the matching part of [docs/overview.md](docs/overview.md) in the same task, in Thai and kept brief, and refresh its date.
- When a file is added, moved or removed, update the file map in [Directory placement patterns](ARCHITECTURE.md#directory-placement-patterns) in the same task.
- Verify local links and anchors before completing a documentation change.

## Before changing code

- For changes that affect responsiveness or RAM, read [Performance](ARCHITECTURE.md#performance) and time the affected action before and after on the same workload. Check idle CPU separately. Report elapsed time and, where relevant, CPU time, private bytes and working set, with the test machine or input and any gaps.
- Read the relevant sections of [ARCHITECTURE.md](ARCHITECTURE.md) before changing structure, and its [Directory placement patterns](ARCHITECTURE.md#directory-placement-patterns) before adding a file. Dependencies flow one way, as that section shows.
- Before changing a shared file or pattern, follow [docs/shared-code.md](docs/shared-code.md) and verify each affected app.
- Before changing UI, read [DESIGN.md](DESIGN.md). Sizes are written in 96-DPI pixels through `DisplayScale`, fonts come from `Theme`, and controls come from `src/Ui/`; do not create fonts or colours in a feature.
- Before changing the tray icon, its menu or anything that opens from it, read [Notification area](ARCHITECTURE.md#notification-area). The right-click menu is a `ContextMenuStrip` that Windows opens and closes; do not replace it with a custom window or custom dismiss logic.
- Before changing the installer, the update check, the startup entry or anything the app writes, read [Runtime footprint](ARCHITECTURE.md#runtime-footprint) and [Uninstall](ARCHITECTURE.md#uninstall), and update [PRIVACY.md](PRIVACY.md) with any new file, registry value or network request. The installer installs for all users into `C:\Program Files` by default.
- Before changing capture, thumbnails, markup or recording, read [Data flow](ARCHITECTURE.md#data-flow). Popups that must not take focus derive from `NonActivatingPopupForm`.
- Every user-visible string goes through `Loc.T` and exists in English and Thai.
- The compiler is C# 5: no `?.`, `$""` or `=>` members.
- A change users can notice gets a line in the top section of [CHANGELOG.md](CHANGELOG.md). Tag and push a release only when the user asks; follow [RELEASING.md](RELEASING.md).

## Commands and verification

| Command | Purpose |
| --- | --- |
| `.\build.ps1 -Test` | Compile and run `tests/SelfTests.cs`; renders windows to `tests/out/*.png` |
| `.\build.ps1` | Build `Snapshot.exe` in the repository root |
| `.\build.ps1 -Output dist\x.exe` | Build elsewhere, for example while the app is running |
| `.\scripts\check-shared.ps1` | Check files shared by the three apps |
| `& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\Snapshot.iss` | Build the installer into `dist\`. Run from PowerShell, not Git Bash, which rewrites its `/` arguments |

- Run `.\build.ps1 -Test` after every code change. For a UI change, look at the affected renders in `tests/out/` in both themes and both languages.
- New logic gets a self-test. A bug fix gets a test that fails without the fix. Never weaken or delete a test to make it pass.
- After touching a shared file, run the tests in each affected repository and check parity with `.\scripts\check-shared.ps1`.
- Report what the self-tests cannot cover (see [Testing](ARCHITECTURE.md#testing)) and whether you tried it by hand.
