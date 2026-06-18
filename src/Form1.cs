using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace BinCopy
{
    public partial class Form1 : Form
    {
        // Unique prefix/suffix that won't occur naturally in clipboard text
        private const string Prefix = "\u00AB\u00ABBINCOPY|1|";
        private const string Suffix = "\u00BB\u00BB";

        private bool _selfChange;
        private uint _selfSequence;
        // private Icon? _customIcon;

        // Win32 interop for clipboard monitoring
        private const int WM_CLIPBOARDUPDATE = 0x031D;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern uint GetClipboardSequenceNumber();

        public Form1()
        {
            InitializeComponent();
            // _customIcon = CreateCustomIcon();
            // _notifyIcon.Icon = _customIcon;
        }

        /* Temporarily disabled - will add custom icon later
        private static Icon CreateCustomIcon()
        {
            int size = 32;
            var bitmap = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Draw clipboard rectangle (light blue)
                var clipboardRect = new Rectangle(4, 4, 14, 18);
                using var clipBrush = new SolidBrush(Color.FromArgb(100, 150, 230));
                g.FillRectangle(clipBrush, clipboardRect);
                using var clipPen = new Pen(Color.FromArgb(50, 100, 180), 2);
                g.DrawRectangle(clipPen, clipboardRect);

                // Draw clipboard clip
                g.FillRectangle(Brushes.Gray, 8, 2, 6, 4);

                // Draw transfer arrows (right and down - representing bidirectional)
                using var arrowPen = new Pen(Color.FromArgb(255, 140, 0), 2.5f);
                arrowPen.EndCap = System.Drawing.Drawing2D.LineCap.ArrowAnchor;

                // Arrow pointing right
                g.DrawLine(arrowPen, 19, 11, 28, 11);

                // Arrow pointing down-left (return)
                g.DrawLine(arrowPen, 26, 15, 14, 26);

                // "01" binary indicator (small text for encoding)
                using var font = new Font("Arial", 6, FontStyle.Bold);
                g.DrawString("01", font, Brushes.White, new PointF(20, 18));
            }

            IntPtr hIcon = bitmap.GetHicon();
            Icon icon = Icon.FromHandle(hIcon);
            return icon;
        }
        */

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            AddClipboardFormatListener(Handle);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            RemoveClipboardFormatListener(Handle);
            _notifyIcon.Visible = false;
            // _customIcon?.Dispose();
            base.OnFormClosed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_CLIPBOARDUPDATE)
            {
                OnClipboardChanged();
            }
            base.WndProc(ref m);
        }

        // --- Event handlers ---

        private void NotifyIcon_MouseClick(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                EncodeClipboard();
            }
        }

        private void EncodeMenuItem_Click(object? sender, EventArgs e)
        {
            EncodeClipboard();
        }

        private void ExitMenuItem_Click(object? sender, EventArgs e)
        {
            Application.Exit();
        }

        // --- Clipboard monitoring ---

        private void OnClipboardChanged()
        {
            // Ignore our own changes
            uint seq = GetClipboardSequenceNumber();
            if (_selfChange || seq == _selfSequence)
            {
                return;
            }

            try
            {
                var dataObj = Clipboard.GetDataObject();
                if (dataObj == null) return;

                // Check if clipboard contains our encoded text
                if (dataObj.GetDataPresent(DataFormats.UnicodeText))
                {
                    string? text = dataObj.GetData(DataFormats.UnicodeText) as string;
                    if (text != null && text.StartsWith(Prefix) && text.EndsWith(Suffix))
                    {
                        DecodeAndRestore(text);
                    }
                }
            }
            catch
            {
                // Clipboard may be locked by another process
            }
        }

        // --- Encode: non-text clipboard data → base64 text ---

        private void EncodeClipboard()
        {
            try
            {
                var dataObj = Clipboard.GetDataObject();
                if (dataObj == null)
                {
                    ShowBalloon("Nothing on clipboard.");
                    return;
                }

                var formats = dataObj.GetFormats(false);

                // If only text formats, nothing to encode
                bool hasNonText = false;
                foreach (var fmt in formats)
                {
                    if (fmt != DataFormats.Text &&
                        fmt != DataFormats.UnicodeText &&
                        fmt != DataFormats.StringFormat &&
                        fmt != DataFormats.OemText &&
                        fmt != DataFormats.Locale)
                    {
                        hasNonText = true;
                        break;
                    }
                }

                if (!hasNonText)
                {
                    ShowBalloon("Clipboard contains only plain text - no encoding needed.");
                    return;
                }

                // Check if it's a file drop
                if (dataObj.GetDataPresent(DataFormats.FileDrop))
                {
                    string[]? files = dataObj.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0)
                    {
                        EncodeFiles(files);
                        return;
                    }
                }

                // Encode all binary formats
                var entries = new List<ClipboardEntry>();
                foreach (var fmt in formats)
                {
                    // Skip text-only formats
                    if (fmt == DataFormats.Text || fmt == DataFormats.UnicodeText ||
                        fmt == DataFormats.StringFormat || fmt == DataFormats.OemText ||
                        fmt == DataFormats.Locale)
                        continue;

                    try
                    {
                        object? data = dataObj.GetData(fmt);
                        byte[]? bytes = DataToBytes(data, fmt);
                        if (bytes != null && bytes.Length > 0)
                        {
                            entries.Add(new ClipboardEntry
                            {
                                Format = fmt,
                                DataBase64 = Convert.ToBase64String(bytes)
                            });
                        }
                    }
                    catch { }
                }

                if (entries.Count == 0)
                {
                    ShowBalloon("Could not encode clipboard data.");
                    return;
                }

                var payload = new ClipboardPayload { Type = "data", Entries = entries };
                string json = JsonSerializer.Serialize(payload);
                string encoded = Prefix + json + Suffix;

                SetClipboardText(encoded);
                ShowBalloon($"Encoded {entries.Count} format(s) to clipboard text.");
            }
            catch (Exception ex)
            {
                ShowBalloon($"Error encoding: {ex.Message}");
            }
        }

        private void EncodeFiles(string[] files)
        {
            var fileEntries = new List<FileEntry>();
            long totalSize = 0;
            const long MaxSize = 50 * 1024 * 1024; // 50 MB limit

            foreach (var filePath in files)
            {
                if (File.Exists(filePath))
                {
                    var fi = new FileInfo(filePath);
                    totalSize += fi.Length;
                    if (totalSize > MaxSize)
                    {
                        ShowBalloon($"Files too large (>{MaxSize / 1024 / 1024} MB). Skipping.");
                        return;
                    }

                    byte[] content = File.ReadAllBytes(filePath);
                    fileEntries.Add(new FileEntry
                    {
                        Name = fi.Name,
                        RelativePath = fi.Name,
                        DataBase64 = Convert.ToBase64String(content)
                    });
                }
                else if (Directory.Exists(filePath))
                {
                    // For directories, encode all files recursively
                    var dirInfo = new DirectoryInfo(filePath);
                    foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
                    {
                        totalSize += file.Length;
                        if (totalSize > MaxSize)
                        {
                            ShowBalloon($"Files too large (>{MaxSize / 1024 / 1024} MB). Skipping.");
                            return;
                        }

                        string relativePath = Path.Combine(dirInfo.Name, Path.GetRelativePath(dirInfo.FullName, file.FullName));
                        byte[] content = File.ReadAllBytes(file.FullName);
                        fileEntries.Add(new FileEntry
                        {
                            Name = file.Name,
                            RelativePath = relativePath,
                            DataBase64 = Convert.ToBase64String(content)
                        });
                    }
                }
            }

            if (fileEntries.Count == 0)
            {
                ShowBalloon("No files to encode.");
                return;
            }

            var payload = new ClipboardPayload
            {
                Type = "files",
                Files = fileEntries
            };

            string json = JsonSerializer.Serialize(payload);
            string encoded = Prefix + json + Suffix;

            SetClipboardText(encoded);
            ShowBalloon($"Encoded {fileEntries.Count} file(s) to clipboard text.");
        }

        // --- Decode: base64 text → restore original clipboard data ---

        private void DecodeAndRestore(string encoded)
        {
            try
            {
                string json = encoded[Prefix.Length..^Suffix.Length];
                var payload = JsonSerializer.Deserialize<ClipboardPayload>(json);
                if (payload == null) return;

                if (payload.Type == "files" && payload.Files != null)
                {
                    DecodeFiles(payload.Files);
                }
                else if (payload.Type == "data" && payload.Entries != null)
                {
                    DecodeData(payload.Entries);
                }
            }
            catch (Exception ex)
            {
                ShowBalloon($"Error decoding: {ex.Message}");
            }
        }

        private void DecodeFiles(List<FileEntry> files)
        {
            // Write files to a temp directory and set as FileDrop
            string tempDir = Path.Combine(Path.GetTempPath(), "BinCopy_" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(tempDir);

            var filePaths = new List<string>();
            foreach (var file in files)
            {
                string targetPath = Path.Combine(tempDir, file.RelativePath ?? file.Name);
                string? dir = Path.GetDirectoryName(targetPath);
                if (dir != null) Directory.CreateDirectory(dir);

                byte[] content = Convert.FromBase64String(file.DataBase64);
                File.WriteAllBytes(targetPath, content);
                filePaths.Add(targetPath);
            }

            // Set clipboard as FileDrop
            var dataObj = new DataObject();
            dataObj.SetData(DataFormats.FileDrop, filePaths.ToArray());

            SetClipboardData(dataObj);
            ShowBalloon($"Restored {files.Count} file(s) from clipboard.");
        }

        private void DecodeData(List<ClipboardEntry> entries)
        {
            var dataObj = new DataObject();
            int restored = 0;

            foreach (var entry in entries)
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(entry.DataBase64);

                    if (entry.Format == DataFormats.Bitmap || entry.Format == "PNG" ||
                        entry.Format == "JFIF" || entry.Format == DataFormats.Dib ||
                        entry.Format == "Format17") // CF_DIBV5
                    {
                        // Try to restore as image
                        using var ms = new MemoryStream(bytes);
                        try
                        {
                            var img = Image.FromStream(ms);
                            dataObj.SetImage(img);
                            restored++;
                        }
                        catch
                        {
                            // If not a valid image, store as raw stream
                            dataObj.SetData(entry.Format, new MemoryStream(bytes));
                            restored++;
                        }
                    }
                    else
                    {
                        // Store as memory stream for the format
                        dataObj.SetData(entry.Format, new MemoryStream(bytes));
                        restored++;
                    }
                }
                catch { }
            }

            if (restored > 0)
            {
                SetClipboardData(dataObj);
                ShowBalloon($"Restored {restored} format(s) to clipboard.");
            }
        }

        // --- Helpers ---

        private static byte[]? DataToBytes(object? data, string format)
        {
            if (data is MemoryStream ms)
            {
                return ms.ToArray();
            }
            if (data is Stream stream)
            {
                using var memStream = new MemoryStream();
                stream.CopyTo(memStream);
                return memStream.ToArray();
            }
            if (data is byte[] bytes)
            {
                return bytes;
            }
            if (data is Image img)
            {
                using var imgStream = new MemoryStream();
                img.Save(imgStream, System.Drawing.Imaging.ImageFormat.Png);
                return imgStream.ToArray();
            }
            return null;
        }

        private void SetClipboardText(string text)
        {
            _selfChange = true;
            try
            {
                Clipboard.SetText(text, TextDataFormat.UnicodeText);
                _selfSequence = GetClipboardSequenceNumber();
            }
            finally
            {
                _selfChange = false;
            }
        }

        private void SetClipboardData(DataObject dataObj)
        {
            _selfChange = true;
            try
            {
                Clipboard.SetDataObject(dataObj, true);
                _selfSequence = GetClipboardSequenceNumber();
            }
            finally
            {
                _selfChange = false;
            }
        }

        private void ShowBalloon(string message)
        {
            _notifyIcon.BalloonTipTitle = "BinCopy";
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.ShowBalloonTip(2000);
        }

        // --- Data models ---

        private class ClipboardPayload
        {
            public string Type { get; set; } = "data";
            public List<ClipboardEntry>? Entries { get; set; }
            public List<FileEntry>? Files { get; set; }
        }

        private class ClipboardEntry
        {
            public string Format { get; set; } = "";
            public string DataBase64 { get; set; } = "";
        }

        private class FileEntry
        {
            public string Name { get; set; } = "";
            public string? RelativePath { get; set; }
            public string DataBase64 { get; set; } = "";
        }
    }
}
