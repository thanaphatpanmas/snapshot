# Privacy

Snapshot runs entirely on your computer.

- **No telemetry, analytics, accounts or ads.** Snapshot sends nothing about you or your screenshots anywhere.
- **Screenshots and recordings** are saved only to the folder you choose (`Pictures\Screenshots` by default). They are copied to the clipboard only if you turn that on or click Copy.
- **Text recognition (OCR)** uses the OCR engine built into Windows, which runs on your device.
- **Network:** the only connection Snapshot makes is when you click **Check for Updates** in the tray menu. It requests `https://api.github.com/repos/thanaphatpanmas/snapshot/releases/latest`. GitHub sees your IP address, like any web request, and Snapshot sends nothing else.
- **Files Snapshot keeps:** `%APPDATA%\Snapshot\settings.ini` (your settings) and `%APPDATA%\Snapshot\crash.log` (written only after an unexpected error, kept under 256 KB, never sent anywhere). If you share the log in an issue, check it first: it contains file paths from your PC.

Questions: [open an issue](https://github.com/thanaphatpanmas/snapshot/issues).
