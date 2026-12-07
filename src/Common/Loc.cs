using System.Collections.Generic;
using System.Linq;

// One row per string holding both languages, so a translation can never be missing for just one of them.
static class Loc
{
    static readonly string[][] Entries =
    {
        // key, English, Thai
        new[] { "common.ok", "OK", "ตกลง" },
        new[] { "common.cancel", "Cancel", "ยกเลิก" },
        new[] { "common.on", "On", "เปิด" },
        new[] { "common.off", "Off", "ปิด" },

        new[] { "action.Region", "Capture Selected Area", "จับภาพพื้นที่ที่เลือก" },
        new[] { "action.FullScreen", "Capture Entire Screen", "จับภาพทั้งหน้าจอ" },
        new[] { "action.Window", "Capture Window", "จับภาพหน้าต่าง" },
        new[] { "action.RepeatLastRegion", "Repeat Last Selection", "จับพื้นที่เดิมซ้ำ" },
        new[] { "action.Ocr", "Copy Text from Screen (OCR)", "คัดลอกข้อความจากหน้าจอ (OCR)" },
        new[] { "action.Record", "Record Screen", "บันทึกหน้าจอ" },
        new[] { "action.StopRecording", "Stop Recording", "หยุดบันทึก" },

        new[] { "menu.open", "Open Snapshot", "เปิด Snapshot" },
        new[] { "menu.timer", "Timer", "ตั้งเวลาหน่วง" },
        new[] { "menu.timer.off", "Off", "ปิด" },
        new[] { "menu.timer.seconds", "{0} seconds", "{0} วินาที" },
        new[] { "menu.openFolder", "Open Screenshots Folder", "เปิดโฟลเดอร์รูปภาพ" },
        new[] { "menu.settings", "Settings…", "ตั้งค่า…" },
        new[] { "menu.checkUpdates", "Check for Updates…", "ตรวจหาเวอร์ชันใหม่…" },
        new[] { "menu.exit", "Exit", "ออก" },

        new[] { "tray.recording", "Recording… press {0} to stop", "กำลังบันทึก… กด {0} เพื่อหยุด" },
        new[] { "notify.error", "Something went wrong", "เกิดข้อผิดพลาด" },
        new[] { "notify.stillRunning", "Snapshot is still running. Use the shortcuts, or click the tray icon to open it again.", "Snapshot ยังทำงานอยู่ ใช้ปุ่มลัดได้ตามปกติ หรือคลิกไอคอนที่ทาสก์บาร์เพื่อเปิดอีกครั้ง" },
        new[] { "notify.adminOffNextStart", "Snapshot runs without administrator rights from the next time it starts.", "Snapshot จะทำงานโดยไม่มีสิทธิ์ผู้ดูแลระบบตั้งแต่การเปิดครั้งถัดไป" },
        new[] { "notify.hotkeyConflict", "Another program already uses: {0}. Change them in Settings.", "โปรแกรมอื่นใช้ปุ่มลัดนี้อยู่: {0} เปลี่ยนได้ในหน้าตั้งค่า" },
        new[] { "update.failed", "Update failed", "อัปเดตไม่สำเร็จ" },
        new[] { "update.upToDate", "You have the latest version ({0}).", "คุณใช้เวอร์ชันล่าสุดอยู่แล้ว ({0})" },
        new[] { "update.available", "Version {0} is available (you have {1}).\n\nOpen the download page?", "มีเวอร์ชัน {0} แล้ว (เครื่องนี้ใช้ {1})\n\nเปิดหน้าดาวน์โหลดหรือไม่?" },
        new[] { "update.availableInstall", "Version {0} is available (you have {1}).\n\nInstall it now? Snapshot will close, update and start again.", "มีเวอร์ชัน {0} แล้ว (เครื่องนี้ใช้ {1})\n\nติดตั้งเลยไหม? Snapshot จะปิด อัปเดต แล้วเปิดขึ้นมาใหม่" },
        new[] { "update.downloading", "Downloading version {0}…", "กำลังดาวน์โหลดเวอร์ชัน {0}…" },
        new[] { "update.cancelled", "The update was cancelled. Snapshot is still running.", "ยกเลิกการอัปเดตแล้ว Snapshot ยังทำงานอยู่" },
        new[] { "update.noChecksum", "The release has no checksum for its installer, so it wasn't installed.", "ไฟล์ release ไม่มีค่า checksum ของตัวติดตั้ง จึงไม่ได้ติดตั้ง" },
        new[] { "update.badChecksum", "The download didn't match its checksum, so it wasn't installed.", "ไฟล์ที่ดาวน์โหลดไม่ตรงกับค่า checksum จึงไม่ได้ติดตั้ง" },
        new[] { "update.invalidDownload", "The installer download was invalid.", "ไฟล์ตัวติดตั้งที่ดาวน์โหลดไม่ถูกต้อง" },
        new[] { "crash.recovered", "Something unexpected went wrong: {0}\n\nSnapshot will keep running. Details were saved to:\n{1}\n\nPlease report it at {2}", "เกิดข้อผิดพลาดที่ไม่คาดคิด: {0}\n\nSnapshot ยังทำงานต่อได้ รายละเอียดถูกบันทึกไว้ที่:\n{1}\n\nช่วยแจ้งปัญหาได้ที่ {2}" },
        new[] { "crash.fatal", "Snapshot has to close: {0}\n\nDetails were saved to:\n{1}\n\nPlease report it at {2}", "Snapshot ต้องปิดตัวลง: {0}\n\nรายละเอียดถูกบันทึกไว้ที่:\n{1}\n\nช่วยแจ้งปัญหาได้ที่ {2}" },
        new[] { "recording.failed", "Recording failed", "บันทึกหน้าจอไม่สำเร็จ" },

        new[] { "countdown", "Capturing in {0}…", "จะจับภาพใน {0}…" },

        new[] { "selector.hint.region", "Drag to select  ·  Space: window  ·  Esc: cancel", "ลากเพื่อเลือกพื้นที่  ·  Space: หน้าต่าง  ·  Esc: ยกเลิก" },
        new[] { "selector.hint.copyColor", "C: copy color", "C: คัดลอกสี" },
        new[] { "selector.hint.window", "Click a window  ·  Space: area  ·  Esc: cancel", "คลิกที่หน้าต่าง  ·  Space: พื้นที่  ·  Esc: ยกเลิก" },
        new[] { "selector.colorCopied", "Copied {0}", "คัดลอกแล้ว {0}" },

        new[] { "ocr.noEngine", "Windows has no OCR language installed.", "Windows ยังไม่ได้ติดตั้งภาษาสำหรับ OCR" },
        new[] { "ocr.copied", "Text copied", "คัดลอกข้อความแล้ว" },
        new[] { "ocr.nothing", "No text found in the selection.", "ไม่พบข้อความในพื้นที่ที่เลือก" },

        new[] { "thumb.copy", "Copy", "คัดลอก" },
        new[] { "thumb.open", "Open", "เปิด" },
        new[] { "thumb.edit", "Markup…", "แก้ไข (Markup)…" },
        new[] { "thumb.showInFolder", "Show in Folder", "แสดงในโฟลเดอร์" },
        new[] { "thumb.saveAs", "Save As…", "บันทึกเป็น…" },
        new[] { "thumb.delete", "Move to Recycle Bin", "ย้ายไปถังขยะ" },
        new[] { "thumb.dismiss", "Dismiss", "ปิด" },
        new[] { "thumb.copyPath", "Copy file path", "คัดลอกพาธไฟล์" },

        new[] { "markup.title", "Markup — {0}", "แก้ไขรูป — {0}" },
        new[] { "markup.tool.Pen", "Pen", "ปากกา" },
        new[] { "markup.tool.Arrow", "Arrow", "ลูกศร" },
        new[] { "markup.tool.Rectangle", "Rectangle", "สี่เหลี่ยม" },
        new[] { "markup.tool.Ellipse", "Ellipse", "วงรี" },
        new[] { "markup.tool.Text", "Text", "ข้อความ" },
        new[] { "markup.tool.Blur", "Blur", "เบลอ" },
        new[] { "markup.tool.Crop", "Crop", "ครอบตัด" },
        new[] { "markup.color", "Color", "สี" },
        new[] { "markup.thickness", "Thickness", "ความหนา" },
        new[] { "markup.moreColors", "More colours…", "สีอื่นๆ…" },
        new[] { "markup.undo", "Undo", "ย้อนกลับ" },
        new[] { "markup.save", "Save", "บันทึก" },
        new[] { "markup.saveCopy", "Save a Copy…", "บันทึกสำเนา…" },
        new[] { "markup.copy", "Copy", "คัดลอก" },
        new[] { "markup.discard", "Discard your changes?", "ทิ้งการแก้ไขที่ยังไม่ได้บันทึกหรือไม่?" },
        new[] { "markup.textPrompt", "Text", "ข้อความ" },

        new[] { "home.capture", "Capture", "จับภาพ" },
        new[] { "home.captureHint", "Pick what to capture. The shortcuts work from any app, even when this window is closed.", "เลือกสิ่งที่ต้องการจับภาพ ปุ่มลัดใช้ได้จากทุกโปรแกรม แม้หน้าต่างนี้จะปิดอยู่" },
        new[] { "home.options", "Options", "ตัวเลือก" },
        new[] { "home.openFolder", "Open folder", "เปิดโฟลเดอร์" },
        new[] { "home.timerHint", "Wait before capturing, to open a menu or hover over something first", "รอสักครู่ก่อนจับภาพ เผื่อต้องเปิดเมนูหรือชี้เมาส์ค้างไว้ก่อน" },
        new[] { "home.recent", "Recent", "ล่าสุด" },
        new[] { "home.recentHint", "Your last {0} captures. Click to open, right-click for more.", "{0} รายการล่าสุด คลิกเพื่อเปิด คลิกขวาเพื่อดูตัวเลือกเพิ่มเติม" },
        new[] { "home.recentEmpty", "Nothing here yet. Press {0} to take your first screenshot.", "ยังไม่มีภาพ กด {0} เพื่อจับภาพแรก" },

        new[] { "settings.title", "Settings", "ตั้งค่า" },
        new[] { "settings.tab.general", "General", "ทั่วไป" },
        new[] { "settings.tab.capture", "Capture", "การจับภาพ" },
        new[] { "settings.tab.hotkeys", "Hotkeys", "ปุ่มลัด" },
        new[] { "settings.tab.recording", "Recording", "บันทึกหน้าจอ" },
        new[] { "settings.saveFolder", "Save screenshots to", "บันทึกรูปไปที่" },
        new[] { "settings.browse", "Browse…", "เลือก…" },
        new[] { "settings.browseDescription", "Choose where screenshots are saved", "เลือกโฟลเดอร์สำหรับเก็บรูป" },
        new[] { "settings.fileName", "File name", "ชื่อไฟล์" },
        new[] { "settings.fileNameExample", "Example: {0}  ·  use {{date}} and {{time}}", "ตัวอย่าง: {0}  ·  ใช้ {{date}} และ {{time}} ได้" },
        new[] { "settings.format", "Image format", "รูปแบบไฟล์" },
        new[] { "settings.jpegQuality", "JPEG quality", "คุณภาพ JPEG" },
        new[] { "settings.jpegQualityHint", "1–100, used when the format is JPG", "1–100 ใช้เมื่อเลือกรูปแบบ JPG" },
        new[] { "settings.language", "Language", "ภาษา" },
        new[] { "settings.theme", "App theme", "ธีมของแอป" },
        new[] { "settings.themeHint", "Light or dark, or the same as Windows", "สว่างหรือมืด หรือตาม Windows" },
        new[] { "settings.themeSystem", "Use system setting", "ตามการตั้งค่าระบบ" },
        new[] { "settings.themeLight", "Light", "สว่าง" },
        new[] { "settings.themeDark", "Dark", "มืด" },
        new[] { "settings.leftClick", "When the icon is clicked", "เมื่อคลิกไอคอน" },
        new[] { "settings.leftClickHint", "Right-click always shows Open, Settings, Check for Updates and Exit", "คลิกขวาจะแสดง เปิด, ตั้งค่า, ตรวจหาเวอร์ชันใหม่ และออก เสมอ" },
        new[] { "settings.leftClickDialog", "Window in the centre of the screen", "หน้าต่างกลางหน้าจอ" },
        new[] { "settings.leftClickMenu", "Menu where you click", "เมนูตรงจุดที่คลิก" },
        new[] { "tray.close", "Close", "ปิด" },
        new[] { "settings.startup", "Start when Windows starts", "เปิดพร้อม Windows" },
        new[] { "settings.runAsAdmin", "Run as administrator", "เรียกใช้ในฐานะผู้ดูแลระบบ" },
        new[] { "settings.runAsAdminHint", "Lets you drag captures into apps run as administrator; Windows asks at each start", "ลากภาพไปใส่แอปที่รันแบบผู้ดูแลระบบได้ Windows จะถามทุกครั้งที่เปิด" },
        new[] { "settings.includeCursor", "Include the mouse pointer", "รวมเคอร์เซอร์เมาส์ในภาพ" },
        new[] { "settings.magnifier", "Magnifier", "แว่นขยาย" },
        new[] { "settings.magnifierHint", "Shows the pixels and colour under the pointer while selecting; press C to copy the colour", "แสดงพิกเซลและค่าสีใต้เมาส์ตอนเลือกพื้นที่ กด C เพื่อคัดลอกสี" },
        new[] { "settings.shutter", "Play shutter sound", "เล่นเสียงชัตเตอร์" },
        new[] { "settings.clipboard", "Also copy to clipboard", "คัดลอกรูปไปยังคลิปบอร์ดด้วย" },
        new[] { "settings.thumbnailDuration", "Screenshot preview duration", "ระยะเวลาแสดงภาพตัวอย่าง" },
        new[] { "settings.thumbnailUntilDismissed", "Until dismissed", "จนกว่าจะปิด" },
        new[] { "settings.timer", "Timer delay", "หน่วงเวลาก่อนจับภาพ" },
        new[] { "settings.hotkeysHint", "Click a box, then press the new shortcut (it needs Ctrl, Alt or Shift).", "คลิกที่ช่อง แล้วกดปุ่มลัดใหม่ (ต้องมี Ctrl, Alt หรือ Shift ร่วมด้วย)" },
        new[] { "settings.hotkeysReset", "Reset", "คืนค่าเริ่มต้น" },
        new[] { "settings.hotkeysResetTitle", "Restore the default shortcuts", "กลับไปใช้ปุ่มลัดเริ่มต้น" },
        new[] { "settings.recordFormat", "Recording format", "รูปแบบการบันทึก" },
        new[] { "settings.recordFps", "Frames per second", "เฟรมต่อวินาที" },
        new[] { "settings.recordMaxSeconds", "Maximum length (seconds)", "ความยาวสูงสุด (วินาที)" },
        new[] { "settings.ffmpegMissing", "MP4 needs ffmpeg.exe on your PATH.", "MP4 ต้องมี ffmpeg.exe ใน PATH" },
        new[] { "settings.about", "About", "เกี่ยวกับ" },
        new[] { "settings.aboutDescription", "Free and open source (MIT). No telemetry.", "ฟรีและเป็นโอเพนซอร์ส (MIT) ไม่เก็บข้อมูลการใช้งาน" },
        new[] { "settings.website", "Website and bug reports", "เว็บไซต์และแจ้งปัญหา" },
        new[] { "settings.openWebsite", "Open", "เปิด" },
        new[] { "settings.error.folder", "The save folder can't be used: {0}", "ใช้โฟลเดอร์นี้ไม่ได้: {0}" },
        new[] { "settings.error.template", "Enter a file name.", "กรุณากรอกชื่อไฟล์" },
        new[] { "settings.error.duplicateHotkey", "{0} is assigned to more than one action.", "{0} ถูกกำหนดให้มากกว่าหนึ่งคำสั่ง" }
    };

    static readonly Dictionary<string, string[]> EntriesByKey = Entries.ToDictionary(entry => entry[0]);

    public static string Language { get; set; }

    public static IEnumerable<string> Keys { get { return EntriesByKey.Keys; } }

    // An unknown key is returned as-is so a typo is visible on screen instead of crashing.
    public static string T(string key)
    {
        string[] entry;
        if (!EntriesByKey.TryGetValue(key, out entry)) return key;
        return Language == "th" ? entry[2] : entry[1];
    }
}
