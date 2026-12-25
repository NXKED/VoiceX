using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace VoiceX
{
    static partial class Designs
    {
        // ------------------------------------------------------------------ Cozy farm
        // A vegetable patch: louder = more of the field has grown. The watered (dark) soil marks the exact level.
        static readonly string[][] Crops = {
            new[] { "..g..g..", ".ggGGgg.", "..gGGg..", "..rhrr..", ".rhrrrr.", ".rrrrRR.", "..rRRR.." },                                  // radish
            new[] { ".y..y...", "yy.yy.y.", "yY.yYyy.", ".Y.Y.yY.", ".w.w..Y.", ".w.w.w..", ".w.w.w..", ".ww.ww.." },                       // wheat
            new[] { "..gggg..", ".gbggbg.", "ggggbggg", "gbggggbg", "gGgbgGgG", ".GGgGGG." },                                               // berries
            new[] { "...w....", "..gwgg..", ".grgwgg.", ".rrRgrg.", "..gGrrR.", ".ggGrRg.", "..rgGgg.", "..RrGg..", "...Gw..." },           // tomatoes
            new[] { "..yyy...", ".yywyy..", ".ywwwy..", ".yywyy..", "..yyy...", "...G....", ".g.G.g..", ".ggGgg..", "...G...." } };         // sunflower
        static readonly string[] Pumpkin = { "....G...", "...Gg...", ".oOoOo..", "ohoOoOoO", "ohoOoOoO", "ooOoOoOO", ".OoOoOO." };
        static readonly string[] Sprout = { ".g..g...", "..gg....", "..G....." };
        static readonly string[] Young = { ".g...g..", ".gg.gg..", "..gGg...", ".ggGgg..", "...G...." };

        static Color Night(Color c) { int l = (c.R * 3 + c.G * 5 + c.B * 2) / 10; return Color.FromArgb(l * 45 / 100 + 14, l / 2 + 18, l * 65 / 100 + 34); }

        static Bitmap CozyFarm(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            int n = slim ? 12 : 15;
            int reserve = slim ? SlimTextWidth(c) : 0;
            int W = slim ? n * 8 + 8 + (reserve > 0 ? reserve + 6 : 0) : 132, H = slim ? 21 : 48;
            int sceneX = slim ? 4 : 6, sceneTop = slim ? 3 : 18, soil = slim ? 14 : 37, sceneEnd = slim ? 18 : 43;
            Func<Color, Color> day = delegate(Color x) { return v.Muted ? Night(x) : x; };
            Color outline = Color.FromArgb(62, 32, 22), wood = Color.FromArgb(184, 112, 58), woodHi = Color.FromArgb(222, 154, 88),
                woodLo = Color.FromArgb(140, 78, 42), paper = Color.FromArgb(250, 222, 164), paperLo = Color.FromArgb(232, 192, 128), ink = Color.FromArgb(86, 44, 28);
            var p = new Pixels(W, H);

            // plank frame with grain
            p.Fill(0, 0, W, H, outline);
            p.Fill(1, 1, W - 2, H - 2, wood);
            p.Fill(1, 1, W - 2, 1, woodHi);
            p.Fill(1, H - 2, W - 2, 1, woodLo);
            for (int i = 0; i < W / 5; i++)
            {
                int gx = 3 + Hash(i, 21) % (W - 12), gy = 2 + Hash(i, 22) % (H - 4);
                p.Fill(gx, gy, 3 + Hash(i, 23) % 5, 1, Hash(i, 24) % 2 == 0 ? woodLo : woodHi);
            }
            foreach (int x in new[] { 0, W - 1 }) foreach (int y in new[] { 0, H - 1 }) p.Clear(x, y);

            string text = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
            int tw = Pixels.TextWidth(text);
            if (!slim)
            {
                // paper label with name and value
                p.Fill(5, 4, W - 10, 13, outline);
                p.Fill(6, 5, W - 12, 11, paper);
                p.Fill(6, 15, W - 12, 1, paperLo);
                foreach (int nx in new[] { 2, W - 4 }) foreach (int ny in new[] { 3, H - 5 }) { p.Fill(nx, ny, 2, 2, outline); p.Set(nx, ny, woodHi); }
                p.Text(W - 9 - tw, 7, text, v.Muted ? Color.FromArgb(190, 50, 40) : ink);
                p.Text(9, 7, Pixels.Fit(v.Name.ToUpperInvariant(), W - 26 - tw), Color.FromArgb(166, 98, 50));
            }
            else if (reserve > 0)
            {
                int px = sceneX + n * 8 + 2, pw = W - px - 3;
                p.Fill(px - 1, 3, pw + 2, 15, outline);
                p.Fill(px, 4, pw, 13, paper);
                p.Fill(px, 16, pw, 1, paperLo);
                p.Text(px + pw - 2 - tw, 7, text, v.Muted ? Color.FromArgb(190, 50, 40) : ink);
            }

            // sky, hills, soil
            int sw = n * 8;
            p.Fill(sceneX - 1, sceneTop - 1 + (slim ? 0 : 1), sw + 2, sceneEnd - sceneTop + 1 + (slim ? 1 : 0), outline);
            if (!slim) sceneTop++;
            Color sky = day(Color.FromArgb(126, 204, 240)), skyLow = day(Color.FromArgb(190, 232, 236)), far = day(Color.FromArgb(118, 190, 110)), near = day(Color.FromArgb(86, 164, 78));
            for (int x = 0; x < sw; x++)
            {
                int hill = soil - (slim ? 3 : 6) - (int)Math.Round((slim ? 1 : 2.4) * Math.Sin(x * 0.09 + 1) + (slim ? .5 : 1.2) * Math.Sin(x * 0.23));
                for (int y = sceneTop; y < soil; y++)
                    p.Set(sceneX + x, y, y >= hill + (slim ? 2 : 3) ? near : y >= hill ? far : y > sceneTop + (soil - sceneTop) / 2 ? skyLow : sky);
            }
            if (!slim)
            {
                Color sun = v.Muted ? Color.FromArgb(226, 230, 240) : Color.FromArgb(255, 226, 96);
                p.Fill(sceneX + 104, sceneTop + 2, 5, 3, sun); p.Fill(sceneX + 105, sceneTop + 1, 3, 5, sun);
                if (v.Muted) p.Fill(sceneX + 106, sceneTop + 1, 3, 3, sky);
                int drift = c.Effects ? (int)(v.Time * 2) : 0;
                foreach (int cx in new[] { 14, 62 })
                    for (int i = 0; i < 11; i++)
                    {
                        int x = (cx + drift + i) % sw;
                        p.Set(sceneX + x, sceneTop + 3, day(Color.White));
                        if (i > 1 && i < 8) p.Set(sceneX + x, sceneTop + 2, day(Color.White));
                    }
            }
            int wet = (int)Math.Round(v.Level * sw);
            for (int x = 0; x < sw; x++)
                for (int y = soil; y < sceneEnd; y++)
                {
                    bool furrow = x % 8 == 7 || y == sceneEnd - 1;
                    Color e = x < wet ? furrow ? Color.FromArgb(70, 40, 32) : Color.FromArgb(104, 62, 44) : furrow ? Color.FromArgb(146, 94, 56) : Color.FromArgb(190, 132, 82);
                    if (y == soil) e = Mix(e, Color.White, .14);
                    p.Set(sceneX + x, y, day(e));
                }

            // crops
            bool tinted = c.Tint != Tint.DesignDefault;
            Color fruit = Main(c, Color.FromArgb(228, 62, 70));
            var pal = new Dictionary<char, Color>
            {
                { 'g', Color.FromArgb(74, 176, 62) }, { 'G', Color.FromArgb(34, 112, 54) }, { 'w', Color.FromArgb(128, 80, 42) },
                { 'r', fruit }, { 'R', Mix(fruit, outline, .4) }, { 'h', Mix(fruit, Color.White, .6) },
                { 'y', tinted ? Mix(fruit, Color.White, .25) : Color.FromArgb(255, 212, 64) }, { 'Y', tinted ? fruit : Color.FromArgb(222, 158, 40) },
                { 'b', tinted ? fruit : Color.FromArgb(70, 90, 214) },
                { 'o', Color.FromArgb(246, 142, 38) }, { 'O', Color.FromArgb(204, 92, 26) }
            };
            if (v.Muted) foreach (char k in new List<char>(pal.Keys)) pal[k] = Night(pal[k]);
            for (int i = 0; i < n; i++)
            {
                double grown = v.Level * n - i;
                string[] art = grown >= 0.75 ? (i >= n * Zero ? Pumpkin : Crops[i % Crops.Length]) : grown >= 0.4 ? Young : grown > 0.05 ? Sprout : null;
                int x = sceneX + i * 8;
                if (art == null) { p.Fill(x + 3, soil, 2, 1, day(Color.FromArgb(232, 214, 170))); continue; }
                int hop = c.Effects && !slim && !v.Muted && v.Kick > 0.4 && i % 2 == (int)(v.Time * 12) % 2 ? 1 : 0;
                int y = soil + 1 - art.Length - hop;
                if (slim && y < sceneTop) y = sceneTop;
                p.Sprite(x, y, art, pal);
            }
            return p.ToBitmap(PixelStep(scale));
        }

        // ------------------------------------------------------------------ Cyberpunk street HUD
        static void Hatch(Graphics g, RectangleF r, Color c, float step, float width)
        {
            GraphicsState st = g.Save();
            g.SetClip(r, CombineMode.Intersect);
            using (var pen = new Pen(c, width))
                for (float x = r.Left - r.Height; x < r.Right; x += step) g.DrawLine(pen, x, r.Bottom + 1, x + r.Height + 2, r.Top - 1);
            g.Restore(st);
        }

        static Bitmap StreetHud(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            Color main = Main(c, Color.FromArgb(255, 82, 70)), cold = c.Tint == Tint.Cyan ? Color.FromArgb(255, 82, 70) : Color.FromArgb(96, 244, 228);
            if (v.Muted) { main = Mix(main, Color.FromArgb(90, 80, 88), .6); cold = Color.FromArgb(255, 82, 70); }
            const float m = 7;
            float H = slim ? 32 : 78, bar = slim ? 200 : 0;
            Bitmap b;
            using (var small = new Font(CyberFont, 11, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var tiny = new Font(CyberFont, 9, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var big = new Font(CyberFont, slim ? 16 : 28, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var mid = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var near = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float tw = slim ? SlimVectorText(c, big) : 0;
                float W = slim ? 48 + bar + 10 + (tw > 0 ? tw + 4 : 0) : 372;
                b = Make(W + 2 * m, H + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    float x0 = m, y0 = m, x1 = m + W, y1 = m + H, k = slim ? 8 : 16;
                    // open panel: dark glass fading out, notched on the right
                    var shape = new[] { new PointF(x0, y0), new PointF(x1 - k, y0), new PointF(x1, y0 + k), new PointF(x1, y1),
                        new PointF(x0 + W * .42f, y1), new PointF(x0 + W * .42f - k / 2, y1 - k / 2), new PointF(x0, y1 - k / 2) };
                    using (var br = new LinearGradientBrush(new RectangleF(x0 - 1, y0, W + 2, H), Color.FromArgb(244, Mix(Color.FromArgb(14, 9, 14), main, .13)), Color.FromArgb(232, 11, 9, 15), 0f))
                        g.FillPolygon(br, shape);
                    using (var pen = new Pen(A(120, main), 1)) g.DrawPolygon(pen, shape);
                    // warning strip
                    float strip = slim ? 5 : 9;
                    using (var br = new SolidBrush(main)) g.FillRectangle(br, x0, y0, strip, H - k / 2);
                    if (!slim)
                    {
                        Hatch(g, new RectangleF(x0, y0 + 34, strip, H - k / 2 - 34), Color.FromArgb(16, 10, 14), 8, 3.4f);
                        using (var br = new SolidBrush(main)) g.FillRectangle(br, x0, y0, 120, 2.4f);
                        using (var br = new SolidBrush(cold)) g.FillRectangle(br, x1 - 40, y1 - 2.4f, 40, 2.4f);
                    }

                    float ix = x0 + (slim ? 16 : 24), iy = slim ? y0 + 8 : y0 + 15;
                    Speaker(g, ix, iy, slim ? 1 : 1.5f, v.Muted ? cold : main, v.Level, v.Muted);

                    float bx = slim ? x0 + 48 : x0 + 24, bw = slim ? bar : x1 - 16 - bx, by = slim ? y0 + 11 : y0 + 47, bh = slim ? 9 : 10;
                    float zero = bx + (float)(bw * Zero), px = bx + (float)(bw * v.Level);
                    // empty part hatched, filled part solid, louder than 0 dB in the cold colour
                    Hatch(g, new RectangleF(bx, by, bw, bh), A(80, main), 5, 1.2f);
                    using (var br = new SolidBrush(A(30, main))) g.FillRectangle(br, bx, by, bw, bh);
                    if (px - bx > 0.5f)
                    {
                        if (!v.Muted) using (var br = new SolidBrush(A(40, main))) g.FillRectangle(br, bx - 2, by - 3, Math.Min(px, zero) - bx + 4, bh + 6);
                        using (var br = new SolidBrush(v.Muted ? A(150, main) : main)) g.FillRectangle(br, bx, by, Math.Min(px, zero) - bx, bh);
                        if (px > zero) using (var br = new SolidBrush(cold)) g.FillRectangle(br, zero + 1.5f, by, Math.Max(0, px - zero - 1.5f), bh);
                    }
                    using (var br = new SolidBrush(cold)) g.FillRectangle(br, px - 1.5f, by - 4, 3, bh + 8);
                    if (!slim)
                    {
                        using (var br = new SolidBrush(cold)) g.FillPolygon(br, new[] { new PointF(px - 5, by - 9), new PointF(px + 5, by - 9), new PointF(px, by - 3) });
                        using (var br = new SolidBrush(A(190, main)))
                            foreach (int db in v.Windows ? new[] { 0, 25, 50, 75, 100 } : new[] { -60, -45, -30, -15, 0, 12 })
                            {
                                float tx = bx + bw * (v.Windows ? db / 100f : (db + 60) / 72f);
                                g.FillRectangle(br, tx - .5f, by + bh + 1, 1, 3);
                                if (v.Windows ? db > 0 : db > -60) g.DrawString(!v.Windows && db > 0 ? "+" + db : db.ToString(), tiny, br, new RectangleF(tx - 20, by + bh + 3, 40, 12), mid);
                            }
                    }

                    string t = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
                    var rt = slim ? new RectangleF(bx + bar, y0 + 1, x1 - bx - bar - 6, H) : new RectangleF(x0 + 60, y0 + 4, W - 74, 34);
                    float value = g.MeasureString(t, big).Width;
                    if (c.Effects && v.Kick > 0) DrawAt(g, t, big, A((int)(160 * v.Kick), main), rt, (float)(5 * v.Kick), far);
                    DrawAt(g, t, big, v.Muted ? cold : Color.FromArgb(232, 255, 252), rt, 0, far);
                    if (!slim)
                        using (var br = new SolidBrush(main))
                            g.DrawString(v.Name.ToUpperInvariant(), small, br, new RectangleF(x0 + 60, y0 + 15, Math.Max(20, W - 74 - value), 16), near);
                }
            }
            return c.Effects && v.Kick > 0.5 ? Glitch(b, v, scale) : b;
        }

        // ------------------------------------------------------------------ Notch
        // Hangs from the top edge of the screen and grows out of it. Popup.cs places it there.
        static double Ease(double t) { t = Math.Max(0, Math.Min(1, t)); return 1 - Math.Pow(1 - t, 3); }

        static Bitmap Notch(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            Color fg = Color.White, dim = Color.FromArgb(150, 150, 156), warn = Color.FromArgb(255, 94, 86);
            Color fill = v.Muted ? Color.FromArgb(110, 110, 116) : Main(c, Color.White);
            const float ear = 9;
            using (var font = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var near = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float tw = slim ? SlimVectorText(c, font) : 0;
                float W = slim ? 44 + 130 + 16 + (tw > 0 ? tw + 4 : 0) : 300, H = slim ? 32 : 66;
                Bitmap b = Make(W + 2 * ear, H + 1, scale);
                using (Graphics g = Begin(b, scale))
                {
                    double open = Ease(v.Open);
                    float w = (float)(W * (.45 + .55 * open)), h = Math.Max(1, (float)(H * open)), x = ear + (W - w) / 2, r = Math.Min(slim ? 13 : 20, h / 2), e = Math.Min(ear, h / 2);
                    using (var p = new GraphicsPath())
                    {
                        p.AddArc(x - 2 * e, 0, 2 * e, 2 * e, 270, 90);          // hollow corner to the screen edge
                        p.AddArc(x, h - 2 * r, 2 * r, 2 * r, 180, -90);
                        p.AddArc(x + w - 2 * r, h - 2 * r, 2 * r, 2 * r, 90, -90);
                        p.AddArc(x + w, 0, 2 * e, 2 * e, 180, 90);
                        p.CloseFigure();
                        using (var br = new SolidBrush(Color.Black)) g.FillPath(br, p);
                    }
                    int a = (int)(255 * Math.Max(0, (v.Open - .45) / .55)); // content appears once there is room
                    if (a <= 0) return b;
                    float left = ear + 16, right = ear + W - 16;
                    Speaker(g, left, slim ? 8 : 12, 1, A(a, v.Muted ? warn : fg), v.Level, v.Muted);
                    float bx = slim ? left + 28 : left, bw = slim ? 130 : right - left, bh = slim ? 5 : 6, by = slim ? 13.5f : 43;
                    using (var p = Round(bx, by, bw, bh, bh / 2)) using (var br = new SolidBrush(Color.FromArgb(a * 60 / 255, Color.White))) g.FillPath(br, p);
                    float len = (float)(bw * v.Level);
                    if (len > 1) using (var p = Round(bx, by, Math.Max(bh, len), bh, bh / 2)) using (var br = new SolidBrush(A(a, fill))) g.FillPath(br, p);
                    string t = slim ? SlimText(v, c) : v.Muted ? "Muted" : v.Text;
                    DrawAt(g, t, font, A(a, v.Muted ? warn : fg), slim ? new RectangleF(bx + bw, 0, right - bx - bw + 4, H) : new RectangleF(left + 60, 9, right - left - 57, 22), 0, far);
                    if (!slim)
                        using (var br = new SolidBrush(A(a, dim)))
                            g.DrawString(v.Name, font, br, new RectangleF(left + 25, 9, Math.Max(20, right - left - 32 - g.MeasureString(t, font).Width), 22), near);
                }
                return b;
            }
        }

        // ------------------------------------------------------------------ Notch 2: floating pill
        // Pops out of a dot in its own centre and shrinks back into it.
        static Bitmap Pill(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            Color fg = Color.White, warn = Color.FromArgb(255, 94, 86);
            Color fill = v.Muted ? Color.FromArgb(110, 110, 116) : Main(c, Color.White);
            const float m = 16; // room for the bounce
            using (var font = new Font("Segoe UI", slim ? 13 : 14, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var near = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float H = slim ? 32 : 46, pad = slim ? 14 : 20, bar = slim ? 130 : 140, tw = SlimVectorText(c, font), name = 0;
                if (!slim)
                    using (var probe = new Bitmap(1, 1)) using (Graphics pg = Graphics.FromImage(probe))
                        name = Math.Min(120, pg.MeasureString(v.Name, font).Width + 4);
                float W = pad + 28 + name + bar + (tw > 0 ? 4 + tw : 0) + pad;
                Bitmap b = Make(W + 2 * m, H + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    // first a dot, then it stretches sideways
                    double open = Math.Max(0, v.Open), over = Math.Max(0, open - 1);
                    float h = (float)(H * (Math.Min(1, open * 2.2) + over * .5));
                    float w = h + (float)((W - H) * (Ease((open - .15) / .85) + over * .6));
                    w = Math.Min(w, W + 2 * m - 2); h = Math.Min(h, H + 2 * m - 2);
                    if (h < 1) return b;
                    float cx = m + W / 2, cy = m + H / 2;
                    using (var p = Round(cx - w / 2, cy - h / 2, w, h, h / 2))
                    {
                        using (var br = new SolidBrush(Color.Black)) g.FillPath(br, p);
                        using (var pen = new Pen(Color.FromArgb(34, Color.White), 1)) g.DrawPath(pen, p); // keeps it visible on black
                        g.SetClip(p);
                    }
                    int a = (int)(255 * Math.Max(0, Math.Min(1, (open - .5) / .4)));
                    if (a == 0) return b;
                    float x = m + pad;
                    Speaker(g, x, cy - 8, 1, A(a, v.Muted ? warn : fg), v.Level, v.Muted);
                    x += 28;
                    if (name > 0)
                    {
                        using (var br = new SolidBrush(A(a, Color.FromArgb(150, 150, 156)))) g.DrawString(v.Name, font, br, new RectangleF(x - 3, m, name, H + 1), near);
                        x += name;
                    }
                    const float bh = 6;
                    using (var p = Round(x, cy - bh / 2, bar, bh, bh / 2)) using (var br = new SolidBrush(Color.FromArgb(a * 60 / 255, Color.White))) g.FillPath(br, p);
                    float len = (float)(bar * v.Level);
                    if (len > 1) using (var p = Round(x, cy - bh / 2, Math.Max(bh, len), bh, bh / 2)) using (var br = new SolidBrush(A(a, fill))) g.FillPath(br, p);
                    if (tw > 0) DrawAt(g, SlimText(v, c), font, A(a, v.Muted ? warn : fg), new RectangleF(x + bar, m, W + m - pad - x - bar + 4, H + 1), 0, far);
                }
                return b;
            }
        }
    }
}
