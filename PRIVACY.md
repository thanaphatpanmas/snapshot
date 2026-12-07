# Privacy

Snapshot runs entirely on your computer.

- **No telemetry, analytics, accounts or ads.** Snapshot sends nothing about you or your screenshots anywhere.
- **Screenshots and recordings** are saved only to the folder you choose (`Pictures\Screenshots` by default). They are copied to the clipboard only if you turn that on or click Copy.
- **Text recognition (OCR)** uses the OCR engine built into Windows, which runs on your device.
- **Network:** the only connections Snapshot makes are when you click **Check for Updates**. It requests `https://api.github.com/repos/thanaphatpanmas/snapshot/releases/latest`; if you then choose to install the update, it downloads the installer and its checksum file from this project's GitHub release. GitHub sees your IP address, like any web request, and Snapshot sends nothing else.
- **Files Snapshot keeps:** `%APPDATA%\Snapshot\settings.ini` (your settings), `%APPDATA%\Snapshot\recent.txt` (paths of your last 30 captures, for the Recent page), the downloaded installer in `%TEMP%\Snapshot-Update` after an update, and `%APPDATA%\Snapshot\crash.log` (written only after an unexpected error, kept under 256 KB, never sent anywhere). If you share the log in an issue, check it first: it contains file paths from your PC. Saving creates a temporary `settings.ini.<id>.tmp` beside the settings file. An interruption can leave the staging file on disk.

Questions: [open an issue](https://github.com/thanaphatpanmas/snapshot/issues).
