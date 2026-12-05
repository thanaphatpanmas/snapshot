# Snapshot

Capture an area, window, or screen on Windows with a shortcut. Drag the resulting thumbnail into a chat or click it to mark up the image. Snapshot also records the screen and copies text with on-device OCR.

**[⬇ Download the latest release](https://github.com/thanaphatpanmas/snapshot/releases/latest)** · [Install](#install) · [Capture shortcuts](#features) · [ภาษาไทย](#ภาษาไทย)

- Free and open source under the [MIT License](LICENSE)
- Portable `.exe` runs without setup or administrator rights
- No account or telemetry. The app contacts the network when you check for updates.

## Features

| Shortcut | What it does |
| --- | --- |
| `Ctrl+Shift+4` | Capture a dragged area. Press `Space` to switch to window mode, `Esc` to cancel |
| `Ctrl+Shift+2` | Capture a window |
| `Ctrl+Shift+3` | Capture the whole screen under the mouse |
| `Ctrl+Shift+1` | Capture the last area again |
| `Ctrl+Shift+6` | Copy text from the screen (OCR, on-device) |
| `Ctrl+Shift+5` | Record the screen as GIF, or MP4 if [ffmpeg](https://ffmpeg.org/) is installed. Press again to stop |

Open **Snapshot** from the Start menu (or right-click its tray icon and choose **Open Snapshot**) for the Home window: a button for every capture with its shortcut, your recent captures, and all settings. It follows your Windows light/dark mode and accent colour. Closing it keeps Snapshot running in the tray, and the shortcuts keep working.

All shortcuts can be changed in **Settings**. Left-click the tray icon for a window in the centre of the screen with every capture and its shortcut, a 3, 5 or 10 second timer and the screenshots folder (or a menu where you click, under **Settings → When the icon is clicked**). Right-click it for Open Snapshot, Settings, Check for Updates and Exit.

After a capture:

- **Drag** the thumbnail into any app that accepts files (Explorer, chat apps, email). Windows doesn't let normal apps drag into apps running as administrator, such as an administrator terminal; turn on **Settings → Run as administrator** for that, and Windows asks for permission each time Snapshot starts
- **Click** it to open **Markup**: pen, arrow, rectangle, ellipse, text, blur and crop
- **Right-click** it to Copy, Save As, Show in Folder or move it to the Recycle Bin

Screenshots are saved to `Pictures\Screenshots` as PNG, JPG or BMP. The folder, file name and format can be changed in Settings. The app is available in English and Thai.

## Install

Pick one:

- **Installer**: download `Snapshot-Setup-<version>.exe` from [Releases](https://github.com/thanaphatpanmas/snapshot/releases/latest). It installs for all users into `C:\Program Files\Snapshot` (you can pick another folder on the first install), so Windows asks for administrator rights, and adds a Start menu entry and an uninstaller. A copy that an older installer put in your user folder (`%LOCALAPPDATA%\Programs`) is removed, and "Start when Windows starts" stays as it was.
- **Portable**: download `Snapshot.exe` and run it from anywhere. Turn on **Settings → Start when Windows starts** if you want it there after a reboot.

### "Windows protected your PC"

Snapshot is not code-signed yet, so Microsoft Defender SmartScreen may warn about a new download. Click **More info → Run anyway**. You can check that the file is genuine by comparing its SHA256 with the one on the release page:

```powershell
Get-FileHash .\Snapshot.exe -Algorithm SHA256
```

### Requirements

- Windows 10 version 1703 or later, or Windows 11 (64-bit)
- OCR needs a Windows OCR language. Most Windows installations have one; add more in **Settings → Time & language → Language**
- MP4 recording needs `ffmpeg.exe` on your `PATH` (for example `winget install Gyan.FFmpeg`). Without it, recordings are GIF

## Update

Click **Check for Updates** in the tray icon's right-click menu or in **Settings → About**. If a new version is out, the installed app downloads it, checks its SHA-256, installs it and starts again. Your settings are kept. (The portable `Snapshot.exe` opens the download page instead.)

## Uninstall

- **Installer version**: **Settings → Apps → Installed apps → Snapshot → Uninstall**
- **Portable version**: untick **Start when Windows starts**, quit from the tray icon and delete `Snapshot.exe`

Your settings stay in `%APPDATA%\Snapshot` and your screenshots stay in `Pictures\Screenshots`. Delete them yourself if you no longer want them.

## Privacy

Snapshot collects nothing. See [PRIVACY.md](PRIVACY.md).

## Problems and ideas

[Open an issue](https://github.com/thanaphatpanmas/snapshot/issues/new/choose). If the app crashed, please attach `%APPDATA%\Snapshot\crash.log`.

## Build from source

No SDK needed: the C# compiler that ships with Windows is enough.

```powershell
.\build.ps1          # builds Snapshot.exe
.\build.ps1 -Test    # runs the self-tests
```

How the code is organised: [ARCHITECTURE.md](ARCHITECTURE.md). How releases are made: [RELEASING.md](RELEASING.md).

---

## ภาษาไทย

Snapshot เป็นโปรแกรมจับภาพและบันทึกหน้าจอบน Windows ที่ใช้งานคล้ายบน macOS กดปุ่มลัดแล้วได้ไฟล์ทันที และมีภาพตัวอย่างเลื่อนขึ้นมาที่มุมจอ ลากภาพไปวางในแชตได้เลย หรือคลิกเพื่อขีดเขียนบนภาพ

**[⬇ ดาวน์โหลดเวอร์ชันล่าสุด](https://github.com/thanaphatpanmas/snapshot/releases/latest)**

| ปุ่มลัด | การทำงาน |
| --- | --- |
| `Ctrl+Shift+4` | จับภาพพื้นที่ที่ลากเลือก (กด `Space` เพื่อเลือกหน้าต่าง, `Esc` เพื่อยกเลิก) |
| `Ctrl+Shift+2` | จับภาพหน้าต่าง |
| `Ctrl+Shift+3` | จับภาพทั้งหน้าจอ |
| `Ctrl+Shift+1` | จับภาพพื้นที่เดิมซ้ำ |
| `Ctrl+Shift+6` | คัดลอกข้อความจากหน้าจอ (OCR ทำงานในเครื่อง) |
| `Ctrl+Shift+5` | บันทึกหน้าจอเป็น GIF (หรือ MP4 ถ้ามี ffmpeg) กดอีกครั้งเพื่อหยุด |

**วิธีติดตั้ง**

- **ตัวติดตั้ง** (`Snapshot-Setup-<version>.exe`): ติดตั้งเฉพาะผู้ใช้ปัจจุบัน ไม่ต้องใช้สิทธิ์ผู้ดูแลระบบ มีทางลัดใน Start menu และถอนการติดตั้งได้จาก Settings ของ Windows
- **แบบพกพา** (`Snapshot.exe`): ดาวน์โหลดแล้วเปิดใช้ได้เลย

ถ้า Windows ขึ้นหน้าต่าง **"Windows protected your PC"** ให้กด **More info → Run anyway** ข้อความนี้ขึ้นเพราะโปรแกรมยังไม่ได้เซ็นรับรองโค้ด (code signing) ถ้าต้องการตรวจว่าไฟล์เป็นของแท้ ให้เทียบค่า SHA256 กับที่แสดงในหน้า Release

เปิด **Snapshot** จาก Start menu หรือคลิกขวาที่ไอคอนที่มุมขวาล่างแล้วเลือก **เปิด Snapshot** จะเจอหน้าต่างหลักที่มีปุ่มจับภาพทุกแบบ ภาพล่าสุด และการตั้งค่าทั้งหมด หน้าต่างจะเปลี่ยนเป็นโหมดสว่าง/มืดและใช้สีตามที่ตั้งไว้ใน Windows ถ้าปิดหน้าต่าง โปรแกรมยังทำงานอยู่และปุ่มลัดยังใช้ได้ คลิกซ้ายที่ไอคอนจะเปิดหน้าต่างกลางหน้าจอที่มีปุ่มจับภาพทุกแบบ ตั้งเวลา และโฟลเดอร์ภาพ (เปลี่ยนเป็นเมนูตรงจุดที่คลิกได้ในหน้าตั้งค่า)

ถ้าต้องการลากภาพไปใส่แอปที่รันแบบผู้ดูแลระบบ (เช่น terminal แบบ Administrator) ให้เปิด **ตั้งค่า → เรียกใช้ในฐานะผู้ดูแลระบบ** แล้ว Windows จะขอสิทธิ์ทุกครั้งที่ Snapshot เปิด

เปลี่ยนภาษาเป็นไทยได้ที่ **ตั้งค่า → ทั่วไป → ภาษา** โปรแกรมไม่เก็บและไม่ส่งข้อมูลใดๆ ออกไป ยกเว้นตอนที่กด "ตรวจหาเวอร์ชันใหม่" เอง ถ้าโปรแกรมมีปัญหา [แจ้งได้ที่นี่](https://github.com/thanaphatpanmas/snapshot/issues/new/choose) และถ้าโปรแกรมปิดตัวเอง ช่วยแนบไฟล์ `%APPDATA%\Snapshot\crash.log` มาด้วย
