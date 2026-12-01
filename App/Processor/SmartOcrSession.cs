using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace PDFPatcher.Processor {
    // Isolate WinRT from the .NET 4.0 application; keep one local OCR process per job.
    internal sealed class SmartOcrSession : IDisposable {
        readonly string _folder;
        readonly Process _process;
        readonly StringBuilder _errors = new StringBuilder();
        internal string ImagePath { get; private set; }
        internal SmartOcrSession() {
            _folder = Path.Combine(Path.GetTempPath(), "pdf-toolbox-ocr-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            try {
                string script = Path.Combine(_folder, "recognize.ps1");
                using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("PDFPatcher.SmartDirectoryOcr.ps1"))
                using (var output = File.Create(script)) {
                    if (input == null) throw new InvalidOperationException("OCR 组件缺失，请重新下载完整程序。");
                    input.CopyTo(output);
                }
                string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                string shell = Path.Combine(windows, "Sysnative", "WindowsPowerShell", "v1.0", "powershell.exe");
                if (!File.Exists(shell)) shell = Path.Combine(windows, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
                _process = new Process { StartInfo = new ProcessStartInfo(shell, "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\"") {
                    UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                }};
                _process.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (_errors) if (_errors.Length < 8000) _errors.AppendLine(e.Data); };
                _process.Start(); _process.BeginErrorReadLine();
                string ready = Receive();
                if (!ready.StartsWith("READY:", StringComparison.Ordinal)) throw new InvalidOperationException("OCR 初始化响应异常。");
                Tracker.TraceMessage("本地 OCR 已就绪：" + ready.Substring(6) + "；文件在本机处理。");
                ImagePath = Path.Combine(_folder, "page.png");
            } catch (Exception ex) {
                Dispose();
                if (ex is OperationCanceledException) throw;
                throw new InvalidOperationException("扫描页需要 Windows 10/11 的 OCR 语言组件。请在 Windows 语言设置中安装中文的光学字符识别组件后重试。文字版 PDF 仍可直接处理。详情：" + ex.Message, ex);
            }
        }
        internal List<SmartBookmarkGenerator.Line> Recognize() {
            _process.StandardInput.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(ImagePath)));
            _process.StandardInput.Flush();
            string value = Receive();
            if (!value.StartsWith("RESULT:", StringComparison.Ordinal)) throw new InvalidOperationException("OCR 返回了未识别的结果。");
            var doc = new XmlDocument { XmlResolver = null };
            doc.LoadXml(Encoding.UTF8.GetString(Convert.FromBase64String(value.Substring(7))));
            double height = Double.Parse(doc.DocumentElement.GetAttribute("height"), CultureInfo.InvariantCulture);
            double width = Double.Parse(doc.DocumentElement.GetAttribute("width"), CultureInfo.InvariantCulture);
            double angle;
            Double.TryParse(doc.DocumentElement.GetAttribute("angle"), NumberStyles.Float, CultureInfo.InvariantCulture, out angle);
            double radians = angle * Math.PI / 180, cos = Math.Cos(radians), sin = Math.Sin(radians);
            var result = new List<SmartBookmarkGenerator.Line>();
            foreach (XmlElement item in doc.DocumentElement.ChildNodes) {
                double x = Double.Parse(item.GetAttribute("x"), CultureInfo.InvariantCulture), y = Double.Parse(item.GetAttribute("y"), CultureInfo.InvariantCulture);
                double w = item.HasAttribute("width") ? Double.Parse(item.GetAttribute("width"), CultureInfo.InvariantCulture) : 0;
                double h = Double.Parse(item.GetAttribute("height"), CultureInfo.InvariantCulture);
                // WinRT reports boxes in its deskewed coordinate system. Map the
                // center back before comparing OCR lines with source-image boxes.
                if (Math.Abs(angle) > .01) {
                    double cx = x + w * .5 - width * .5, cy = y + h * .5 - height * .5;
                    double rotatedWidth = Math.Abs(w * cos) + Math.Abs(h * sin), rotatedHeight = Math.Abs(w * sin) + Math.Abs(h * cos);
                    x = width * .5 + cx * cos - cy * sin - rotatedWidth * .5;
                    y = height * .5 + cx * sin + cy * cos - rotatedHeight * .5;
                    w = rotatedWidth; h = rotatedHeight;
                }
                result.Add(new SmartBookmarkGenerator.Line { Text = item.GetAttribute("text"), X = x / width, Top = y / height, Width = w / width, Height = h / height });
            }
            return result;
        }
        string Receive() {
            var read = Task.Factory.StartNew(() => _process.StandardOutput.ReadLine());
            var time = Stopwatch.StartNew();
            while (!read.Wait(100)) {
                SmartBookmarkGenerator.CheckCancellation();
                if (time.Elapsed.TotalSeconds > 120) throw new TimeoutException("单页 OCR 等待超过两分钟，请检查该页面后重试。");
            }
            string line = read.Result;
            if (line == null) { lock (_errors) throw new InvalidOperationException("OCR 进程提前退出。" + _errors); }
            if (line.StartsWith("ERROR:", StringComparison.Ordinal)) throw new InvalidOperationException(Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(6))));
            return line;
        }
        public void Dispose() {
            if (_process != null) {
                try { if (!_process.HasExited) { _process.StandardInput.WriteLine("QUIT"); _process.StandardInput.Flush(); if (!_process.WaitForExit(700)) _process.Kill(); } } catch { }
                _process.Dispose();
            }
            try { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); } catch { }
        }
    }
}
