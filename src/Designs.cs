using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace VoiceX
{
    /// <summary>What a design has to show.</summary>
    struct View
    {
        public double Gain;      // -60 .. +12 dB (already smoothed)
        public bool Muted;
        public string Name;
        public string Text;      // formatted volume
        public bool Windows;     // Windows volume: the bar ends at 100%, there is no range above 0 dB
        public double Time;      // seconds, for moving details
        public double Kick;      // 1 right after a change, fading to 0 (drives the glitch)
        public double Open;      // 0 closed .. 1 open, only used by the notches; the pill briefly goes above 1
        public double Level { get { return Math.Max(0, Math.Min(1, (Gain + 60) / 72)); } }
    }

    static partial class Designs
    {
        const double ZeroDb = 60.0 / 72;
        static double Zero = ZeroDb; // where 0 dB sits on the bar; beyond the end for the Windows volume

        public static Bitmap Render(Design d, View v, Config c, float scale)
        {
            Zero = v.Windows ? 1.001 : ZeroDb;
            switch (d)
            {
                case Design.PixelArt: return PixelArt(v, c, scale);
                case Design.Cyberpunk: return Cyberpunk(v, c, scale);
                case Design.CyberPixel: return CyberPixel(v, c, scale);
                case Design.CozyFarm: return CozyFarm(v, c, scale);
                case Design.Notch: return Notch(v, c, scale);
                case Design.Pill: return Pill(v, c, scale);
                case Design.NeonHighway: return NeonHighway(v, c, scale);
                case Design.Farmhouse: return Farmhouse(v, c, scale);
                case Design.Clay: return Clay(v, c, scale);
                case Design.NeonTube: return NeonTube(v, c, scale);
                case Design.StreetHud: return StreetHud(v, c, scale);
                default: return Windows11(v, c, scale);
            }
        }

        public static bool IsPixel(Design d)
        {
            return d == Design.PixelArt || d == Design.CyberPixel || d == Design.CozyFarm || d == Design.NeonHighway || d == Design.Farmhouse;
        }

        public static Color Main(Config c, Color designDefault)
        {
            switch (c.Tint)
            {
                case Tint.Lime: return Color.FromArgb(140, 255, 46);
                case Tint.Cyan: return Color.FromArgb(0, 234, 255);
                case Tint.Magenta: return Color.FromArgb(255, 46, 151);
                case Tint.Amber: return Color.FromArgb(255, 176, 32);
                case Tint.WindowsAccent: return Lift(WindowsLook.Accent);
                case Tint.Custom: return Lift(Color.FromArgb(255, Color.FromArgb(c.CustomColor)));
                default: return designDefault;
            }
        }
        // Very dark colours would vanish on the dark backgrounds.
        static Color Lift(Color c)
        {
            int max = Math.Max(c.R, Math.Max(c.G, c.B));
            return max >= 150 ? c : Mix(c, Color.White, (150 - max) / 255.0);
        }
        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        static Color A(int alpha, Color c) { return Color.FromArgb(alpha, c); }
        static int PixelStep(float scale) { return Math.Max(1, (int)Math.Round(3 * scale)); }
        static int Hash(int a, int b) { unchecked { int h = a * 73856093 ^ b * 19349663; h ^= h >> 13; h *= 1274126177; return (h ^ h >> 16) & 0x7FFFFFFF; } }

        static Graphics Begin(Bitmap b, float scale)
        {
            Graphics g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.ScaleTransform(scale, scale);
            return g;
        }
        static Bitmap Make(float w, float h, float scale)
        {
            return new Bitmap((int)Math.Ceiling(w * scale), (int)Math.Ceiling(h * scale), PixelFormat.Format32bppPArgb);
        }
        static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        static void Speaker(Graphics g, float x, float y, float s, Color c, double level, bool muted)
        {
            using (var b = new SolidBrush(c))
            using (var pen = new Pen(c, 1.5f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                var cone = new[] { new PointF(x, y + 5.5f * s), new PointF(x + 3 * s, y + 5.5f * s), new PointF(x + 7.5f * s, y + 1.5f * s),
                    new PointF(x + 7.5f * s, y + 14.5f * s), new PointF(x + 3 * s, y + 10.5f * s), new PointF(x, y + 10.5f * s) };
                g.FillPolygon(b, cone);
                using (var edge = new Pen(c, 0.8f * s) { LineJoin = LineJoin.Round }) g.DrawPolygon(edge, cone);
                if (muted)
                {
                    g.DrawLine(pen, x + 11 * s, y + 5.5f * s, x + 16 * s, y + 10.5f * s);
                    g.DrawLine(pen, x + 16 * s, y + 5.5f * s, x + 11 * s, y + 10.5f * s);
                    return;
                }
                if (level > 0.02) g.DrawArc(pen, x + 5.5f * s, y + 5 * s, 6 * s, 6 * s, -50, 100);
                if (level > 0.4) g.DrawArc(pen, x + 3.5f * s, y + 2.5f * s, 11 * s, 11 * s, -48, 96);
                if (level > 0.75) g.DrawArc(pen, x + 1.5f * s, y, 16 * s, 16 * s, -46, 92);
            }
        }
        // Widest text a unit can produce, so that the bar never jumps while the number changes.
        static string Widest(Unit u)
        {
            switch (u)
            {
                case Unit.Decibel: return "-60.0 dB";
                case Unit.DecibelAndPercent: return "-60.0 dB  120%";
                case Unit.Steps: return "20/20";
                case Unit.Hidden: return "Muted";
                default: return "230%";
            }
        }

        // ------------------------------------------------------------------ Windows 11
        static Bitmap Windows11(View v, Config c, float scale)
        {
            bool light = WindowsLook.LightTaskbar;
            Color bg = light ? Color.FromArgb(247, 249, 249, 249) : Color.FromArgb(247, 44, 44, 44);
            Color fg = light ? Color.FromArgb(27, 27, 27) : Color.White;
            Color track = light ? Color.FromArgb(150, 150, 150) : Color.FromArgb(135, 135, 135);
            Color accent = c.Tint == Tint.DesignDefault ? WindowsLook.Accent : Main(c, Color.Empty);
            if (c.Tint == Tint.DesignDefault && !light) accent = Mix(accent, Color.White, 0.35);

            using (var font = new Font("Segoe UI", 14, GraphicsUnit.Pixel))
            {
                float tw;
                using (var probe = new Bitmap(1, 1)) using (var pg = Graphics.FromImage(probe))
                    tw = c.Unit == Unit.Hidden && !v.Muted ? 0 : pg.MeasureString(Widest(c.Unit), font).Width;
                tw = Math.Max(tw, v.Muted ? 48 : 0);
                const float m = 8, bar = 150;
                float h = c.Simplistic ? 32 : 48;
                float w = 50 + bar + (tw > 0 ? 8 + tw : 0) + 14;
                Bitmap b = Make(w + 2 * m, h + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    for (int i = 6; i > 0; i--)
                        using (var s = Round(m - i, m - i + 2, w + 2 * i, h + 2 * i - 1, 8 + i)) using (var sb = new SolidBrush(Color.FromArgb(9, 0, 0, 0)))
                            g.FillPath(sb, s);
                    using (var p = Round(m + .5f, m + .5f, w - 1, h - 1, 8))
                    {
                        g.CompositingMode = CompositingMode.SourceOver;
                        using (var br = new SolidBrush(bg)) g.FillPath(br, p);
                        using (var pen = new Pen(Color.FromArgb(light ? 30 : 45, light ? Color.Black : Color.White))) g.DrawPath(pen, p);
                    }
                    Speaker(g, m + 17, m + h / 2 - 8, 1, fg, v.Level, v.Muted);
                    float x = m + 50, y = m + h / 2 - 2;
                    using (var p = Round(x, y, bar, 4, 2)) using (var br = new SolidBrush(track)) g.FillPath(br, p);
                    float fill = (float)(bar * v.Level);
                    if (fill > 1)
                        using (var p = Round(x, y, Math.Max(4, fill), 4, 2)) using (var br = new SolidBrush(v.Muted ? track : accent)) g.FillPath(br, p);
                    using (var br = new SolidBrush(A(150, fg))) if (!c.Simplistic && !v.Windows) g.FillRectangle(br, x + (float)(bar * Zero), y - 4, 1, 3);
                    if (tw > 0)
                        using (var br = new SolidBrush(fg)) using (var f = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                            g.DrawString(v.Muted ? "Muted" : v.Text, font, br, new RectangleF(x + bar + 4, m, tw + 6, h), f);
                }
                return b;
            }
        }

        // ------------------------------------------------------------------ Pixel art
        static readonly string[] PixSpeaker = {
            ".....##", "....###", "...####", "#######", "#######", "#######", "#######", "...####", "....###", ".....##" };
        static readonly string[] PixWave1 = { "#.", ".#", ".#", "#." };
        static readonly string[] PixWave2 = { "#..", ".#.", "..#", "..#", "..#", "..#", ".#.", "#.." };
        static readonly string[] PixCross = { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" };

        static void PixelIcon(Pixels p, int x, int y, Color c, double level, bool muted)
        {
            p.Sprite(x, y, PixSpeaker, c);
            if (muted) { p.Sprite(x + 9, y + 3, PixCross, c); return; }
            if (level > 0.05) p.Sprite(x + 8, y + 3, PixWave1, c);
            if (level > 0.5) p.Sprite(x + 10, y + 1, PixWave2, c);
        }

        static Bitmap PixelArt(View v, Config c, float scale)
        {
            if (c.Simplistic) return PixelArtSlim(v, c, scale);
            Color line = Color.FromArgb(18, 16, 32), bg = Color.FromArgb(48, 44, 82), hi = Color.FromArgb(104, 98, 160),
                lo = Color.FromArgb(32, 29, 58), white = Color.FromArgb(255, 244, 224);
            Color ok = Main(c, Color.FromArgb(94, 222, 110)), hot = Color.FromArgb(255, 96, 84), mid = Color.FromArgb(255, 208, 72);
            const int W = 126, H = 33;
            var p = new Pixels(W, H);
            p.Fill(0, 0, W, H, line);
            p.Fill(1, 1, W - 2, H - 2, bg);
            p.Fill(1, 1, W - 2, 1, hi); p.Fill(1, 1, 1, H - 2, hi);
            p.Fill(1, H - 3, W - 2, 2, lo); p.Fill(W - 2, 2, 1, H - 3, lo);
            foreach (int x in new[] { 0, W - 1 }) foreach (int y in new[] { 0, H - 1 })
                {
                    int sx = x == 0 ? 1 : -1, sy = y == 0 ? 1 : -1;
                    p.Clear(x, y); p.Clear(x + sx, y); p.Clear(x, y + sy);
                    p.Set(x + sx, y + sy, line);
                }
            // icon in an inset box
            p.Fill(5, 5, 21, 21, line); p.Fill(6, 6, 19, 19, lo);
            int bounce = c.Effects && v.Kick > 0.55 ? -1 : 0;
            PixelIcon(p, 9, 11 + bounce, v.Muted ? hot : white, v.Level, v.Muted);

            string text = v.Muted ? "MUTED" : v.Text;
            int tw = Pixels.TextWidth(text), right = W - 6;
            p.Text(right - tw + 1, 7, text, line); p.Text(right - tw, 6, text, v.Muted ? hot : white);
            string name = Pixels.Fit(v.Name.ToUpperInvariant(), right - tw - 6 - 30);
            p.Text(31, 7, name, line); p.Text(30, 6, name, Mix(bg, white, .62));

            // 18 blocks; the last three are above 0 dB
            const int n = 18, x0 = 30, y0 = 16;
            p.Fill(x0 - 1, y0 - 1, n * 5 + 1, 11, line);
            double lit = v.Level * n;
            for (int i = 0; i < n; i++)
            {
                Color s = tintBlocks(i, n, ok, mid, hot, c.Tint == Tint.DesignDefault);
                int x = x0 + i * 5;
                bool on = lit > i + 0.25;
                if (!on) { p.Fill(x, y0, 4, 9, lo); p.Fill(x, y0 + 8, 4, 1, Mix(lo, line, .4)); continue; }
                if (v.Muted) s = Color.FromArgb(110, 104, 140);
                p.Fill(x, y0, 4, 9, s);
                p.Fill(x, y0, 4, 2, Mix(s, Color.White, .5));
                p.Fill(x, y0 + 7, 4, 2, Mix(s, line, .4));
            }
            return p.ToBitmap(PixelStep(scale));
        }
        static Color tintBlocks(int i, int n, Color ok, Color mid, Color hot, bool ramp)
        {
            if (i >= n * Zero) return hot;
            return ramp && i >= n * Zero - 4 ? mid : ok;
        }

        // ------------------------------------------------------------------ Cyberpunk
        static readonly string CyberFont = PickFont("Bahnschrift", "Segoe UI Semibold", "Segoe UI");
        static string PickFont(params string[] names)
        {
            foreach (string n in names)
            {
                try { using (var f = new Font(n, 10, FontStyle.Bold)) if (f.Name == n) return n; }
                catch (ArgumentException) { } // not installed, or has no bold
            }
            return "Arial";
        }
        static PointF[] CutBox(float x, float y, float w, float h, float a, float b)
        {
            return new[] { new PointF(x + a, y), new PointF(x + w, y), new PointF(x + w, y + h - b), new PointF(x + w - b, y + h),
                new PointF(x, y + h), new PointF(x, y + a) };
        }
        static Bitmap Cyberpunk(View v, Config c, float scale)
        {
            if (c.Simplistic) return CyberpunkSlim(v, c, scale);
            Color main = Main(c, Color.FromArgb(0, 234, 255)), hot = c.Tint == Tint.Magenta ? Color.FromArgb(0, 234, 255) : Color.FromArgb(255, 32, 110);
            Color ink = Color.FromArgb(9, 8, 18), use = v.Muted ? hot : main;
            const float m = 9, W = 356, H = 76;
            Bitmap b = Make(W + 2 * m, H + 2 * m, scale);
            using (Graphics g = Begin(b, scale))
            {
                PointF[] box = CutBox(m, m, W, H, 14, 18);
                for (int i = 4; i > 0; i--)
                    using (var pen = new Pen(A(16, use), i * 4) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, box);
                g.CompositingMode = CompositingMode.SourceCopy;
                using (var br = new SolidBrush(A(240, ink))) g.FillPolygon(br, box);
                g.CompositingMode = CompositingMode.SourceOver;
                using (var pen = new Pen(A(210, use), 1.4f)) g.DrawPolygon(pen, box);

                // solid icon plate
                using (var br = new SolidBrush(use)) g.FillPolygon(br, CutBox(m + 6, m + 6, 50, H - 12, 10, 12));
                Speaker(g, m + 18, m + 24, 1.6f, ink, v.Level, v.Muted);

                float x = m + 70, right = m + W - 14;
                using (var small = new Font(CyberFont, 11, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var big = new Font(CyberFont, 25, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (var near = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    string t = v.Muted ? "MUTED" : v.Text;
                    var rt = new RectangleF(x, m + 6, right - x + 4, 32);
                    float tw = g.MeasureString(t, big).Width;
                    float split = c.Effects ? 1.2f + 3f * (float)v.Kick : 1.2f;
                    DrawAt(g, t, big, A(170, hot), rt, split, far);
                    DrawAt(g, t, big, A(170, Color.FromArgb(0, 234, 255)), rt, -split, far);
                    DrawAt(g, t, big, Color.White, rt, 0, far);
                    using (var br = new SolidBrush(use))
                        g.DrawString(v.Name.ToUpperInvariant(), small, br, new RectangleF(x - 2, m + 10, Math.Max(20, right - x - tw), 16), near);
                    using (var br = new SolidBrush(A(150, use)))
                        for (int i = 0; i < 5; i++) g.FillRectangle(br, x + i * 6, m + 28, i == 4 ? 14 : 3, 3);
                }

                const int n = 32;
                float sw = (right - x) / n, y = m + 45, sh = 17;
                double lit = v.Level * n;
                for (int i = 0; i < n; i++)
                {
                    float sx = x + i * sw;
                    var s = new[] { new PointF(sx + 5, y), new PointF(sx + sw + 2.5f, y), new PointF(sx + sw - 2.5f, y + sh), new PointF(sx, y + sh) };
                    bool over = i >= n * Zero, on = lit > i + 0.3;
                    Color col = over ? hot : main;
                    if (on && !v.Muted)
                    {
                        using (var pen = new Pen(A(46, col), 5) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, s);
                        bool head = lit <= i + 1.3;
                        using (var br = new SolidBrush(head ? Color.White : col)) g.FillPolygon(br, s);
                    }
                    else using (var br = new SolidBrush(A(on ? 110 : 42, on ? hot : col))) g.FillPolygon(br, s);
                }
                using (var clip = new GraphicsPath())
                {
                    clip.AddPolygon(box);
                    g.SetClip(clip);
                }
                using (var br = new SolidBrush(A(38, Color.Black)))
                    for (float ly = m + 2; ly < m + H - 1; ly += 3) g.FillRectangle(br, m + 2, ly, W - 4, 1);
            }
            return c.Effects && v.Kick > 0.35 ? Glitch(b, v, scale) : b;
        }
        static void DrawAt(Graphics g, string s, Font f, Color c, RectangleF r, float dx, StringFormat sf)
        {
            r.X += dx;
            using (var b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
        }
        // Moves a few horizontal slices sideways.
        static Bitmap Glitch(Bitmap src, View v, float scale)
        {
            var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            int step = (int)(v.Time * 25), y = 0, k = 0;
            using (Graphics g = Graphics.FromImage(b))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                while (y < src.Height)
                {
                    int r = Hash(step, k++), h = Math.Min(src.Height - y, (int)((4 + r % 12) * scale) + 1);
                    int dx = r / 16 % 4 == 0 ? (int)((r / 64 % 13 - 6) * scale * v.Kick) : 0;
                    g.DrawImage(src, new Rectangle(dx, y, src.Width, h), 0, y, src.Width, h, GraphicsUnit.Pixel);
                    y += h;
                }
            }
            src.Dispose();
            return b;
        }

        // ------------------------------------------------------------------ Cyberpunk + pixel art
        // A night skyline: the louder it gets, the further the city lights up.
        static Bitmap CyberPixel(View v, Config c, float scale)
        {
            const int n = 20;
            bool slim = c.Simplistic;
            int bw = slim ? 5 : 6;
            int reserve = slim ? SlimTextWidth(c) : 0;
            int W = slim ? 10 + n * bw + (reserve > 0 ? reserve + 6 : 0) : 132, H = slim ? 19 : 46, ground = slim ? 14 : 37;
            Color main = Main(c, Color.FromArgb(0, 234, 255));
            Color hot = c.Tint == Tint.Magenta ? Color.FromArgb(0, 234, 255) : Color.FromArgb(255, 46, 151);
            Color ink = Color.FromArgb(9, 7, 20), use = v.Muted ? hot : main;
            var p = new Pixels(W, H);
            Color top = Color.FromArgb(14, 9, 34), low = Mix(Color.FromArgb(66, 20, 88), hot, .18);
            int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double t = Math.Max(0, slim ? y / 14.0 : (y - 9) / 28.0) * 5;
                    int band = (int)(t + bayer[(y & 3) * 4 + (x & 3)] / 16.0);
                    p.Set(x, y, y >= ground ? ink : Mix(top, low, Math.Min(5, band) / 5.0));
                }
            for (int i = 0; i < (slim ? 0 : 14); i++)
            {
                int sx = 4 + Hash(i, 5) % (W - 8), sy = 14 + Hash(i, 9) % 7;
                if (!c.Effects || Hash(i, (int)(v.Time * 3)) % 5 != 0) p.Set(sx, sy, A(150, Color.White));
            }

            double lit = v.Level * n;
            int bx = 5;
            for (int i = 0; i < n; i++)
            {
                int h = slim ? 4 + Hash(i, 3) % 6 : 8 + Hash(i, 3) % 10, by = ground - h;
                bool on = lit > i + 0.25, over = i >= n * Zero;
                Color neon = v.Muted ? Color.FromArgb(120, 40, 80) : over ? hot : main;
                Color wall = on ? Mix(ink, neon, .16) : Color.FromArgb(24, 17, 44);
                p.Fill(bx, by, bw, h, wall);
                Color edge = on ? neon : Color.FromArgb(46, 34, 74);
                p.Fill(bx, by, bw, 1, edge);
                if (!slim && Hash(i, 7) % 3 == 0) { p.Fill(bx + 2, by - 3, 1, 3, edge); if (on && !v.Muted) p.Set(bx + 2, by - 3, hot); }
                for (int wy = by + 2; wy < ground - 1; wy += 2)
                    for (int wx = bx + 1; wx < bx + bw - 1; wx += 2)
                    {
                        int r = Hash(i * 31 + wx, wy);
                        if (!on) { if (r % 6 == 0) p.Set(wx, wy, Color.FromArgb(58, 44, 90)); continue; }
                        if (r % 5 == 0 || (c.Effects && !v.Muted && Hash(r, (int)(v.Time * 4)) % 23 == 0)) continue;
                        p.Set(wx, wy, r % 7 == 0 && !v.Muted ? Color.FromArgb(255, 224, 130) : Mix(neon, Color.White, r % 3 == 0 ? .45 : .1));
                    }
                bx += bw;
            }
            // neon street = the exact level, with its wet reflection
            int street = (int)Math.Round(v.Level * (n * bw));
            p.Fill(5, ground, n * bw, 2, Color.FromArgb(46, 34, 74));
            for (int i = 0; i < street; i++)
            {
                Color neon = v.Muted ? Color.FromArgb(120, 40, 80) : i >= n * bw * Zero ? hot : main;
                p.Fill(5 + i, ground, 1, 2, neon);
                p.Set(5 + i, ground, Mix(neon, Color.White, .55));
                if (!slim && (i + 1) % 2 == 0) p.Set(5 + i, ground + 3, A(120, neon));
                if (!slim && i % 4 == 0) p.Set(5 + i, ground + 5, A(80, neon));
            }
            if (street > 0 && !v.Muted) p.Fill(4 + street, ground - 1, 1, 4, Color.White);

            string text = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
            int tw = Pixels.TextWidth(text), rx = W - (slim ? 5 : 6), ty = slim ? 6 : 5;
            p.Text(rx - tw + 1, ty, text, hot);
            p.Text(rx - tw - 1, ty, text, A(200, Color.FromArgb(0, 160, 200)));
            p.Text(rx - tw, ty, text, Color.White);
            if (!slim) p.Fill(5, 5, 2, 7, use);
            if (!slim) p.Text(9, 5, Pixels.Fit(v.Name.ToUpperInvariant(), rx - tw - 14), use);

            if (c.Effects && v.Kick > 0.35)
                for (int y = 3; y < H - 3; y++)
                {
                    int r = Hash((int)(v.Time * 22), y / 3);
                    if (r % 5 == 0) p.ShiftRow(y, r / 8 % 5 - 2);
                }
            // frame with stepped corners
            p.Fill(0, 0, W, 1, use); p.Fill(0, H - 1, W, 1, use); p.Fill(0, 0, 1, H, use); p.Fill(W - 1, 0, 1, H, use);
            int cut = slim ? 2 : 4;
            Corner(p, 0, 0, 1, 1, cut, use); Corner(p, W - 1, H - 1, -1, -1, cut, use);
            Corner(p, W - 1, 0, -1, 1, 1, use); Corner(p, 0, H - 1, 1, -1, 1, use);
            return p.ToBitmap(PixelStep(scale));
        }
        static void Corner(Pixels p, int x, int y, int sx, int sy, int n, Color line)
        {
            for (int j = 0; j < n; j++) for (int i = 0; i < n - j; i++) p.Clear(x + i * sx, y + j * sy);
            for (int j = 0; j <= n; j++) p.Set(x + (n - j) * sx, y + j * sy, line);
        }
    }
}
