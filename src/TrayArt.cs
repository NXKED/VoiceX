using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VoiceX
{
    /// <summary>The live icon next to the clock, drawn for exactly the size that Windows asks for.</summary>
    static class TrayArt
    {
        static readonly Color Dark = Color.FromArgb(24, 20, 42), Red = Color.FromArgb(255, 72, 84);

        static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(2 * r, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Bitmap Paint(int size, string text, Fader f, Config cfg, bool light)
        {
            var b = new Bitmap(size, size);
            float s = size / 16f;
            bool off = f == null, muted = !off && f.Muted;
            double level = off ? 0 : Math.Max(0, Math.Min(1, (f.Gain + 60) / 72));
            bool plain = cfg.Tint == Tint.DesignDefault;
            Color low = Designs.Main(cfg, Color.FromArgb(0, 196, 230)), high = plain ? Color.FromArgb(255, 46, 151) : low;
            if (muted) low = high = Red;
            if (off) low = high = Color.Gray;
            Color fg = light ? Color.FromArgb(24, 24, 28) : Color.White, faint = Color.FromArgb(light ? 70 : 84, fg);

            using (Graphics g = Graphics.FromImage(b))
            using (var ramp = new LinearGradientBrush(new RectangleF(0, -1, size, size + 2), high, low, 90f)) // low at the bottom, high at the top
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                switch (cfg.TrayStyle)
                {
                    case TrayStyle.Equalizer: Equalizer(g, s, level, muted || off, ramp, faint); break;
                    case TrayStyle.Ring: Ring(g, s, level, muted, off, ramp, faint, fg); break;
                    case TrayStyle.Number:
                        if (off) Equalizer(g, s, 0, true, ramp, faint);
                        else
                        {
                            Number(g, s, text, 2.5f, muted ? Red : fg);
                            using (var br = new SolidBrush(faint)) using (var p = Round(0, 12.5f * s, 16 * s, 2.5f * s, 1.2f * s)) g.FillPath(br, p);
                            if (level > .02) using (var br = new SolidBrush(low)) using (var p = Round(0, 12.5f * s, Math.Max(2.5f, (float)(16 * level)) * s, 2.5f * s, 1.2f * s)) g.FillPath(br, p);
                        }
                        break;
                    default:
                        // a tile that fills with color from below, the number on top
                        using (var tile = Round(0, 0, size, size, 3.6f * s))
                        {
                            using (var br = new SolidBrush(off ? Color.FromArgb(70, 70, 78) : Dark)) g.FillPath(br, tile);
                            float top = (float)Math.Round((1 - level) * size);
                            if (level > 0)
                            {
                                g.SetClip(new RectangleF(0, top, size, size - top));
                                g.FillPath(ramp, tile);
                                g.ResetClip();
                            }
                        }
                        if (off) Equalizer(g, s, 0, true, ramp, Color.FromArgb(170, Color.White));
                        else
                        {
                            using (var shade = new SolidBrush(Color.FromArgb(120, Dark)))
                                foreach (var o in new[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) })
                                    Digits(g, shade, s, text, 4.5f, o.X, o.Y);
                            Number(g, s, text, 4.5f, Color.White);
                        }
                        break;
                }
            }
            return b;
        }

        static void Number(Graphics g, float s, string text, float y, Color c)
        {
            using (var br = new SolidBrush(c)) Digits(g, br, s, text, y, 0, 0);
        }
        // Digits start on a whole pixel and, at 100% and 200% scaling, are drawn without soft edges.
        static void Digits(Graphics g, Brush br, float s, string text, float y, int dx, int dy)
        {
            SmoothingMode old = g.SmoothingMode;
            if (s == (int)s) g.SmoothingMode = SmoothingMode.None;
            Pixels.TextScaled(g, br, (float)Math.Floor((16 - Pixels.TrayWidth(text)) / 2.0 * s) + dx, (float)Math.Floor(y * s) + dy, s, text);
            g.SmoothingMode = old;
        }

        // Five bars like in the app icon; they light up from left to right.
        static void Equalizer(Graphics g, float s, double level, bool dead, Brush ramp, Color faint)
        {
            float[] h = { 5, 9, 14, 10, 6 };
            float bar = Math.Max(2, (float)Math.Round(2.2 * s)), step = bar + Math.Max(1, (float)Math.Floor(1.1 * s)), left = (float)Math.Floor((16 * s - 4 * step - bar) / 2); // whole pixels
            for (int i = 0; i < 5; i++)
            {
                float tall = (float)Math.Round(h[i] * s), x = left + i * step, y = (float)Math.Round(8 * s - tall / 2);
                double part = Math.Max(0, Math.Min(1, level * 5 - i));
                float fill = (float)Math.Round(tall * part); // each bar fills from below
                using (var br = new SolidBrush(faint)) Bar(g, br, x, y, bar, tall, y, tall);
                if (fill > 0) Bar(g, ramp, x, y, bar, tall, y + tall - fill, fill);
            }
            if (dead)
                using (var pen = new Pen(((LinearGradientBrush)ramp).LinearColors[0], 1.8f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, 2.5f * s, 13.5f * s, 13.5f * s, 2.5f * s);
        }

        // One bar on whole pixels with trimmed corners, cut to the rows from "from" on.
        static void Bar(Graphics g, Brush b, float x, float y, float w, float h, float from, float rows)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            float cut = w >= 3 ? 1 : 0, top = Math.Max(from, y + cut), end = Math.Min(from + rows, y + h - cut);
            if (end > top) g.FillRectangle(b, x, top, w, end - top);
            if (cut > 0 && from <= y) g.FillRectangle(b, x + 1, y, w - 2, 1);
            if (cut > 0) g.FillRectangle(b, x + 1, y + h - 1, w - 2, 1);
            g.SmoothingMode = old;
        }

        // Open gauge ring with a speaker in the middle.
        static void Ring(Graphics g, float s, double level, bool muted, bool off, Brush ramp, Color faint, Color fg)
        {
            var r = new RectangleF(1.3f * s, 1.3f * s, 13.4f * s, 13.4f * s);
            using (var pen = new Pen(faint, 2.4f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, r, 135, 270);
            if (level > .01) using (var pen = new Pen(ramp, 2.4f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, r, 135, (float)(270 * level));
            using (var br = new SolidBrush(off ? Color.Gray : muted ? Red : fg))
            {
                g.FillRectangle(br, 5 * s, 6.5f * s, 2.2f * s, 3 * s);
                g.FillPolygon(br, new[] { new PointF(7 * s, 6.5f * s), new PointF(10 * s, 4.3f * s), new PointF(10 * s, 11.7f * s), new PointF(7 * s, 9.5f * s) });
            }
        }

        public static Icon Draw(int size, string text, Fader f, Config cfg, bool light)
        {
            using (Bitmap b = Paint(size, text, f, cfg, light)) return Icon.FromHandle(b.GetHicon());
        }
    }
}
