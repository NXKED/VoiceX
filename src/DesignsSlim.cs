using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace VoiceX
{
    /// <summary>"Simplistic" versions: one row with icon, bar and number.</summary>
    static partial class Designs
    {
        // With "no number" the slim bars stay pure bars; the icon and colour show the mute.
        static string SlimText(View v, Config c)
        {
            return c.Unit == Unit.Hidden ? "" : v.Muted ? "MUTED" : v.Text;
        }
        static int SlimTextWidth(Config c)
        {
            return c.Unit == Unit.Hidden ? 0 : Math.Max(Pixels.TextWidth("MUTED"), Pixels.TextWidth(Widest(c.Unit)));
        }

        static Bitmap PixelArtSlim(View v, Config c, float scale)
        {
            Color line = Color.FromArgb(18, 16, 32), bg = Color.FromArgb(48, 44, 82), hi = Color.FromArgb(104, 98, 160),
                lo = Color.FromArgb(32, 29, 58), white = Color.FromArgb(255, 244, 224);
            Color ok = Main(c, Color.FromArgb(94, 222, 110)), hot = Color.FromArgb(255, 96, 84), mid = Color.FromArgb(255, 208, 72);
            const int n = 18, x0 = 20, H = 16;
            int reserve = SlimTextWidth(c), W = x0 + n * 4 + 4 + (reserve > 0 ? reserve + 4 : 0);
            var p = new Pixels(W, H);
            p.Fill(0, 0, W, H, line);
            p.Fill(1, 1, W - 2, H - 2, bg);
            p.Fill(1, 1, W - 2, 1, hi);
            p.Fill(1, H - 2, W - 2, 1, lo);
            p.Clear(0, 0); p.Clear(W - 1, 0); p.Clear(0, H - 1); p.Clear(W - 1, H - 1);
            PixelIcon(p, 4, 3, v.Muted ? hot : white, v.Level, v.Muted);
            p.Fill(x0 - 1, 4, n * 4 + 1, 8, line);
            for (int i = 0; i < n; i++)
            {
                int x = x0 + i * 4;
                if (v.Level * n <= i + 0.25) { p.Fill(x, 5, 3, 6, lo); continue; }
                Color s = v.Muted ? Color.FromArgb(110, 104, 140) : tintBlocks(i, n, ok, mid, hot, c.Tint == Tint.DesignDefault);
                p.Fill(x, 5, 3, 6, s);
                p.Fill(x, 5, 3, 1, Mix(s, Color.White, .5));
                p.Fill(x, 10, 3, 1, Mix(s, line, .4));
            }
            string t = SlimText(v, c);
            int tx = W - 4 - Pixels.TextWidth(t);
            p.Text(tx + 1, 5, t, line);
            p.Text(tx, 4, t, v.Muted ? hot : white);
            return p.ToBitmap(PixelStep(scale));
        }

        static float SlimVectorText(Config c, Font f)
        {
            if (c.Unit == Unit.Hidden) return 0;
            using (var b = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(b))
                return Math.Max(g.MeasureString("MUTED", f).Width, g.MeasureString(Widest(c.Unit), f).Width);
        }

        static Bitmap CyberpunkSlim(View v, Config c, float scale)
        {
            Color main = Main(c, Color.FromArgb(0, 234, 255)), hot = c.Tint == Tint.Magenta ? Color.FromArgb(0, 234, 255) : Color.FromArgb(255, 32, 110);
            Color ink = Color.FromArgb(9, 8, 18), use = v.Muted ? hot : main;
            const float m = 7, H = 30, bar = 200;
            const int n = 28;
            Bitmap b;
            using (var font = new Font(CyberFont, 16, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                float tw = SlimVectorText(c, font), W = 42 + bar + 12 + (tw > 0 ? tw + 2 : 0);
                b = Make(W + 2 * m, H + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    PointF[] box = CutBox(m, m, W, H, 8, 10);
                    for (int i = 3; i > 0; i--)
                        using (var pen = new Pen(A(18, use), i * 4) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, box);
                    g.CompositingMode = CompositingMode.SourceCopy;
                    using (var br = new SolidBrush(A(240, ink))) g.FillPolygon(br, box);
                    g.CompositingMode = CompositingMode.SourceOver;
                    using (var pen = new Pen(A(210, use), 1.2f)) g.DrawPolygon(pen, box);
                    Speaker(g, m + 13, m + 7, 1, use, v.Level, v.Muted);
                    float x = m + 42, y = m + 10, sw = bar / n, sh = 10;
                    double lit = v.Level * n;
                    for (int i = 0; i < n; i++)
                    {
                        float sx = x + i * sw;
                        var s = new[] { new PointF(sx + 3, y), new PointF(sx + sw + 1, y), new PointF(sx + sw - 2, y + sh), new PointF(sx, y + sh) };
                        bool on = lit > i + 0.3, head = on && lit <= i + 1.3 && !v.Muted;
                        Color col = i >= n * Zero ? hot : main;
                        if (on && !v.Muted) using (var pen = new Pen(A(40, col), 4) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, s);
                        using (var br = new SolidBrush(head ? Color.White : on ? v.Muted ? A(110, hot) : col : A(42, col))) g.FillPolygon(br, s);
                    }
                    if (tw > 0)
                        using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                        {
                            var rt = new RectangleF(x + bar, m + 1, W - 42 - bar - 5, H);
                            float split = c.Effects ? 1 + 2f * (float)v.Kick : 1;
                            DrawAt(g, SlimText(v, c), font, A(150, hot), rt, split, far);
                            DrawAt(g, SlimText(v, c), font, A(150, Color.FromArgb(0, 234, 255)), rt, -split, far);
                            DrawAt(g, SlimText(v, c), font, Color.White, rt, 0, far);
                        }
                }
            }
            return c.Effects && v.Kick > 0.35 ? Glitch(b, v, scale) : b;
        }
    }
}
