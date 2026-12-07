using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Runs without touching the mouse or keyboard: pure logic is asserted, UI is rendered to PNG files in tests\out for inspection.
static class SelfTests
{
    const int OffScreenCoordinate = -20000;
    const int ShowNoActivate = 4;
    const int HideWindow = 0;

    static readonly string OutputFolder = Path.Combine("tests", "out");
    static readonly List<string> Failures = new List<string>();
    static int checkCount;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr windowHandle, int command);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr windowHandle, IntPtr deviceContext, int flags);

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmFlush();

    const int PrintWindowRenderFullContent = 2;

    [STAThread]
    static int Main()
    {
        NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Directory.CreateDirectory(OutputFolder);

        Run("Hotkey parsing", TestHotkeys);
        Run("Settings file", TestSettingsStore);
        Run("Interrupted settings save", TestInterruptedSettingsSave);
        Run("Screenshot preview duration", TestThumbnailDuration);
        Run("Capture file menu", TestCaptureFileMenu);
        Run("Capture file drag", TestCaptureFileDrag);
        Run("Output files", TestOutputFiles);
        Run("Localisation", TestLocalisation);
        Run("GIF encoder", TestGifEncoder);
        Run("Recording frame reuse", TestRecordingFrameReuse);
        Run("Annotations", TestAnnotations);
        Run("Crop", TestCrop);
        Run("Screen capture", TestScreenCapture);
        Run("Shutter sound", TestShutterSound);
        Run("OCR", TestOcr);
        Run("Update check", TestUpdateChecker);
        Run("Elevation", TestElevation);
        Run("Recent captures", TestRecentCaptures);
        Run("Theme", TestTheme);
        Run("Tray left-click", TestTrayLeftClick);
        Run("Menu scale", TestMenuScale);
        Run("Rendered forms", TestRenderedForms);

        Console.WriteLine();
        Console.WriteLine("{0} checks, {1} failed", checkCount, Failures.Count);
        foreach (string failure in Failures) Console.WriteLine("  FAILED: " + failure);
        return Failures.Count == 0 ? 0 : 1;
    }

    static void Run(string name, Action test)
    {
        Console.WriteLine("== " + name);
        try
        {
            test();
        }
        catch (Exception error)
        {
            Check(false, name + " threw " + error.GetType().Name + ": " + error.Message);
        }
    }

    static void Check(bool condition, string description)
    {
        checkCount++;
        if (!condition) Failures.Add(description);
        Console.WriteLine("  {0} {1}", condition ? "ok  " : "FAIL", description);
    }

    // A tray menu lives as long as the app, so it is filled again when it opens at another display scale.
    static void TestMenuScale()
    {
        float original = DisplayScale.Factor;
        Action<ToolStripItemCollection> fill = items => ThemedMenu.AddItem(items, "Item", Glyphs.Settings, null);
        try
        {
            using (ContextMenuStrip menu = ThemedMenu.Create())
            {
                DisplayScale.UseDpi(96);
                ThemedMenu.FitToScale(menu, fill);
                ToolStripItem first = menu.Items[0];
                ThemedMenu.FitToScale(menu, fill);
                Check(menu.Items.Count == 1 && menu.Items[0] == first, "a menu opened again at the same scale keeps its items");

                DisplayScale.UseDpi(144);
                ThemedMenu.FitToScale(menu, fill);
                var item = (ToolStripMenuItem)menu.Items[0];
                Check(menu.Items.Count == 1 && item != first && first.IsDisposed, "a menu opened at another scale is filled again, without the old items");
                Check(item.Image.Width == 42 && item.Padding.Top == 9 && Math.Abs(menu.Font.Size - 21f) < 0.01f,
                    "a menu opened at 150% has its icon slot, item padding and font at 150%");
            }
        }
        finally
        {
            DisplayScale.UseDpi((uint)Math.Round(original * 96));
        }
    }

    static void TestHotkeys()
    {
        Hotkey parsed = Hotkey.Parse("Ctrl+Shift+4");
        Check(parsed != null && parsed.Modifiers == (HotkeyModifiers.Control | HotkeyModifiers.Shift) && parsed.Key == Keys.D4, "parses Ctrl+Shift+4");
        Check(parsed.ToString() == "Ctrl+Shift+4", "formats digits without the D prefix");
        Check(Hotkey.Parse("alt+f9").ToString() == "Alt+F9", "parses case-insensitively");
        Check(Hotkey.Parse("Ctrl+Alt+Shift+A").Equals(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt | HotkeyModifiers.Shift, Keys.A)), "round-trips three modifiers");
        foreach (string invalid in new[] { "4", "Ctrl+", "Foo+4", "Ctrl+Shift", "", "Ctrl+Shift+Nonsense" })
            Check(Hotkey.Parse(invalid) == null, "rejects \"" + invalid + "\"");
    }

    static void TestTrayLeftClick()
    {
        Check(TrayApplicationContext.ShowTrayMenu != null, "NotifyIcon has the handler that opens its menu on a left-click");
    }

    static void TestInterruptedSettingsSave()
    {
        string folder = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "settings.ini");
        try
        {
            AppSettings settings = AppSettings.CreateDefault();
            settings.Language = "en";
            SettingsStore.Save(settings, path);
            settings.Language = "th";
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                bool failed = false;
                try { SettingsStore.Save(settings, path); }
                catch (IOException) { failed = true; }
                Check(failed, "replacing a locked settings file reports failure");
            }

            Check(SettingsStore.Load(path).Language == "en", "a failed save preserves the earlier settings");
            Check(Directory.GetFiles(folder, "*.tmp").Length == 0, "a failed save removes its staging file");
            bool interrupted = false;
            try { AtomicSettingsFile.Write(path, InterruptedSettingsLines()); }
            catch (IOException) { interrupted = true; }
            Check(interrupted && SettingsStore.Load(path).Language == "en", "an interrupted write never publishes its partial contents");
            Check(Directory.GetFiles(folder, "*.tmp").Length == 0, "an interrupted write removes its staging file");

            SettingsStore.Save(settings, path);
            Check(SettingsStore.Load(path).Language == "th", "the settings can be saved again after the lock is released");
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(folder);
        }
    }

    static IEnumerable<string> InterruptedSettingsLines()
    {
        yield return "Language=th";
        throw new IOException("Simulated write interruption");
    }

    static void TestSettingsStore()
    {
        string path = Path.Combine(Path.GetTempPath(), "snapshot-test-" + Guid.NewGuid() + ".ini");
        try
        {
            AppSettings settings = AppSettings.CreateDefault();
            settings.SaveFolder = @"C:\Temp\My Shots=1";
            settings.FileNameTemplate = "Snap {date}";
            settings.Format = ImageFileFormat.Jpg;
            settings.JpegQuality = 70;
            settings.CopyToClipboard = true;
            settings.ThumbnailSeconds = 0;
            settings.PlayShutterSound = false;
            settings.IncludeCursor = true;
            settings.ShowMagnifier = true;
            settings.DelaySeconds = 5;
            settings.Language = "th";
            settings.RecordFormat = RecordingFormat.Mp4;
            settings.RecordFramesPerSecond = 20;
            settings.RecordMaxSeconds = 90;
            settings.Theme = ThemeChoice.Dark;
            settings.RunAsAdministrator = true;
            settings.LeftClick = LeftClickAction.Menu;
            settings.SetHotkey(CaptureAction.Region, new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.F9));

            SettingsStore.Save(settings, path);
            AppSettings loaded = SettingsStore.Load(path);
            Check(loaded.SaveFolder == settings.SaveFolder, "keeps a path containing '='");
            Check(loaded.FileNameTemplate == "Snap {date}" && loaded.Format == ImageFileFormat.Jpg && loaded.JpegQuality == 70, "round-trips template, format, quality");
            Check(loaded.CopyToClipboard && !loaded.PlayShutterSound && loaded.IncludeCursor && loaded.ShowMagnifier && loaded.DelaySeconds == 5, "round-trips flags and delay");
            Check(loaded.ThumbnailSeconds == 0, "round-trips a screenshot preview without a timeout");
            Check(!AppSettings.CreateDefault().ShowMagnifier && !AppSettings.CreateDefault().IncludeCursor, "magnifier and cursor are off by default");
            Check(loaded.Language == "th" && loaded.RecordFormat == RecordingFormat.Mp4 && loaded.RecordFramesPerSecond == 20 && loaded.RecordMaxSeconds == 90, "round-trips language and recording options");
            Check(AppSettings.CreateDefault().Theme == ThemeChoice.System && loaded.Theme == ThemeChoice.Dark, "the theme follows Windows by default and round-trips");
            Check(!AppSettings.CreateDefault().RunAsAdministrator && loaded.RunAsAdministrator, "run as administrator is off by default and round-trips");
            Check(loaded.GetHotkey(CaptureAction.Region).Equals(new Hotkey(HotkeyModifiers.Control | HotkeyModifiers.Alt, Keys.F9)), "round-trips a custom hotkey");
            Check(AppSettings.CreateDefault().LeftClick == LeftClickAction.Dialog && loaded.LeftClick == LeftClickAction.Menu, "a left click opens the centred window by default; the choice round-trips");

            File.WriteAllLines(path, new[] { "JpegQuality=999", "DelaySeconds=abc", "Hotkey.Region=nonsense", "Language=fr", "garbage line", "Format=Gif", "RecordFramesPerSecond=0", "Theme=5", "LeftClick=Banana" });
            AppSettings defaults = AppSettings.CreateDefault();
            AppSettings repaired = SettingsStore.Load(path);
            Check(repaired.ThumbnailSeconds == 6 && !repaired.CopyToClipboard, "older settings keep the six-second preview and automatic copy off by default");
            Check(repaired.JpegQuality == 100, "clamps an out-of-range number");
            Check(repaired.DelaySeconds == defaults.DelaySeconds && repaired.Language == defaults.Language && repaired.Format == defaults.Format, "ignores unparsable values");
            Check(repaired.GetHotkey(CaptureAction.Region).Equals(defaults.GetHotkey(CaptureAction.Region)), "ignores an invalid hotkey");
            Check(repaired.RecordFramesPerSecond == 1, "clamps frames per second to at least 1");
            Check(repaired.Theme == defaults.Theme && repaired.LeftClick == defaults.LeftClick, "ignores a theme or left-click choice that isn't one of the choices");
            Check(SettingsStore.Load(path + ".missing").SaveFolder == defaults.SaveFolder, "a missing file yields defaults");

            File.WriteAllLines(path, new[] { "ThumbnailSeconds=30", "CopyToClipboard=False" });
            loaded = SettingsStore.Load(path);
            Check(loaded.ThumbnailSeconds == 30 && !loaded.CopyToClipboard, "loads a timed preview and leaves automatic copy off");
            File.WriteAllLines(path, new[] { "ThumbnailSeconds=-1", "ThumbnailSeconds=2147483647", "ThumbnailSeconds=abc" });
            Check(SettingsStore.Load(path).ThumbnailSeconds == 6, "invalid preview durations leave the default in place");

            AppSettings copy = settings.Clone();
            copy.SetHotkey(CaptureAction.Region, new Hotkey(HotkeyModifiers.Shift, Keys.F1));
            Check(settings.GetHotkey(CaptureAction.Region).Key == Keys.F9, "Clone does not share the hotkey table");

            var seen = new HashSet<Hotkey>();
            Check(AppSettings.AllActions.All(action => seen.Add(defaults.GetHotkey(action))), "default hotkeys are unique");
        }
        finally
        {
            File.Delete(path);
        }
    }

    static void TestThumbnailDuration()
    {
        AppSettings settings = AppSettings.CreateDefault();
        AppSettings applied = null;
        using (var page = new SettingsPage(settings, value => applied = value, editing => { }, enabled => true, delegate { }))
        {
            var picker = page.Controls.OfType<SettingCard>().SelectMany(card => card.Controls.OfType<ThemedComboBox>())
                .Single(box => box.AccessibleName == Loc.T("settings.thumbnailDuration"));
            Check((string)picker.SelectedItem == string.Format(Loc.T("menu.timer.seconds"), 6), "settings display the default duration");
            picker.SelectedItem = Loc.T("settings.thumbnailUntilDismissed");
            Check(applied != null && applied.ThumbnailSeconds == 0, "selecting Until dismissed applies the persistent option");
        }

        var timerField = typeof(ThumbnailForm).GetField("dismissTimer", BindingFlags.NonPublic | BindingFlags.Instance);
        using (var image = new Bitmap(24, 24))
        {
            settings.ThumbnailSeconds = 10;
            using (var preview = new ThumbnailForm("capture.png", image, false, settings))
                Check(((Timer)timerField.GetValue(preview)).Interval == 10000, "a timed screenshot uses the selected duration");
            settings.ThumbnailSeconds = 0;
            using (var preview = new ThumbnailForm("capture.png", image, false, settings))
                Check(timerField.GetValue(preview) == null, "a persistent screenshot has no dismiss timer");
            using (var preview = new ThumbnailForm("recording.gif", image, true, settings))
                Check(((Timer)timerField.GetValue(preview)).Interval == 6000, "a recording preview keeps its six-second timeout");
        }
    }

    static void TestCaptureFileMenu()
    {
        AppSettings settings = AppSettings.CreateDefault();
        foreach (string path in new[] { "capture.png", "recording.gif" })
        {
            using (ContextMenuStrip menu = CaptureFileActions.BuildMenu(path, settings, delegate { }))
            {
                string[] labels = menu.Items.OfType<ToolStripMenuItem>().Select(item => item.Text).ToArray();
                Check(labels.Contains(Loc.T("thumb.copy")) && labels.Contains(Loc.T("thumb.copyPath")),
                    "the capture menu offers both Copy and Copy file path for " + path);
            }
        }
    }

    static void TestCaptureFileDrag()
    {
        const string path = @"C:\Temp\ภาพ ตัวอย่าง.png";
        DataObject data = CaptureFileActions.CreateDragData(path);
        Check(data.GetFileDropList().Cast<string>().SequenceEqual(new[] { path }), "a drag offers the original file to file targets");
        Check(data.GetText(TextDataFormat.UnicodeText) == "\"" + path + "\"", "a drag offers the quoted Unicode path to text targets");
    }

    static void TestOutputFiles()
    {
        var moment = new DateTime(2026, 10, 22, 1, 2, 3);
        Check(OutputFiles.BuildFileName("Shot {date} at {time}", moment) == "Shot 2026-10-22 at 01.02.03", "fills {date} and {time}");
        Check(OutputFiles.BuildFileName("a:b<c>", moment) == "a_b_c_", "replaces characters Windows forbids");
        Check(OutputFiles.BuildFileName("   ", moment) == "Screenshot", "falls back for an empty template");

        string folder = Path.Combine(Path.GetTempPath(), "snapshot-test-" + Guid.NewGuid());
        try
        {
            AppSettings settings = AppSettings.CreateDefault();
            settings.SaveFolder = folder;
            settings.FileNameTemplate = "fixed";
            using (var image = new Bitmap(20, 10))
            {
                string first = OutputFiles.SaveScreenshot(image, settings);
                string second = OutputFiles.SaveScreenshot(image, settings);
                Check(Path.GetFileName(first) == "fixed.png" && Path.GetFileName(second) == "fixed (2).png", "numbers duplicate names");

                settings.Format = ImageFileFormat.Jpg;
                byte[] jpeg = File.ReadAllBytes(OutputFiles.SaveScreenshot(image, settings));
                Check(jpeg[0] == 0xFF && jpeg[1] == 0xD8, "writes a real JPEG");
                settings.Format = ImageFileFormat.Bmp;
                Check(Path.GetExtension(OutputFiles.SaveScreenshot(image, settings)) == ".bmp", "writes a BMP");
            }
            Check(Path.GetFileName(OutputFiles.NextRecordingPath(settings, ".gif")).StartsWith("Screen Recording "), "recordings use their own name");
        }
        finally
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    static void TestLocalisation()
    {
        var usedKeys = new HashSet<string>();
        foreach (string file in Directory.GetFiles("src", "*.cs", SearchOption.AllDirectories))
            foreach (Match match in Regex.Matches(File.ReadAllText(file), "Loc\\.T\\(\"([^\"]+)\"\\)"))
                usedKeys.Add(match.Groups[1].Value);
        foreach (CaptureAction action in AppSettings.AllActions) usedKeys.Add("action." + action);
        foreach (MarkupTool tool in Enum.GetValues(typeof(MarkupTool))) usedKeys.Add("markup.tool." + tool);

        var known = new HashSet<string>(Loc.Keys);
        string[] missing = usedKeys.Where(key => !known.Contains(key)).ToArray();
        Check(missing.Length == 0, "every key used in code has a translation" + (missing.Length == 0 ? "" : ": " + string.Join(", ", missing)));
        Check(usedKeys.Count > 50, "found " + usedKeys.Count + " keys in use");

        Loc.Language = "th";
        Check(Loc.T("common.ok") == "ตกลง", "Thai text comes through the compiler intact");
        Loc.Language = "en";
        Check(Loc.T("common.ok") == "OK" && Loc.T("no.such.key") == "no.such.key", "English text, unknown keys echo back");
    }

    static void TestGifEncoder()
    {
        const int size = 128;
        var random = new Random(7);
        var noisy = new Bitmap(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                noisy.SetPixel(x, y, Color.FromArgb(random.Next(256), random.Next(256), random.Next(256)));
        Bitmap withBlue = Paint(noisy, Color.Blue, new Rectangle(10, 10, 30, 20));
        Bitmap withGreen = Paint(withBlue, Color.Lime, new Rectangle(70, 70, 20, 20));

        string path = Path.Combine(Path.GetTempPath(), "snapshot-test-" + Guid.NewGuid() + ".gif");
        try
        {
            using (FileStream stream = File.Create(path))
            {
                var encoder = new GifEncoder(stream, size, size);
                encoder.AddFrame(noisy, TimeSpan.FromMilliseconds(0));
                encoder.AddFrame(withBlue, TimeSpan.FromMilliseconds(100));
                encoder.AddFrame(withBlue, TimeSpan.FromMilliseconds(200)); // identical, must be merged into the previous frame
                encoder.AddFrame(withGreen, TimeSpan.FromMilliseconds(300));
                encoder.Finish(TimeSpan.FromMilliseconds(500));
            }

            using (Image gif = Image.FromFile(path))
            {
                Check(gif.GetFrameCount(FrameDimension.Time) == 3, "an unchanged frame is merged (3 frames from 4)");
                byte[] delays = gif.GetPropertyItem(0x5100).Value;
                Check(BitConverter.ToInt32(delays, 0) == 10 && BitConverter.ToInt32(delays, 4) == 20 && BitConverter.ToInt32(delays, 8) == 20, "frame delays follow the timestamps (merged frame lasts 200 ms)");

                gif.SelectActiveFrame(FrameDimension.Time, 0);
                int wrongPixels = CountPixelsDifferingFromQuantized(new Bitmap(gif), noisy);
                Check(wrongPixels == 0, "LZW round-trips a noisy frame exactly (" + wrongPixels + " wrong of " + size * size + ")");

                gif.SelectActiveFrame(FrameDimension.Time, 1);
                Check(NearlyEqual(new Bitmap(gif).GetPixel(20, 15), Color.Blue), "second frame holds the blue square");
                gif.SelectActiveFrame(FrameDimension.Time, 2);
                Check(NearlyEqual(new Bitmap(gif).GetPixel(80, 80), Color.Lime), "third frame holds the green square");
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    sealed class RecordingProbe : IFrameEncoder
    {
        readonly ScreenRecorder recorder;
        public Bitmap Frame;
        public bool Reused = true;
        public int FrameCount;
        public bool Finished;

        public RecordingProbe(ScreenRecorder recorder) { this.recorder = recorder; }

        public void AddFrame(Bitmap frame, TimeSpan timestamp)
        {
            if (FrameCount == 0) Frame = frame;
            else Reused &= ReferenceEquals(Frame, frame);
            if (++FrameCount == 3) recorder.Stop();
        }

        public void Finish(TimeSpan timestamp) { Finished = true; }
    }

    static void TestRecordingFrameReuse()
    {
        var recorder = new ScreenRecorder();
        var probe = new RecordingProbe(recorder);
        var settings = AppSettings.CreateDefault();
        settings.RecordFramesPerSecond = 15;
        var result = new RecordingResult();
        typeof(ScreenRecorder).GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(
            recorder, new object[] { new Rectangle(Screen.PrimaryScreen.Bounds.Location, new Size(32, 32)), settings, probe, result });
        using (result.FirstFrame)
        {
            Check(probe.FrameCount == 3 && probe.Finished && probe.Reused, "three recording frames reuse one capture bitmap and finish the encoder");
            Check(result.FirstFrame != null && !ReferenceEquals(result.FirstFrame, probe.Frame) && result.FirstFrame.Width == 32,
                "the preview remains available after the reusable frame is disposed");
        }
    }

    static Bitmap Paint(Bitmap original, Color color, Rectangle area)
    {
        var copy = new Bitmap(original);
        using (Graphics graphics = Graphics.FromImage(copy))
        using (var brush = new SolidBrush(color))
            graphics.FillRectangle(brush, area);
        return copy;
    }

    static int CountPixelsDifferingFromQuantized(Bitmap decoded, Bitmap original)
    {
        int wrong = 0;
        for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
            {
                Color expected = Quantize(original.GetPixel(x, y));
                Color actual = decoded.GetPixel(x, y);
                if (expected.R != actual.R || expected.G != actual.G || expected.B != actual.B) wrong++;
            }
        return wrong;
    }

    // Mirrors the encoder's fixed 6x7x6 palette.
    static Color Quantize(Color color)
    {
        return Color.FromArgb(Level(color.R, 6) * 255 / 5, Level(color.G, 7) * 255 / 6, Level(color.B, 6) * 255 / 5);
    }

    static int Level(int value, int levels)
    {
        return (value * (levels - 1) + 127) / 255;
    }

    static bool NearlyEqual(Color first, Color second)
    {
        return Math.Abs(first.R - second.R) < 3 && Math.Abs(first.G - second.G) < 3 && Math.Abs(first.B - second.B) < 3;
    }

    static void TestAnnotations()
    {
        using (var canvas = new Bitmap(360, 200))
        {
            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                graphics.Clear(Color.White);
                for (int x = 0; x < 360; x += 12)
                    graphics.DrawString("secret", new Font("Segoe UI", 12f), Brushes.Black, x % 120 + 200, (x / 120) * 30 + 20);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                var pen = new PenAnnotation(Color.Red, 4f, new Point(10, 10));
                pen.Drag(new Point(10, 10), new Point(60, 40));
                pen.Drag(new Point(10, 10), new Point(110, 20));
                var arrow = new ArrowAnnotation(Color.Blue, 5f);
                arrow.Drag(new Point(20, 120), new Point(170, 70));
                var rectangle = new RectangleAnnotation(Color.Green, 3f);
                rectangle.Drag(new Point(30, 140), new Point(150, 190));
                var ellipse = new EllipseAnnotation(Color.Orange, 3f);
                ellipse.Drag(new Point(160, 130), new Point(230, 190));
                var text = new TextAnnotation(Color.Purple, 4f, new Point(120, 10), "Hello");
                var blur = new PixelateAnnotation();
                blur.Drag(new Point(200, 10), new Point(350, 100));

                foreach (Annotation annotation in new Annotation[] { pen, arrow, rectangle, ellipse, text, blur })
                    annotation.Draw(graphics, new Bitmap(canvas));
            }
            canvas.Save(Path.Combine(OutputFolder, "annotations.png"));
            Check(canvas.GetPixel(60, 190).ToArgb() != Color.White.ToArgb() || canvas.GetPixel(30, 160).ToArgb() != Color.White.ToArgb(), "annotations changed the picture (see tests\\out\\annotations.png)");
        }
    }

    static void TestCrop()
    {
        var frame = new Rectangle(100, 100, 200, 100);
        var handles = new Dictionary<Point, CropEdges>
        {
            { new Point(100, 100), CropEdges.Left | CropEdges.Top }, { new Point(200, 100), CropEdges.Top }, { new Point(300, 100), CropEdges.Right | CropEdges.Top },
            { new Point(100, 150), CropEdges.Left }, { new Point(200, 150), CropEdges.Move }, { new Point(300, 150), CropEdges.Right },
            { new Point(100, 200), CropEdges.Left | CropEdges.Bottom }, { new Point(200, 200), CropEdges.Bottom }, { new Point(305, 205), CropEdges.Right | CropEdges.Bottom },
            { new Point(50, 150), CropEdges.None }
        };
        foreach (KeyValuePair<Point, CropEdges> handle in handles)
            Check(CropFrame.HitTest(frame, handle.Key, 8) == handle.Value, "crop frame at " + handle.Key + " grabs " + handle.Value);
        Check(CropFrame.Adjust(frame, CropEdges.Left, new Size(500, 0), new Rectangle(0, 0, 400, 300)).Width == CropFrame.MinimumSize, "a side cannot be dragged past the opposite side");

        var source = new Bitmap(200, 100);
        using (Graphics graphics = Graphics.FromImage(source))
        {
            graphics.Clear(Color.White);
            graphics.FillRectangle(Brushes.Blue, 100, 50, 100, 50);
        }
        using (var canvas = new MarkupCanvas(source) { Size = new Size(400, 300) })
        {
            // With the crop tool the canvas shows the whole 200x100 image at full size, centred at (100, 100).
            canvas.Tool = MarkupTool.Crop;
            DragOnCanvas(canvas, new Point(200, 150), new Point(200, 150));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(200, 100), "a click with the crop tool leaves the picture whole");

            DragOnCanvas(canvas, new Point(300, 150), new Point(260, 150));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(160, 100), "dragging the right side crops from the right, got " + result.Size);

            DragOnCanvas(canvas, new Point(100, 100), new Point(140, 130));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(120, 70), "dragging the top-left corner crops from both sides, got " + result.Size);

            DragOnCanvas(canvas, new Point(200, 165), new Point(180, 155));
            using (Bitmap result = canvas.RenderResult())
            {
                Check(result.Size == new Size(120, 70), "dragging inside the frame moves it without resizing");
                Check(NearlyEqual(result.GetPixel(70, 20), Color.White) && NearlyEqual(result.GetPixel(90, 40), Color.Blue), "the moved frame keeps the pixels under it");
            }

            DragOnCanvas(canvas, new Point(200, 165), new Point(0, 165));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(120, 70), "a moved frame stops at the picture's edge");

            DragOnCanvas(canvas, new Point(290, 190), new Point(230, 140));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(60, 50), "dragging outside the frame draws a new one, got " + result.Size);

            DragOnCanvas(canvas, new Point(290, 190), new Point(300, 200));
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(70, 60), "the frame can grow back out with the crop tool, got " + result.Size);
            using (var render = new Bitmap(canvas.Width, canvas.Height))
            {
                canvas.DrawToBitmap(render, new Rectangle(Point.Empty, canvas.Size));
                render.Save(Path.Combine(OutputFolder, "markup-crop.png"));
            }

            // Other tools show only the cropped 70x60 area, centred at (165, 120).
            canvas.Tool = MarkupTool.Rectangle;
            canvas.StrokeColor = Color.Red;
            DragOnCanvas(canvas, new Point(167, 122), new Point(175, 130));
            using (Bitmap result = canvas.RenderResult())
                Check(NearlyEqual(result.GetPixel(2, 2), Color.Red), "drawing after a crop lands where the cropped preview shows it");

            canvas.Undo();
            canvas.Undo();
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(60, 50), "undo restores the previous crop");
            for (int i = 0; i < 5; i++) canvas.Undo();
            using (Bitmap result = canvas.RenderResult())
                Check(result.Size == new Size(200, 100), "undo removes the crop");
        }
    }

    static void DragOnCanvas(MarkupCanvas canvas, Point from, Point to)
    {
        foreach (string name in new[] { "OnMouseDown", "OnMouseMove", "OnMouseUp" })
        {
            Point at = name == "OnMouseDown" ? from : to;
            typeof(MarkupCanvas).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(canvas, new object[] { new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0) });
        }
    }

    static void TestScreenCapture()
    {
        using (Bitmap withoutCursor = ScreenCapture.CopyArea(new Rectangle(0, 0, 200, 100), false))
        using (Bitmap withCursor = ScreenCapture.CopyArea(new Rectangle(0, 0, 200, 100), true))
            Check(withoutCursor.Size == new Size(200, 100) && withCursor.Size == new Size(200, 100), "CopyArea returns the requested size, with and without the cursor");
        Check(WindowFinder.GetVisibleWindowBounds().Count > 0, "finds visible windows on this desktop");
    }

    static void TestShutterSound()
    {
        byte[] wav = (byte[])typeof(ShutterSound).GetMethod("BuildWav", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        Check(wav.Length > 44 && System.Text.Encoding.ASCII.GetString(wav, 0, 4) == "RIFF" && System.Text.Encoding.ASCII.GetString(wav, 8, 4) == "WAVE", "synthesised sound is a valid WAV header (" + wav.Length + " bytes)");
        Check(wav.Skip(44).Any(value => value != 0), "synthesised sound is not silent");
    }

    static void TestOcr()
    {
        using (var image = new Bitmap(520, 120))
        {
            using (Graphics graphics = Graphics.FromImage(image))
            {
                graphics.Clear(Color.White);
                graphics.DrawString("Hello World 12345", new Font("Segoe UI", 28f), Brushes.Black, 10, 25);
            }
            try
            {
                string text = OcrService.Recognize(image);
                Check(text.Contains("Hello") && text.Contains("12345"), "reads rendered text: [" + text + "]");
            }
            catch (InvalidOperationException error)
            {
                Console.WriteLine("  skip " + error.Message);
            }
        }
    }

    static void TestElevation()
    {
        Check(Elevation.ShouldRestartElevated(true, false, new[] { "--startup" }), "restarts elevated when the setting is on and the app isn't");
        Check(!Elevation.ShouldRestartElevated(false, false, new string[0]) && !Elevation.ShouldRestartElevated(true, true, new string[0]), "stays put when the setting is off or already elevated");
        Check(!Elevation.ShouldRestartElevated(true, false, new[] { "--RESTART" }), "a restarted copy never restarts again, so a prompt that can't elevate can't loop");
        Check(Elevation.RestartArguments(new[] { "--startup", "--restart" }) == "--startup --restart" && Elevation.RestartArguments(new string[0]) == "--restart", "keeps --startup and adds --restart once");

        string name = "Snapshot.Test." + Guid.NewGuid();
        bool created;
        using (var mutex = new System.Threading.Mutex(true, name, out created, Elevation.SharedMutexSecurity()))
        {
            var user = System.Security.Principal.WindowsIdentity.GetCurrent().User;
            var rules = mutex.GetAccessControl().GetAccessRules(true, false, typeof(System.Security.Principal.SecurityIdentifier)).Cast<System.Security.AccessControl.MutexAccessRule>();
            Check(created && rules.Any(rule => rule.IdentityReference.Equals(user) && rule.MutexRights == System.Security.AccessControl.MutexRights.FullControl), "the single-instance mutex grants the signed-in user, so a normal launch can reach an elevated copy");
        }
    }

    static void TestUpdateChecker()
    {
        Check(UpdateChecker.ParseTag("v1.2") == new Version(1, 2, 0) && UpdateChecker.ParseTag("1.2.3-beta") == new Version(1, 2, 3), "parses v-prefixed and pre-release tags");
        Check(UpdateChecker.ParseTag("latest") == null && UpdateChecker.ParseTag(null) == null, "rejects tags that are not versions");
        Check(UpdateChecker.ParseTag(AppInfo.Version) != null, "AppInfo.Version is a valid version");

        string page = AppInfo.RepositoryUrl + "/releases/tag/v99.0.0";
        UpdateChecker.Release newer = UpdateChecker.ParseRelease("{\"tag_name\":\"v99.0.0\",\"html_url\":\"" + page + "\",\"assets\":[]}");
        Check(newer != null && newer.PageUrl == page && UpdateChecker.IsNewerThanCurrent(newer), "a higher release is offered");
        UpdateChecker.Release same = UpdateChecker.ParseRelease("{\"tag_name\":\"v" + AppInfo.Version + "\",\"html_url\":\"" + page + "\"}");
        Check(!UpdateChecker.IsNewerThanCurrent(same) && !UpdateChecker.IsNewerThanCurrent(null), "the same version or no release is not offered");
        Check(UpdateChecker.ParseRelease("{\"tag_name\":\"v99.0.0\",\"html_url\":\"https://example.com/x\"}") == null, "ignores a page outside this repository");

        string download = UpdateChecker.DownloadUrlPrefix + "v99.0.0/";
        string assets = "[{\"name\":\"Snapshot-Setup-99.0.0.exe\",\"browser_download_url\":\"" + download + "Snapshot-Setup-99.0.0.exe\"},"
            + "{\"name\":\"SHA256SUMS.txt\",\"browser_download_url\":\"" + download + "SHA256SUMS.txt\"}]";
        UpdateChecker.Release installable = UpdateChecker.ParseRelease("{\"tag_name\":\"v99.0.0\",\"html_url\":\"" + page + "\",\"assets\":" + assets + "}");
        Check(installable.InstallerName == "Snapshot-Setup-99.0.0.exe" && installable.InstallerUrl == download + "Snapshot-Setup-99.0.0.exe" && installable.ChecksumsUrl == download + "SHA256SUMS.txt", "finds the installer and checksums of the release");
        string foreignAssets = assets.Replace(UpdateChecker.DownloadUrlPrefix, "https://example.com/");
        Check(UpdateChecker.ParseRelease("{\"tag_name\":\"v99.0.0\",\"html_url\":\"" + page + "\",\"assets\":" + foreignAssets + "}").InstallerUrl == null, "ignores downloads hosted elsewhere");
        string noSums = "[{\"name\":\"Snapshot-Setup-99.0.0.exe\",\"browser_download_url\":\"" + download + "Snapshot-Setup-99.0.0.exe\"}]";
        Check(UpdateChecker.ParseRelease("{\"tag_name\":\"v99.0.0\",\"html_url\":\"" + page + "\",\"assets\":" + noSums + "}").InstallerUrl == null, "no checksum file means no in-app install");

        string hash = new string('a', 64);
        string sums = hash + "  Snapshot-1.0.0-portable.zip\n" + hash.Replace('a', 'B') + "  Snapshot-Setup-99.0.0.exe\r\n";
        Check(UpdateInstaller.ExpectedHash(sums, "Snapshot-Setup-99.0.0.exe") == hash.Replace('a', 'b'), "reads the installer's line from SHA256SUMS.txt");
        Check(UpdateInstaller.ExpectedHash(sums, "missing.exe") == null && UpdateInstaller.ExpectedHash("xyz  Snapshot-Setup-99.0.0.exe", "Snapshot-Setup-99.0.0.exe") == null, "rejects missing or malformed hashes");

        string file = Path.Combine(Path.GetTempPath(), "snapshot-hash-test.txt");
        File.WriteAllText(file, "abc");
        Check(UpdateInstaller.Sha256Of(file) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "SHA-256 matches the known value for \"abc\"");
        File.Delete(file);
    }

    static void TestRecentCaptures()
    {
        string path = Path.Combine(Path.GetTempPath(), "snapshot-recent-test.txt");
        File.Delete(path);
        try
        {
            for (int index = 0; index < RecentCaptures.MaxEntries + 5; index++)
            {
                int captured = index;
                RecentCaptures.Update(path, entries => entries.Insert(0, "C:\\shots\\" + captured + ".png"));
            }
            List<string> loaded = RecentCaptures.Load(path);
            Check(loaded.Count == RecentCaptures.MaxEntries, "keeps at most " + RecentCaptures.MaxEntries + " entries (" + loaded.Count + ")");
            Check(loaded[0].EndsWith("\\" + (RecentCaptures.MaxEntries + 4) + ".png"), "newest entry comes first");

            RecentCaptures.Update(path, entries => entries.Insert(0, loaded[5].ToUpperInvariant()));
            Check(RecentCaptures.Load(path).Count(entry => entry.Equals(loaded[5], StringComparison.OrdinalIgnoreCase)) == 1, "a re-added path is not duplicated");
            Check(RecentCaptures.Load(path + ".missing").Count == 0, "a missing file is an empty list");
        }
        finally
        {
            File.Delete(path);
        }
    }

    static void TestTheme()
    {
        byte[] palette = new byte[32];
        for (int index = 0; index < 8; index++) { palette[index * 4] = (byte)(index * 10); palette[index * 4 + 1] = 1; palette[index * 4 + 2] = 2; }
        Check(Theme.AccentFromPalette(palette, true).R == 10 && Theme.AccentFromPalette(palette, false).R == 40, "dark uses a light accent shade, light uses a dark one");
        Check(Theme.AccentFromPalette(null, false).ToArgb() != 0, "falls back to a default accent");
        string[] glyphs = typeof(Glyphs).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral).Select(field => (string)field.GetValue(null)).ToArray();
        Check(glyphs.All(glyph => glyph.Length == 1 && glyph[0] >= '\uE000' && glyph[0] <= '\uF8FF'), "every glyph is a single icon-font code point");
        using (var button = new ThemedButton())
            Check(Theme.HandCursor.Handle == NativeMethods.LoadCursor(IntPtr.Zero, (IntPtr)NativeMethods.IdcHand) && Theme.HandCursor.Handle != Cursors.Hand.Handle && button.Cursor == Theme.HandCursor,
                "controls point with Windows' own hand, which follows the display scale, not WinForms' 32 px one");
    }

    static void TestRenderedForms()
    {
        Loc.Language = "en";
        AppSettings settings = AppSettings.CreateDefault();
        foreach (bool isDark in new[] { false, true })
        {
            Theme.Override(isDark);
            string theme = isDark ? "dark" : "light";
            foreach (string language in new[] { "en", "th" })
            {
                Loc.Language = language;
                using (var dialog = new TrayDialog(new FakeHomeHost(settings), delegate { }))
                {
                    RenderDrawn(dialog, "tray-dialog-" + language + "-" + theme);
                    List<CardButton> rows = FindAll<CardButton>(dialog);
                    Check(rows.Count == AppSettings.AllActions.Length && FindAll<ThemedComboBox>(dialog).Count == 1 && FindAll<SettingCard>(dialog).Count == 2,
                        "the tray window has a row per capture, the timer and the save folder");
                    Check(dialog.ClientSize == new Size(DisplayScale.Scale(440), DisplayScale.Scale(520)), "the tray window is 440 × 520 at 100%, like Display Control's and Script Tray's");
                    Control body = rows[0].Parent;
                    Check(body.Controls.Cast<Control>().All(c => c.Bottom <= body.ClientSize.Height) && rows.All(r => r.Width == body.ClientSize.Width),
                        "everything fits in the tray window without scrolling, at its full width");
                    ThemedButton close = FindAll<ThemedButton>(dialog).Single(b => b.AccessibleName == Loc.T("tray.close"));
                    Check(close.IsIconOnly && close.Width == DisplayScale.Scale(32) && close.Height == close.Width,
                        "the close button's hover target is a 32 × 32 square");
                    Point closeCorner = dialog.PointToClient(close.PointToScreen(new Point(close.Width, 0)));
                    Check(closeCorner.X == dialog.ClientSize.Width - DisplayScale.Scale(16) && closeCorner.Y == DisplayScale.Scale(16) && close.Parent.Bottom <= body.Top,
                        "the tray window's close button sits at the top right, 16 px in, above the rows");
                    Check(dialog.Icon == ThemedForm.AppIcon, "the tray window shows the app's icon");
                }
                using (var home = new HomeForm(new FakeHomeHost(settings)))
                {
                    Check(home.Icon == ThemedForm.AppIcon, "Home shows the app's icon");
                    foreach (HomePage page in Enum.GetValues(typeof(HomePage)))
                    {
                        home.ShowPage(page);
                        RenderForm(home, "home-" + page.ToString().ToLowerInvariant() + "-" + language + "-" + theme);
                        if (page == HomePage.Settings) RenderScrolled(home, "home-settings-" + language + "-" + theme);
                    }
                }
            }
        }
        Theme.Override(false);
        Loc.Language = "en";
        CaptureAction captured = CaptureAction.Record;
        bool wasCaptured = false;
        using (var dialog = new TrayDialog(new FakeHomeHost(settings), action => { captured = action; wasCaptured = true; }) { Location = new Point(OffScreenCoordinate, OffScreenCoordinate) })
        {
            dialog.Show();
            Application.DoEvents();
            CardButton first = FindAll<CardButton>(dialog).First();
            typeof(CardButton).GetMethod("RaiseActivated", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(first, null);
            Application.DoEvents();
            Check(wasCaptured && captured == AppSettings.AllActions[0] && dialog.IsDisposed, "a tile in the tray window closes it and starts that capture");
        }

        string imagePath = Path.Combine(OutputFolder, "sample.png");
        using (Bitmap sample = BuildSampleScreenshot(900, 540))
        {
            sample.Save(imagePath);
            foreach (bool isDark in new[] { false, true })
            {
                Theme.Override(isDark);
                using (var editor = new MarkupEditorForm(imagePath, settings))
                    RenderForm(editor, "markup-editor-" + (isDark ? "dark" : "light"));
                using (var prompt = new TextPromptForm())
                    RenderForm(prompt, "text-prompt-" + (isDark ? "dark" : "light"));
                using (var menu = CaptureFileActions.BuildMenu(imagePath, settings, delegate { }))
                    RenderMenu(menu, "menu-" + (isDark ? "dark" : "light"));
                using (ContextMenuStrip trayMenu = BuildTrayLikeMenu(settings))
                    RenderMenu(trayMenu, "menu-tray-" + (isDark ? "dark" : "light"));
                using (ContextMenuStrip capturesMenu = BuildCapturesLikeMenu(settings))
                    RenderMenu(capturesMenu, "menu-tray-captures-" + (isDark ? "dark" : "light"));
            }
            Theme.Override(false);

            using (var thumbnail = new ThumbnailForm(imagePath, sample, false, settings))
                RenderForm(thumbnail, "thumbnail-image");
            using (var recordingThumbnail = new ThumbnailForm(Path.Combine(OutputFolder, "sample.gif"), sample, true, settings))
                RenderForm(recordingThumbnail, "thumbnail-recording");

            RenderSelector(sample);
        }

        using (Icon idle = TrayIcons.CreateIdle())
        using (Icon recording = TrayIcons.CreateRecording())
        {
            SaveEnlarged(idle.ToBitmap(), "tray-idle");
            SaveEnlarged(recording.ToBitmap(), "tray-recording");
        }
        Check(true, "forms rendered to " + OutputFolder);
    }

    // The settings page is taller than the window; render each screenful.
    static void RenderScrolled(HomeForm home, string name)
    {
        var page = FindControl<SettingsPage>(home);
        int screen = 1;
        while (page.VerticalScroll.Value + page.ClientSize.Height < page.DisplayRectangle.Height && screen < 6)
        {
            page.AutoScrollPosition = new Point(0, page.ClientSize.Height * screen);
            screen++;
            RenderForm(home, name + "-" + screen);
        }
    }

    static T FindControl<T>(Control parent) where T : Control
    {
        foreach (Control child in parent.Controls)
        {
            if (child is T) return (T)child;
            T found = FindControl<T>(child);
            if (found != null) return found;
        }
        return null;
    }

    static void RenderMenu(ContextMenuStrip menu, string name)
    {
        menu.Show(new Point(OffScreenCoordinate, OffScreenCoordinate));
        Application.DoEvents();
        using (var bitmap = new Bitmap(menu.Width, menu.Height))
        {
            menu.DrawToBitmap(bitmap, new Rectangle(0, 0, menu.Width, menu.Height));
            bitmap.Save(Path.Combine(OutputFolder, name + ".png"));
        }
        menu.Close();
    }

    // Same items and styling as the tray's right-click menu, without starting the tray context.
    static ContextMenuStrip BuildTrayLikeMenu(AppSettings settings)
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.open"), Glyphs.Camera, null).Font = Theme.BodyStrong;
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.settings"), Glyphs.Settings, null);
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.checkUpdates"), Glyphs.Sync, null);
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.exit"), Glyphs.Close, null);
        return menu;
    }

    // Same items and styling as the tray's left-click menu ("Menu where you click").
    static ContextMenuStrip BuildCapturesLikeMenu(AppSettings settings)
    {
        ContextMenuStrip menu = ThemedMenu.Create();
        foreach (CaptureAction action in AppSettings.AllActions)
            ThemedMenu.AddItem(menu.Items, Loc.T("action." + action), Glyphs.For(action), null).ShortcutKeyDisplayString = settings.GetHotkey(action).ToString();
        menu.Items.Add(new ToolStripSeparator());
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.timer"), Glyphs.Timer, null).DropDownItems.Add("-");
        ThemedMenu.AddItem(menu.Items, Loc.T("menu.openFolder"), Glyphs.Folder, null);
        return menu;
    }

    static List<T> FindAll<T>(Control root) where T : Control
    {
        var found = new List<T>();
        foreach (Control child in root.Controls)
        {
            var match = child as T;
            if (match != null) found.Add(match);
            found.AddRange(FindAll<T>(child));
        }
        return found;
    }

    class FakeHomeHost : IHomeHost
    {
        readonly AppSettings settings;
        public FakeHomeHost(AppSettings settings) { this.settings = settings; }
        public AppSettings Settings { get { return settings; } }
        public bool IsRecording { get { return false; } }
        public void CaptureFromHome(CaptureAction action) { }
        public void ApplySettings(AppSettings changed) { }
        public void SetHotkeyEditing(bool isEditing) { }
        public bool SetRunAsAdministrator(bool enabled) { return enabled; }
        public void CheckForUpdates() { }
        public void OpenSaveFolder() { }
    }

    static void RenderSelector(Bitmap sample)
    {
        var windows = new List<Rectangle> { new Rectangle(100, 80, 500, 300) };
        foreach (bool showMagnifier in new[] { true, false })
        {
            using (var selector = new RegionSelectorForm(sample, new Rectangle(0, 0, sample.Width, sample.Height), windows, SelectionMode.Region, showMagnifier))
            {
                SetField(selector, "cursorPoint", new Point(520, 300));
                SetField(selector, "selection", new Rectangle(200, 150, 320, 150));
                typeof(RegionSelectorForm).GetMethod("RefreshLoupe", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(selector, null);
                var loupeBounds = (Rectangle)selector.GetType().GetField("loupeBounds", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(selector);
                Check(loupeBounds.IsEmpty == !showMagnifier, "magnifier is " + (showMagnifier ? "shown" : "hidden") + " when the setting says so");
                RenderForm(selector, showMagnifier ? "selector-region" : "selector-region-no-magnifier");
            }
        }
        using (var selector = new RegionSelectorForm(sample, new Rectangle(0, 0, sample.Width, sample.Height), windows, SelectionMode.Window, false))
        {
            SetField(selector, "cursorPoint", new Point(300, 200));
            typeof(RegionSelectorForm).GetMethod("UpdateHoveredWindow", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(selector, null);
            RenderForm(selector, "selector-window");
        }
    }

    static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }

    // For a frameless window far off-screen in the dark theme, PrintWindow leaves some child windows pure black, while
    // DrawToBitmap misses native drop-downs; pure black is in neither theme's palette, so its holes are filled from the drawing.
    static void RenderDrawn(Form form, string name)
    {
        RenderForm(form, name);
        string path = Path.Combine(OutputFolder, name + ".png");
        Bitmap printed;
        using (var saved = new Bitmap(path)) printed = new Bitmap(saved);
        using (printed)
        using (var drawn = new Bitmap(form.Width, form.Height))
        {
            form.DrawToBitmap(drawn, new Rectangle(0, 0, form.Width, form.Height));
            int black = Color.Black.ToArgb();
            for (int y = 0; y < printed.Height; y++)
                for (int x = 0; x < printed.Width; x++)
                    if (printed.GetPixel(x, y).ToArgb() == black) printed.SetPixel(x, y, drawn.GetPixel(x, y));
            printed.Save(path);
        }
    }

    static void RenderForm(Form form, string name)
    {
        // Child controls only paint once the window is shown, so it is shown far off-screen without activation.
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(OffScreenCoordinate, OffScreenCoordinate);
        form.CreateControl();
        ShowWindow(form.Handle, ShowNoActivate);
        Application.DoEvents();
        form.PerformLayout();
        form.Refresh();
        // PrintWindow reads what DWM has composed, so wait for it to catch up with the paint.
        DwmFlush();
        DwmFlush();
        using (var bitmap = new Bitmap(form.Width, form.Height))
        {
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                IntPtr deviceContext = graphics.GetHdc();
                bool printed = PrintWindow(form.Handle, deviceContext, PrintWindowRenderFullContent);
                graphics.ReleaseHdc(deviceContext);
                if (!printed || IsBlank(bitmap)) form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
            }
            bitmap.Save(Path.Combine(OutputFolder, name + ".png"));
        }
        ShowWindow(form.Handle, HideWindow);
    }

    // Samples the middle row; a window DWM hasn't composed yet comes back solid black.
    static bool IsBlank(Bitmap bitmap)
    {
        int y = bitmap.Height / 2;
        // From inside the edges: a frameless window draws its own outline there.
        for (int x = 2; x < bitmap.Width - 2; x += 7)
            if (bitmap.GetPixel(x, y).ToArgb() != Color.Black.ToArgb()) return false;
        return true;
    }

    static void SaveEnlarged(Bitmap icon, string name)
    {
        using (var enlarged = new Bitmap(icon.Width * 8, icon.Height * 8))
        using (Graphics graphics = Graphics.FromImage(enlarged))
        {
            graphics.Clear(Color.DimGray);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.DrawImage(icon, 0, 0, enlarged.Width, enlarged.Height);
            enlarged.Save(Path.Combine(OutputFolder, name + ".png"));
        }
    }

    static Bitmap BuildSampleScreenshot(int width, int height)
    {
        var bitmap = new Bitmap(width, height);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        using (var background = new LinearGradientBrush(new Rectangle(0, 0, width, height), Color.SteelBlue, Color.Lavender, 45f))
        {
            graphics.FillRectangle(background, 0, 0, width, height);
            graphics.FillRectangle(Brushes.White, 100, 80, 500, 300);
            graphics.DrawString("Sample window", new Font("Segoe UI", 16f), Brushes.Black, 120, 100);
            graphics.DrawString("Password: hunter2", new Font("Segoe UI", 12f), Brushes.DarkRed, 120, 160);
        }
        return bitmap;
    }
}
