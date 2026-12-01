using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using MuPDF.Extensions;
using Path = System.IO.Path;

namespace PDFPatcher.Processor {
    internal sealed class SmartBookmarkResult {
        public string OutputPath { get; internal set; }
        public int PageCount { get; internal set; }
        public int TextPageCount { get; internal set; }
        public int OcrPageCount { get; internal set; }
        public int ChapterCount { get; internal set; }
        public int QuestionCount { get; internal set; }
        public int EnhancedPageCount { get; internal set; }
        public int UnconfirmedMarkerCount { get; internal set; }
        public int PageNavigationCount { get; internal set; }
        public string DirectoryKind { get; internal set; }
        public string Summary { get; internal set; }
    }
    internal static class SmartBookmarkGenerator {
        // MuPDFLib caches a native context per thread. Release contexts used by this
        // workflow before CLR shutdown, while the native module is still loaded.
        static readonly HashSet<MuPDF.Context> RenderContexts = new HashSet<MuPDF.Context>();
        static SmartBookmarkGenerator() {
            System.Windows.Forms.Application.ApplicationExit += (s, e) => ReleaseRenderContexts();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => ReleaseRenderContexts();
        }
        static void ReleaseRenderContexts() {
            lock (RenderContexts) {
                foreach (var context in RenderContexts) context.Dispose();
                RenderContexts.Clear();
            }
        }
        internal sealed class Line { internal string Text; internal double X, Top, Height, Width; }
        sealed class PageLines { internal int Number; internal List<Line> Lines; internal bool Ocr; internal SmartScanStructure.Page Structure; }
        internal sealed class Heading { internal string Title; internal int Page, Level; internal double Top; internal bool Question; }
        static readonly Regex ChineseSpace = new Regex(@"(?<=[\u3400-\u9fff])\s+(?=[\u3400-\u9fff])", RegexOptions.Compiled);
        static readonly Regex Chapter = new Regex(@"^(第[零〇一二三四五六七八九十百千万两\d]+[章节篇部讲]|(?:chapter|section|part)\s+[ivx\d]+\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex Section = new Regex(@"^(?:[一二三四五六七八九十]+[、．.]|\d{1,2}(?:\.\d{1,2}){1,3})\s*[^\d\s]", RegexOptions.Compiled);
        static readonly Regex TocEntry = new Regex(@"^(?<title>.+?)(?:\s*[·.．…_]{2,}\s*|\s+)(?<page>\d{1,4})\s*$", RegexOptions.Compiled);
        internal static void CheckCancellation() {
            if (AppContext.Abort) throw new OperationCanceledException();
            Tracker.IncrementProgress(0);
        }
        internal static string GetOutputPath(string source) {
            string root = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(source)), Path.GetFileNameWithoutExtension(source) + "_智能目录");
            string path = root + ".pdf";
            for (int i = 2; File.Exists(path); i++) path = root + " (" + i + ").pdf";
            return path;
        }
        internal static SmartBookmarkResult Generate(string sourceFile, string targetFile) {
            string source = Path.GetFullPath(sourceFile), target = Path.GetFullPath(targetFile);
            if (String.Equals(source, target, StringComparison.OrdinalIgnoreCase)) throw new IOException("请使用新的输出文件名，保留原 PDF。");
            if (File.Exists(target)) throw new IOException("输出文件已经存在，请使用新的文件名。");
            var result = new SmartBookmarkResult { OutputPath = target };
            var pages = new List<PageLines>();
            SmartOcrSession ocr = null;
            MuPDF.Document rendered = null;
            string pending = null;
            Tracker.TraceMessage(Tracker.Category.InputFile, source);
            try {
                CheckCancellation();
                using (var reader = PdfHelper.OpenPdfFile(source, AppContext.LoadPartialPdfFile, false)) {
                    result.PageCount = reader.NumberOfPages;
                    if (result.PageCount == 0) throw new IOException("此 PDF 没有可处理的页面。");
                    Tracker.SetProgressGoal(reader.NumberOfPages + 2);
                    Tracker.TraceMessage("自动检测页面类型；图片页使用本地 OCR，文字页直接分析。");
                    var originalOutline = SimpleBookmark.GetBookmark(reader);
                    bool reuseOutline = originalOutline != null && CountMeaningfulOutline(originalOutline) >= 2;
                    if (reuseOutline) Tracker.TraceMessage("检测到已有目录，将直接保留目录并另存，避免重复识别和追加。");
                    for (int page = 1; page <= reader.NumberOfPages && !reuseOutline; page++) {
                        CheckCancellation();
                        var box = reader.GetPageSizeWithRotation(page);
                        var strategy = new TextStrategy(box.Width, box.Height);
                        PdfTextExtractor.GetTextFromPage(reader, page, strategy);
                        var lines = strategy.Lines();
                        SmartScanStructure.Page structure = null;
                        int nativeCharacters = lines.Sum(l => l.Text.Count(Char.IsLetterOrDigit));
                        bool imagePage = nativeCharacters == 0 || (strategy.HasImage && nativeCharacters < 25);
                        if (imagePage) {
                            Tracker.TraceMessage("正在识别扫描页 " + page + " / " + reader.NumberOfPages + "…");
                            if (ocr == null) ocr = new SmartOcrSession();
                            if (rendered == null) {
                                lock (RenderContexts) RenderContexts.Add(MuPDF.Context.Instance);
                                rendered = PdfHelper.OpenMuDocument(source);
                            }
                            using (var p = rendered.LoadPage(page - 1)) {
                                double scale = 2200.0 / Math.Max(p.Bound.Width, p.Bound.Height);
                                var options = new MuPDF.ImageRendererOptions { UseSpecificWidth = true, TintColor = System.Drawing.Color.Transparent, ColorSpace = MuPDF.ColorspaceKind.Rgb };
                                using (var bitmap = p.RenderBitmapPage(Math.Max(1, (int)(p.Bound.Width * scale)), Math.Max(1, (int)(p.Bound.Height * scale)), options, new MuPDF.Cookie())) {
                                    if (bitmap == null) throw new IOException("第 " + page + " 页渲染失败。");
                                    bitmap.Save(ocr.ImagePath, System.Drawing.Imaging.ImageFormat.Png);
                                    lines = ocr.Recognize();
                                    structure = SmartScanStructure.Read(page, bitmap, ocr, lines);
                                    if (structure != null) result.EnhancedPageCount++;
                                }
                            }
                            result.OcrPageCount++;
                        } else { result.TextPageCount++; Tracker.TraceMessage("正在分析文字页 " + page + " / " + reader.NumberOfPages + "…"); }
                        foreach (var line in lines) line.Text = Clean(line.Text);
                        pages.Add(new PageLines { Number = page, Lines = lines, Ocr = imagePage, Structure = structure });
                        Tracker.IncrementProgress(1);
                    }
                    var headings = FindToc(pages, reader.NumberOfPages);
                    if (headings.Count == 0) {
                        headings = FindHeadings(pages);
                        int unresolved;
                        headings.AddRange(SmartScanStructure.Build(pages.Where(p => p.Structure != null).Select(p => p.Structure), out unresolved));
                        result.UnconfirmedMarkerCount = unresolved;
                        headings = headings.OrderBy(h => h.Page).ThenBy(h => h.Top).ThenBy(h => h.Level)
                            .GroupBy(h => h.Title + "|" + h.Page).Select(g => g.First()).ToList();
                    }
                    IList<Dictionary<string, object>> outlines;
                    if (headings.Count > 0) {
                        outlines = MakeOutline(headings); result.QuestionCount = headings.Count(h => h.Question);
                        result.ChapterCount = headings.Count - result.QuestionCount; result.DirectoryKind = "Chapters";
                        result.Summary = "已识别 " + headings.Count + " 条标题并写入新 PDF。请打开文件核对目录跳转。";
                        if (result.QuestionCount > 0) {
                            result.DirectoryKind = "Exercises";
                            result.Summary = "已识别 " + result.ChapterCount + " 条题型/章节、" + result.QuestionCount + " 道题，已直接写入新 PDF。";
                            if (result.UnconfirmedMarkerCount > 0) {
                                result.Summary += "另有 " + result.UnconfirmedMarkerCount + " 处彩色标记未确认题号，可能有漏项，请核对。";
                                Tracker.TraceMessage(Tracker.Category.Notice, result.Summary);
                            }
                        }
                        if (headings.Count < 2 && reader.NumberOfPages > 12) {
                            foreach (var navigation in PageNavigation(reader.NumberOfPages)) outlines.Add(navigation);
                            result.PageNavigationCount = reader.NumberOfPages; result.DirectoryKind = "PartialChapters";
                            result.Summary = "仅识别到 " + headings.Count + " 条候选标题，已补充 " + reader.NumberOfPages + " 条逐页导航。请核对候选标题。";
                            Tracker.TraceMessage(Tracker.Category.Notice, result.Summary);
                        }
                    } else {
                        var existing = originalOutline;
                        if (existing != null && CountMeaningfulOutline(existing) > 0 && !(existing.Count == 1 && (string)existing[0]["Title"] == Path.GetFileNameWithoutExtension(source))) {
                            outlines = existing; result.ChapterCount = CountOutline(existing); result.DirectoryKind = "ExistingBookmarks";
                            result.Summary = "已保留原有 " + result.ChapterCount + " 条目录，并另存新 PDF。";
                        } else {
                            outlines = PageNavigation(reader.NumberOfPages); result.PageNavigationCount = reader.NumberOfPages; result.DirectoryKind = "PageNavigation";
                            result.Summary = "未识别到可靠章节标题，已写入 " + reader.NumberOfPages + " 条逐页导航；这不是章节识别结果。";
                            Tracker.TraceMessage(Tracker.Category.Notice, result.Summary);
                        }
                    }
                    CheckCancellation(); Tracker.TraceMessage("正在将目录直接写入 PDF，无需导入 XML…");
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    pending = Path.Combine(Path.GetDirectoryName(target), ".pdf-toolbox-" + Guid.NewGuid().ToString("N") + ".tmp");
                    using (var output = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    using (var stamper = new PdfStamper(reader, output)) { stamper.Outlines = outlines; }
                    CheckCancellation();
                }
                Tracker.IncrementProgress(1); CheckCancellation(); File.Move(pending, target); pending = null;
                Tracker.TraceMessage(Tracker.Category.OutputFile, target);
                Tracker.TraceMessage(Tracker.Category.ImportantMessage, result.Summary);
                Tracker.IncrementProgress(1);
                return result;
            } finally {
                if (rendered != null) rendered.Dispose();
                if (ocr != null) ocr.Dispose();
                if (pending != null && File.Exists(pending)) File.Delete(pending);
            }
        }
        internal static string Clean(string text) {
            text = (text ?? String.Empty).Normalize(NormalizationForm.FormKC).Trim();
            for (int i = 0; i < 2; i++) text = ChineseSpace.Replace(text, String.Empty);
            text = Regex.Replace(text, @"第\s+([零一二三四五六七八九十百\d]+)\s*([章节篇部讲])", "第$1$2");
            return text;
        }
        static List<Heading> FindToc(List<PageLines> pages, int total) {
            var offsets = pages.Select(p => new { p.Number, Footer = p.Lines.Where(l => l.Top > .89).Select(l => l.Text.Trim(' ', '-', '—', '·')).FirstOrDefault(t => Regex.IsMatch(t, @"^\d{1,4}$")) })
                .Where(p => p.Footer != null).Select(p => p.Number - Int32.Parse(p.Footer)).GroupBy(n => n).OrderByDescending(g => g.Count()).FirstOrDefault();
            int offset = offsets != null && offsets.Count() >= 3 ? offsets.Key : 0;
            var result = new List<Heading>();
            foreach (var p in pages.Take(Math.Min(30, total))) {
                bool named = p.Lines.Any(l => Regex.IsMatch(Regex.Replace(l.Text, @"\s", ""), @"^(目录|总目录|contents|tableofcontents)$", RegexOptions.IgnoreCase));
                var entries = p.Lines.Select(l => TocEntry.Match(l.Text)).Where(m => m.Success && m.Groups["title"].Value.Length >= 3).ToArray();
                if (!named && entries.Count(m => Regex.IsMatch(m.Value, @"[·.．…_]{2,}")) < 4) continue;
                foreach (var e in entries) {
                    int page = Int32.Parse(e.Groups["page"].Value) + offset;
                    string title = e.Groups["title"].Value.Trim(' ', '.', '·', '．', '…');
                    if (page >= 1 && page <= total && title.Length <= 100 && title.Any(Char.IsLetter)) result.Add(new Heading { Title = title, Page = page, Level = Level(title) });
                }
            }
            return result.GroupBy(h => h.Title + "|" + h.Page).Select(g => g.First()).ToList();
        }
        static int Level(string title) { return Regex.IsMatch(title, @"^(第.+[章篇部]|(?:chapter|part)\s)", RegexOptions.IgnoreCase) ? 1 : Regex.IsMatch(title, @"^\d+\.\d+\.\d+") ? 3 : 2; }
        static List<Heading> FindHeadings(List<PageLines> pages) {
            var result = new List<Heading>();
            foreach (var p in pages) {
                var heights = p.Lines.Where(l => l.Text.Length >= 3 && l.Height > 0).Select(l => l.Height).OrderBy(x => x).ToArray();
                double median = heights.Length == 0 ? .02 : heights[(heights.Length - 1) / 2];
                foreach (var l in p.Lines.OrderBy(l => l.Top).ThenBy(l => l.X)) {
                    string t = l.Text;
                    if (t.Length < 3 || t.Length > 85 || l.Top > .90 || !t.Any(Char.IsLetter)) continue;
                    string flat = Regex.Replace(t, @"[\s\p{P}]", "");
                    if (Regex.IsMatch(flat, @"^(分析|解析|解答|答案|参考答案|解|评注|点评|目录|contents)$", RegexOptions.IgnoreCase)) continue;
                    if (p.Ocr && Regex.IsMatch(flat, @"^(第[零〇一二三四五六七八九十百千万两\d]+[章节篇部讲])+$")) continue;
                    bool explicitTitle = Chapter.IsMatch(t) || Section.IsMatch(t);
                    // Equations have tall OCR boxes; height alone is never evidence of an image-page heading.
                    if (p.Ocr && (!explicitTitle || l.Top > .40 || l.Height < median * 1.1 || t.Length > 48 || Regex.IsMatch(t, @"[，。；;,=]"))) continue;
                    bool sizedTitle = !p.Ocr && l.Height >= median * 1.32 && t.Length <= 55;
                    if (!explicitTitle && !sizedTitle) continue;
                    int letters = t.Count(Char.IsLetter);
                    if (letters < t.Length * .45 || (p.Ocr && !explicitTitle && Regex.Matches(t, @"[\u3400-\u9fff]").Count < 4 && Regex.Matches(t, @"[A-Za-z]{3,}").Count < 2)) continue;
                    if (Regex.IsMatch(t, @"[=∫∑√]|lim\b|sin\b|cos\b", RegexOptions.IgnoreCase)) continue;
                    result.Add(new Heading { Title = t, Page = p.Number, Top = l.Top, Level = explicitTitle ? Level(t) : 1 });
                }
            }
            return result.GroupBy(h => Regex.Replace(h.Title, @"\s", "")).Select(g => g.First()).OrderBy(h => h.Page).ToList();
        }
        static Dictionary<string, object> Mark(string title, int page) { return new Dictionary<string, object> { { "Title", title }, { "Action", "GoTo" }, { "Page", page.ToString(CultureInfo.InvariantCulture) + " Fit" }, { "Open", "true" } }; }
        static IList<Dictionary<string, object>> MakeOutline(List<Heading> headings) {
            var root = new List<Dictionary<string, object>>(); var stack = new Stack<KeyValuePair<int, Dictionary<string, object>>>();
            foreach (var h in headings) {
                while (stack.Count > 0 && stack.Peek().Key >= h.Level) stack.Pop();
                var node = Mark(h.Title, h.Page);
                if (stack.Count == 0) root.Add(node);
                else { var parent = stack.Peek().Value; if (!parent.ContainsKey("Kids")) parent["Kids"] = new List<Dictionary<string, object>>(); ((List<Dictionary<string, object>>)parent["Kids"]).Add(node); }
                stack.Push(new KeyValuePair<int, Dictionary<string, object>>(h.Level, node));
            }
            return root;
        }
        static IList<Dictionary<string, object>> PageNavigation(int total) {
            var result = new List<Dictionary<string, object>>();
            for (int start = 1; start <= total; start += total <= 30 ? 1 : 20) {
                if (total <= 30) { result.Add(Mark("第 " + start + " 页", start)); continue; }
                int end = Math.Min(total, start + 19); var group = Mark("第 " + start + "–" + end + " 页", start); group["Open"] = "false";
                var kids = new List<Dictionary<string, object>>(); for (int i = start; i <= end; i++) kids.Add(Mark("第 " + i + " 页", i));
                group["Kids"] = kids; result.Add(group);
            }
            return result;
        }
        static int CountOutline(IList<Dictionary<string, object>> outline) { return outline.Sum(n => 1 + (n.ContainsKey("Kids") ? CountOutline((IList<Dictionary<string, object>>)n["Kids"]) : 0)); }
        static int CountMeaningfulOutline(IList<Dictionary<string, object>> outline) {
            return outline.Sum(n => (Regex.IsMatch((string)n["Title"], @"^第\s*\d+(?:\s*[–—-]\s*\d+)?\s*页$") ? 0 : 1)
                + (n.ContainsKey("Kids") ? CountMeaningfulOutline((IList<Dictionary<string, object>>)n["Kids"]) : 0));
        }
        sealed class TextStrategy : ITextExtractionStrategy {
            readonly List<Line> _chunks = new List<Line>(); readonly double _width, _height;
            internal bool HasImage { get; private set; }
            internal TextStrategy(double width, double height) { _width = width; _height = height; }
            public void BeginTextBlock() { } public void EndTextBlock() { } public void RenderImage(ImageRenderInfo info) { HasImage = true; }
            public void RenderText(TextRenderInfo info) {
                string text = info.GetText(); if (String.IsNullOrWhiteSpace(text)) return;
                var a = info.GetAscentLine().GetStartPoint(); var d = info.GetDescentLine().GetStartPoint(); var b = info.GetBaseline().GetStartPoint();
                _chunks.Add(new Line { Text = text, X = b[0] / _width, Top = 1 - a[1] / _height, Height = Math.Max(.001, Math.Abs(a[1] - d[1]) / _height) });
            }
            public string GetResultantText() { return String.Join("\n", _chunks.Select(l => l.Text)); }
            internal List<Line> Lines() {
                var result = new List<Line>();
                foreach (var chunk in _chunks.OrderBy(l => l.Top).ThenBy(l => l.X)) {
                    var row = result.LastOrDefault(l => Math.Abs(l.Top - chunk.Top) < Math.Min(l.Height, chunk.Height) * .35);
                    if (row == null) result.Add(new Line { Text = chunk.Text, X = chunk.X, Top = chunk.Top, Height = chunk.Height });
                    else { row.Text += " " + chunk.Text; row.Height = Math.Max(row.Height, chunk.Height); }
                }
                return result;
            }
        }
    }
}
