using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text.RegularExpressions;
using Line = PDFPatcher.Processor.SmartBookmarkGenerator.Line;
using Heading = PDFPatcher.Processor.SmartBookmarkGenerator.Heading;

namespace PDFPatcher.Processor {
    // Colored labels are a second source of layout evidence, never a replacement
    // for the original OCR. A question number must occur inside a detected box.
    internal static class SmartScanStructure {
        internal sealed class Page {
            internal int Number;
            internal readonly List<Heading> Headings = new List<Heading>();
            internal readonly List<Question> Questions = new List<Question>();
        }
        internal sealed class Question {
            internal int Page, Block;
            internal double Top;
            internal readonly Dictionary<int, int> Candidates = new Dictionary<int, int>();
        }
        sealed class Choice {
            internal Question Source;
            internal int Value, Index, Score;
            internal Choice Previous;
        }
        static string Flat(string text) { return Regex.Replace(SmartBookmarkGenerator.Clean(text), @"\s", ""); }
        static int Distance(string a, string b) {
            var row = Enumerable.Range(0, b.Length + 1).ToArray();
            for (int i = 1; i <= a.Length; i++) {
                int diagonal = row[0]; row[0] = i;
                for (int j = 1; j <= b.Length; j++) {
                    int old = row[j]; row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1)); diagonal = old;
                }
            }
            return row[b.Length];
        }
        static int ReadNumber(string text, bool tile) {
            string t = Flat(text);
            if (tile) t = Regex.Replace(t, @"^第", "");
            var match = Regex.Match(t, @"^[\p{P}\p{S}]*(?<n>\d{1,4})(?<rest>.*)$");
            if (!match.Success) return 0;
            string rest = Regex.Replace(match.Groups["rest"].Value, @"^[\p{P}\p{S}]+", "");
            if (rest.Length > 0 && !(tile && rest == "题") && !Regex.IsMatch(rest, @"^[答笞荅萏][案安]")) return 0;
            int value = Int32.Parse(match.Groups["n"].Value);
            return value > 0 && value <= 9999 ? value : 0;
        }
        static void Add(Question q, int number, int weight) {
            if (number == 0) return;
            int previous; q.Candidates.TryGetValue(number, out previous); q.Candidates[number] = previous + weight;
        }
        internal static Page Read(int pageNumber, Bitmap bitmap, SmartOcrSession ocr, List<Line> original) {
            using (var prepared = new SmartScanPreprocessor(bitmap)) {
                if (prepared.StructureImage == null) return null;
                SmartBookmarkGenerator.CheckCancellation();
                prepared.StructureImage.Save(ocr.ImagePath, ImageFormat.Png);
                var colored = ocr.Recognize();
                // A large label beside an icon may be omitted by whole-page OCR.
                // Read that upper-center region separately, retaining source coordinates.
                if (prepared.NumberBoxes.Any(b => b.Top < bitmap.Height * .30)) {
                    var region = new Rectangle((int)(bitmap.Width * .43), (int)(bitmap.Height * .07), (int)(bitmap.Width * .53), (int)(bitmap.Height * .10));
                    using (var header = prepared.StructureImage.Clone(region, PixelFormat.Format24bppRgb)) {
                        header.Save(ocr.ImagePath, ImageFormat.Png);
                        foreach (var line in ocr.Recognize()) {
                            line.X = (region.X + line.X * region.Width) / bitmap.Width; line.Top = (region.Y + line.Top * region.Height) / bitmap.Height;
                            line.Width *= (double)region.Width / bitmap.Width; line.Height *= (double)region.Height / bitmap.Height;
                            if (Regex.IsMatch(Flat(line.Text), @"^(填空|选择|解答|判断|证明|计算|综合|应用).{1,2}$")) colored.Add(line);
                        }
                    }
                }
                var page = new Page { Number = pageNumber };
                double w = bitmap.Width, h = bitmap.Height;
                for (int i = 0; i < prepared.NumberBoxes.Count; i++) {
                    var box = prepared.NumberBoxes[i];
                    var q = new Question { Page = pageNumber, Top = box.Top / h };
                    foreach (var line in colored.Concat(original)) {
                        double middle = line.Top + line.Height * .5;
                        if (middle < box.Top / h - .004 || middle > box.Bottom / h + .004
                            || line.X < box.Left / w - .02 || line.X > box.Right / w) continue;
                        Add(q, ReadNumber(line.Text, false), colored.Contains(line) ? 2 : 1);
                    }
                    page.Questions.Add(q);
                }
                if (prepared.NumberImage != null) {
                    prepared.NumberImage.Save(ocr.ImagePath, ImageFormat.Png);
                    var tiles = ocr.Recognize();
                    foreach (var line in tiles) {
                        int index = (int)((line.Top + line.Height * .5) * prepared.NumberImage.Height - 20) / 110;
                        if (index >= 0 && index < page.Questions.Count) Add(page.Questions[index], ReadNumber(line.Text, true), 1);
                    }
                }
                foreach (var line in colored.OrderBy(l => l.Top)) {
                    if (line.Top < .07 || line.Top > .90) continue;
                    string text = Flat(line.Text);
                    // These bounded glyph confusions occur only on a large colored
                    // question-type label; do not apply them to arbitrary body text.
                    if (line.Height > .018) text = Regex.Replace(text, @"^(填空|选择|解答|判断|证明|计算|综合|应用)[\u3400-\u9fff0]{1,2}$", "$1题");
                    bool type = Regex.IsMatch(text, @"^(?:[一二三四五六七八九十\d]+[、.])?(?:填空|选择|解答|判断|证明|计算|综合|应用)题$");
                    if (type && line.Height > .016) {
                        page.Headings.Add(new Heading { Title = text, Page = pageNumber, Top = line.Top, Level = 1 });
                        continue;
                    }
                    if (line.X < .52 || !Regex.IsMatch(text, @"^[\u3400-\u9fff]{4,24}$")
                        || Regex.IsMatch(text, @"^(分析|答案|解析|评注|解答|考研|例题|使用|注意|当|若|则|所以|因此)|[一二三四五六七八九十]+章")) continue;
                    if (!page.Questions.Any(q => q.Top >= line.Top - .008 && q.Top - line.Top < .09)) continue;
                    var clearer = original.Where(l => l.X >= .48 && Math.Abs(l.Top - line.Top) < .018)
                        .Select(l => Flat(l.Text)).Where(t => Regex.IsMatch(t, @"^[\u3400-\u9fff]{4,24}$")
                            && (t.Contains(text) || text.Contains(t) || Distance(t, text) <= Math.Max(2, (text.Length * 2 + 2) / 3))).OrderByDescending(t => t.Length).FirstOrDefault();
                    if (clearer != null) text = clearer;
                    page.Headings.Add(new Heading { Title = text, Page = pageNumber, Top = line.Top, Level = 2 });
                }
                return page;
            }
        }
        internal static List<Heading> Build(IEnumerable<Page> pages, out int unresolved) {
            var all = pages.OrderBy(p => p.Number).ToList();
            var headings = new List<Heading>();
            var questions = new List<Question>();
            string type = null, topic = null;
            int block = 0;
            foreach (var page in all) {
                foreach (var item in page.Headings.Concat(page.Questions.Select(q => new Heading {
                    Page = q.Page, Top = q.Top, Question = true
                })).OrderBy(i => i.Top).ThenBy(i => i.Level)) {
                    if (item.Question) {
                        var q = page.Questions.First(p => p.Top == item.Top);
                        q.Block = block; questions.Add(q); continue;
                    }
                    if (item.Level == 1) {
                        if (type == item.Title) continue;
                        type = item.Title; topic = null; block++;
                    } else {
                        if (topic == item.Title) continue;
                        topic = item.Title;
                    }
                    headings.Add(item);
                }
            }
            // Pick only OCR-observed values. The ordered path rejects a clipped
            // 192 read as 92, but never fills missing values from a numeric sequence.
            int accepted = 0; var acceptedPages = new HashSet<int>();
            foreach (var group in questions.GroupBy(q => q.Block)) {
                var list = group.ToList(); var choices = new List<Choice>();
                for (int index = 0; index < list.Count; index++) foreach (var candidate in list[index].Candidates) {
                    var node = new Choice { Source = list[index], Value = candidate.Key, Index = index, Score = 100 + candidate.Value };
                    foreach (var previous in choices) {
                        int distance = index - previous.Index, delta = node.Value - previous.Value;
                        if (distance <= 0 || distance > 64 || delta <= 0 || delta > Math.Max(30, distance * 6)) continue;
                        int score = previous.Score + 100 + candidate.Value + (delta == 1 ? 12 : 0);
                        if (score > node.Score) { node.Score = score; node.Previous = previous; }
                    }
                    choices.Add(node);
                }
                var best = choices.OrderByDescending(n => n.Score).FirstOrDefault();
                while (best != null) {
                    headings.Add(new Heading { Title = "第 " + best.Value + " 题", Page = best.Source.Page, Top = best.Source.Top, Level = 3, Question = true });
                    acceptedPages.Add(best.Source.Page);
                    accepted++; best = best.Previous;
                }
            }
            unresolved = questions.Count(q => acceptedPages.Contains(q.Page) || all.First(p => p.Number == q.Page).Questions.Count <= 8) - accepted;
            headings.RemoveAll(h => !h.Question && h.Level == 2 && !acceptedPages.Contains(h.Page) && all.First(p => p.Number == h.Page).Questions.Count > 8);
            return headings;
        }
    }
}
