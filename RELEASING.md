# Releasing

## Every release

1. Set the new version in `src/Common/AppInfo.cs` (`Version = "1.1.0"`). The exe, the installer and the update check all read it from there.
2. In `CHANGELOG.md`, turn the top section into `## [1.1.0] - YYYY-MM-DD` and list what changed. The release workflow fails if this section is missing.
3. Run `.\build.ps1 -Test`, then try the things the tests can't cover: hotkeys, dragging a thumbnail into another app, a short recording, the tray menu.
4. Commit, then tag and push:

   ```powershell
   git tag v1.1.0
   git push origin main v1.1.0
   ```

5. `.github/workflows/release.yml` checks that the tag matches `AppInfo.Version`, runs the tests, builds the exe and the installer, and publishes a GitHub release with:
   - `Snapshot-Setup-1.1.0.exe`: installer
   - `Snapshot.exe`: portable
   - `Snapshot-1.1.0-portable.zip`: portable with LICENSE and README
   - `SHA256SUMS.txt`
   The package job builds and checks the artifacts with read access, then passes them to the publish job.

6. Update winget (below). The in-app **Check for Updates** finds the new release automatically.

To build the installer locally, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup`) and run `ISCC installer\Snapshot.iss`. The output goes to `dist\`.

## winget (once, then once per release)

winget lets people install with `winget install Snapshot`. The manifest lives in [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs), not in this repository.

```powershell
winget install Microsoft.WingetCreate
# First release: answers a few questions, then opens a pull request to winget-pkgs
wingetcreate new https://github.com/thanaphatpanmas/snapshot/releases/download/v1.0.0/Snapshot-Setup-1.0.0.exe
# Later releases
wingetcreate update ThanaphatPanmas.Snapshot --version 1.1.0 --urls https://github.com/thanaphatpanmas/snapshot/releases/download/v1.1.0/Snapshot-Setup-1.1.0.exe --submit
```

Suggested answers: PackageIdentifier `ThanaphatPanmas.Snapshot`, InstallerType `inno`, Scope `machine` (the installer installs for all users), License `MIT`. A Microsoft reviewer and automated checks validate the pull request. Unsigned installers are accepted, but SmartScreen still warns users.

## Code signing (removes the SmartScreen warning)

Unsigned downloads show "Windows protected your PC" until enough people have run them. Options, cheapest first. Check the current terms before choosing:

- **[SignPath Foundation](https://signpath.org/)**: free signing for open-source projects. You apply with this repository, and signing then runs from GitHub Actions.
- **[Azure Artifact Signing](https://learn.microsoft.com/azure/artifact-signing/)** (formerly Trusted Signing): a low monthly fee and identity validation; not available in every country.
- **An OV/EV certificate** from a certificate authority: the most expensive option.

Once you have one, sign `Snapshot.exe` after **Build** and the installer after **Build installer** in `release.yml`. The workflow has a comment where signing goes. Inno Setup can also sign the uninstaller with its `SignTool` directive.

## Microsoft Store (optional)

The Store accepts a Win32 `.exe` installer directly, so the Inno Setup installer can be submitted without repackaging. You need a Partner Center developer account (check the current fee for individuals) and a privacy policy URL; [PRIVACY.md](PRIVACY.md) works for that. Check Partner Center for the current signing requirements for submitted installers.
