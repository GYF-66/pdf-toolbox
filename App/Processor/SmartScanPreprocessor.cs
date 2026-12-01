using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Linq;

namespace PDFPatcher.Processor {
    // Recover pale colored headings and white-on-color exercise numbers without
    // changing the source PDF or sending its pages to an external service.
    internal sealed class SmartScanPreprocessor : IDisposable {
        internal Bitmap StructureImage { get; private set; }
        internal Bitmap NumberImage { get; private set; }
        internal readonly List<Rectangle> NumberBoxes = new List<Rectangle>();
        static Bitmap NumberGlyph(byte[] pixels, int stride, Rectangle box) {
            var r = box; r.Inflate(-3, -3);
            if (r.Width < 2 || r.Height < 2) return null;
            int w = r.Width, h = r.Height; var seen = new bool[w * h]; var queue = new int[w * h]; var keep = new List<int>();
            for (int start = 0; start < seen.Length; start++) {
                if (seen[start] || pixels[(r.Top + start / w) * stride + (r.Left + start % w) * 3] != 0) continue;
                int head = 0, tail = 1, left = start % w, right = left, top = start / w, bottom = top; queue[0] = start; seen[start] = true;
                while (head < tail) {
                    int p = queue[head++], x = p % w, y = p / w;
                    left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    foreach (int next in new[] { x > 0 ? p - 1 : -1, x + 1 < w ? p + 1 : -1, y > 0 ? p - w : -1, y + 1 < h ? p + w : -1 }) {
                        if (next < 0 || seen[next] || pixels[(r.Top + next / w) * stride + (r.Left + next % w) * 3] != 0) continue;
                        seen[next] = true; queue[tail++] = next;
                    }
                }
                int ch = bottom - top + 1, cw = right - left + 1;
                if (ch < box.Height * .34 || ch > box.Height * .92 || cw > box.Height * .9 || tail < ch
                    || (left + right) * .5 < w * .10 || (left + right) * .5 > w * .90) continue;
                for (int i = 0; i < tail; i++) keep.Add(queue[i]);
            }
            if (keep.Count == 0) return null;
            int minX = keep.Min(p => p % w), maxX = keep.Max(p => p % w), minY = keep.Min(p => p / w), maxY = keep.Max(p => p / w);
            var glyph = new Bitmap(maxX - minX + 1, maxY - minY + 1, PixelFormat.Format24bppRgb);
            var bits = glyph.LockBits(new Rectangle(0, 0, glyph.Width, glyph.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] data = Enumerable.Repeat((byte)255, bits.Stride * glyph.Height).ToArray();
            foreach (int p in keep) { int offset = (p / w - minY) * bits.Stride + (p % w - minX) * 3; data[offset] = data[offset + 1] = data[offset + 2] = 0; }
            try { Marshal.Copy(data, 0, bits.Scan0, data.Length); } finally { glyph.UnlockBits(bits); }
            return glyph;
        }
        internal SmartScanPreprocessor(Bitmap source) {
            int w = source.Width, h = source.Height, count = 0;
            var bits = source.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = bits.Stride;
            byte[] pixels = new byte[stride * h];
            try { Marshal.Copy(bits.Scan0, pixels, 0, pixels.Length); } finally { source.UnlockBits(bits); }
            byte[] mask = new byte[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
                int p = y * stride + x * 3, lo = Math.Min(pixels[p], Math.Min(pixels[p + 1], pixels[p + 2])), hi = Math.Max(pixels[p], Math.Max(pixels[p + 1], pixels[p + 2]));
                if (hi - lo > 18 && hi > 130 && lo < 245) { mask[y * w + x] = 1; count++; }
            }
            if (count < w * h / 2000 || count > w * h * .4) return;
            byte[] output = new byte[pixels.Length];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
                int p = y * stride + x * 3; byte value = mask[y * w + x] == 1 ? (byte)0 : (byte)255;
                output[p] = output[p + 1] = output[p + 2] = value;
            }
            int[] queue = new int[count];
            for (int start = 0; start < mask.Length; start++) {
                if (mask[start] != 1) continue;
                int head = 0, tail = 1, left = start % w, right = left, top = start / w, bottom = top;
                queue[0] = start; mask[start] = 2;
                while (head < tail) {
                    int i = queue[head++], x = i % w, y = i / w;
                    left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                    if (x > 0 && mask[i - 1] == 1) { mask[i - 1] = 2; queue[tail++] = i - 1; }
                    if (x + 1 < w && mask[i + 1] == 1) { mask[i + 1] = 2; queue[tail++] = i + 1; }
                    if (y > 0 && mask[i - w] == 1) { mask[i - w] = 2; queue[tail++] = i - w; }
                    if (y + 1 < h && mask[i + w] == 1) { mask[i + w] = 2; queue[tail++] = i + w; }
                }
                int width = right - left + 1, height = bottom - top + 1;
                if (width < w * .035 || width > w * .42 || height < h * .008 || height > h * .065 || top < h * .07 || bottom > h * .94 || tail < width * height * .38) continue;
                var rect = new Rectangle(left, top, width, height);
                int[] histogram = new int[32];
                for (int y = top + height / 8; y <= bottom - height / 8; y++) for (int x = left + width / 10; x <= right - width / 10; x++) {
                    int p = y * stride + x * 3; int lo = Math.Min(pixels[p], Math.Min(pixels[p + 1], pixels[p + 2]));
                    if (mask[y * w + x] != 0) histogram[lo / 8]++;
                }
                int mode = 0; for (int k = 1; k < histogram.Length; k++) if (histogram[k] > histogram[mode]) mode = k;
                int background = mode * 8 + 4, dark = 0, light = 0;
                for (int y = top + height / 8; y <= bottom - height / 8; y++) for (int x = left + width / 10; x <= right - width / 10; x++) {
                    int p = y * stride + x * 3; int lo = Math.Min(pixels[p], Math.Min(pixels[p + 1], pixels[p + 2]));
                    if (lo < background - 22) dark++;
                    if (lo > background + 25) light++;
                }
                bool lightInk = light > dark * 2;
                for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++) {
                    int p = y * stride + x * 3; int lo = Math.Min(pixels[p], Math.Min(pixels[p + 1], pixels[p + 2]));
                    byte value = (lightInk ? lo > background + 20 : lo < background - 18) ? (byte)0 : (byte)255;
                    output[p] = output[p + 1] = output[p + 2] = value;
                }
                int black = 0;
                for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++) if (output[y * stride + x * 3] == 0) black++;
                if (black > width * height * .4) for (int y = top; y <= bottom; y++) for (int x = left; x <= right; x++) {
                    int p = y * stride + x * 3; output[p] = output[p + 1] = output[p + 2] = (byte)(255 - output[p]);
                }
                for (int y = Math.Max(0, top - 3); y <= Math.Min(h - 1, bottom + 3); y++) for (int x = Math.Max(0, left - 3); x <= Math.Min(w - 1, right + 3); x++) {
                    if (x >= left + 2 && x <= right - 2 && y >= top + 2 && y <= bottom - 2) continue;
                    int p = y * stride + x * 3; output[p] = output[p + 1] = output[p + 2] = 255;
                }
                if (left < w * .35 && width < w * .16 && width > height * 1.05) NumberBoxes.Add(rect);
            }
            StructureImage = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            var target = StructureImage.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try { Marshal.Copy(output, 0, target.Scan0, output.Length); } finally { StructureImage.UnlockBits(target); }
            if (NumberBoxes.Count > 0 && NumberBoxes.Count <= 30) {
                var ordered = NumberBoxes.OrderBy(r => r.Top).ThenBy(r => r.Left).ToArray(); NumberBoxes.Clear(); NumberBoxes.AddRange(ordered);
                NumberImage = new Bitmap(512, NumberBoxes.Count * 110 + 20, PixelFormat.Format24bppRgb);
                using (var graphics = Graphics.FromImage(NumberImage)) {
                    graphics.Clear(Color.White);
                    using (var font = new Font("Microsoft YaHei", 50, FontStyle.Regular, GraphicsUnit.Pixel))
                    for (int i = 0; i < NumberBoxes.Count; i++) {
                        using (var glyph = NumberGlyph(output, stride, NumberBoxes[i])) {
                        if (glyph == null) continue;
                        int width = Math.Min(260, Math.Max(12, (int)(glyph.Width * 52.0 / glyph.Height)));
                        // Known context makes an isolated digit visible to the OCR
                        // word detector. Only the cropped source digits are parsed.
                        graphics.DrawString("第", font, Brushes.Black, 20, i * 110 + 10);
                        graphics.DrawImage(glyph, new Rectangle(88, i * 110 + 27, width, 52));
                        graphics.DrawString("题", font, Brushes.Black, 100 + width, i * 110 + 10);
                        }
                    }
                }
            }
        }
        public void Dispose() { if (StructureImage != null) StructureImage.Dispose(); if (NumberImage != null) NumberImage.Dispose(); }
    }
}
