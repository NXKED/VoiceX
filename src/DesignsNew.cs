using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace VoiceX
{
    static partial class Designs
    {
        // ------------------------------------------------------------------ Neon highway (cyberpunk pixel art)
        // A hover car races along an elevated road. Its light trail is the volume; the gate marks 0 dB.
        static readonly string[] HoverCar = {
            "......bbbbb.......",
            "....bbccccbb......",
            ".bbbbbccccbbbbbb..",
            "rbbbbbbbbbbbbbbbbl",
            "rBBBBBBBBBBBBBBBBl",
            ".B.uuuu....uuuu.B." };

        static Bitmap NeonHighway(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            int reserve = slim ? SlimTextWidth(c) : 0, L = slim ? 100 : 120, x0 = 6;
            int W = L + 12 + (reserve > 0 ? reserve + 5 : 0), H = slim ? 19 : 48, road = slim ? 13 : 36;
            Color main = Main(c, Color.FromArgb(255, 190, 32)), hot = c.Tint == Tint.Magenta ? Color.FromArgb(0, 234, 255) : Color.FromArgb(255, 52, 110);
            Color ink = Color.FromArgb(7, 10, 20), use = v.Muted ? hot : main;
            var p = new Pixels(W, H);

            // teal haze, dithered
            Color top = Color.FromArgb(9, 17, 38), low = Color.FromArgb(30, 128, 138);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double t = Math.Max(0, (y - (slim ? 0 : 10)) / (double)(road - (slim ? 0 : 10))) * 5 + ((x + y) % 2) * .5;
                    p.Set(x, y, y > road ? ink : Mix(top, low, Math.Min(5, (int)t) / 5.0));
                }
            if (!slim)
            {
                // huge moon behind the towers
                for (int y = -10; y <= 10; y++) for (int x = -10; x <= 10; x++)
                        if (x * x + y * y <= 105 && (y < 1 || y % 3 != 0)) p.Set(60 + x, 25 + y, v.Muted ? Color.FromArgb(120, 140, 160) : Mix(Color.FromArgb(255, 196, 120), hot, (y + 10) / 16.0 > 1 ? 1 : (y + 10) / 16.0));
            }
            // two layers of towers, the far one drifts slowly
            int drive = c.Effects && !v.Muted ? (int)(v.Time * 5) : 0;
            for (int layer = 0; layer < 2; layer++)
            {
                Color wall = layer == 0 ? Color.FromArgb(20, 72, 90) : Color.FromArgb(10, 28, 48);
                int off = layer == 0 ? drive / 2 : drive, step = layer == 0 ? 9 : 13;
                for (int x = 0; x < W; x++)
                {
                    int wx = x + off, id = wx / step, h = slim ? 3 + Hash(id, 41 + layer) % (layer == 0 ? 7 : 5) : 3 + Hash(id, 41 + layer) % 8;
                    if (wx % step == step - 1) h -= 2;
                    for (int y = road - h; y < road; y++)
                    {
                        p.Set(x, y, wall);
                        if (layer == 1 && y % 2 == 0 && wx % 3 == 1 && y > road - h && Hash(wx, y) % 4 == 0)
                            p.Set(x, y, v.Muted ? Color.FromArgb(40, 60, 80) : Hash(wx, y) % 3 == 0 ? hot : Color.FromArgb(70, 200, 210));
                    }
                }
            }
            if (c.Effects)
                for (int i = 0; i < (slim ? 10 : 26); i++) // rain
                {
                    int ry = (Hash(i, 61) + (int)(v.Time * 60)) % road, rx = (Hash(i, 62) + W * 4 - ry / 3) % W;
                    p.Set(rx, ry, Color.FromArgb(70, 170, 220, 235)); p.Set(rx, ry + 1, Color.FromArgb(40, 170, 220, 235));
                }

            // road deck with pillars
            p.Fill(0, road, W, slim ? 3 : 4, Color.FromArgb(26, 28, 46));
            p.Fill(0, road, W, 1, Color.FromArgb(58, 64, 92));
            if (!slim)
            {
                for (int x = 0; x < W; x++) if ((x + drive * 2) % 24 < 4) p.Fill(x, road + 4, 1, H - road - 4, Color.FromArgb(18, 20, 36));
                for (int x = 0; x < W; x++) if ((x + drive * 2) % 8 < 3) p.Set(x, road + 2, Color.FromArgb(84, 90, 120));
            }

            int car = x0 + 17 + (int)Math.Round(v.Level * (L - 17)); // nose of the car
            int gate = x0 + 17 + (int)Math.Round(Zero * (L - 17));
            Color gateColor = v.Level > Zero && !v.Muted ? hot : Color.FromArgb(96, 104, 140);
            int gh = v.Windows ? 0 : slim ? 9 : 14;
            p.Fill(gate, road - gh, 1, gh, gateColor);
            if (gh > 0) p.Fill(gate - 1, road - gh, 3, slim ? 1 : 2, gateColor);

            // light trail
            Color dead = Color.FromArgb(92, 60, 78);
            for (int x = x0; x <= car - 16; x++)
            {
                double fade = .5 + .5 * (x - x0) / Math.Max(1.0, car - 16 - x0);
                Color t = v.Muted ? dead : x >= gate - 16 && v.Level > Zero ? hot : main;
                p.Set(x, road - 3, Mix(ink, t, fade));
                p.Set(x, road - 2, Mix(ink, t, fade * .8));
                p.Set(x, road - 4, A((int)(150 * fade), t));
                if (!v.Muted && x > car - 34) p.Set(x, road - 3, Mix(t, Color.White, .5));
                p.Set(x, road + 1, A((int)(120 * fade), t));
            }
            if (!v.Muted)
                for (int i = 1; i < 14; i++) // headlight
                    for (int j = 0; j <= i / 5; j++) p.Set(car + i, road - 4 + j, Color.FromArgb(120 - i * 8, 230, 250, 255));
            int bob = c.Effects && !v.Muted && (int)(v.Time * 6) % 2 == 0 ? 1 : 0;
            if (v.Muted) bob = -1; // parked
            p.Sprite(car - 17, road - 7 - bob, HoverCar, new Dictionary<char, Color>
            {
                { 'b', Color.FromArgb(206, 212, 228) }, { 'B', Color.FromArgb(104, 110, 142) }, { 'c', v.Muted ? Color.FromArgb(40, 60, 80) : Color.FromArgb(70, 230, 236) },
                { 'r', v.Muted ? dead : hot }, { 'l', v.Muted ? Color.FromArgb(104, 110, 142) : Color.White }, { 'u', v.Muted ? Color.FromArgb(60, 62, 84) : main }
            });

            string text = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
            int tx = W - (slim ? 5 : 7) - Pixels.TextWidth(text), ty = slim ? 6 : 5;
            if (slim && reserve > 0) { p.Fill(L + 11, 0, W - L - 11, H, ink); p.Fill(L + 11, 0, 1, H, A(140, use)); }
            p.Text(tx + 1, ty + 1, text, v.Muted ? Color.FromArgb(90, 20, 44) : Mix(ink, hot, .7));
            p.Text(tx, ty, text, v.Muted ? hot : Color.FromArgb(255, 250, 235));
            if (!slim) p.Text(7, 5, Pixels.Fit(v.Name.ToUpperInvariant(), tx - 13), use);

            if (c.Effects && v.Kick > 0.5)
                for (int y = 2; y < H - 2; y++) { int r = Hash((int)(v.Time * 22), y / 2 + 90); if (r % 7 == 0) p.ShiftRow(y, r / 8 % 3 - 1); }

            // frame: bright brackets on the left and right, thin line between
            Color frame = Mix(ink, use, .45);
            p.Fill(0, 0, W, 1, frame); p.Fill(0, H - 1, W, 1, frame); p.Fill(0, 0, 1, H, use); p.Fill(W - 1, 0, 1, H, use);
            int br = slim ? 6 : 14;
            p.Fill(0, 0, br, 1, use); p.Fill(0, H - 1, br, 1, use); p.Fill(W - br, 0, br, 1, use); p.Fill(W - br, H - 1, br, 1, use);
            return p.ToBitmap(PixelStep(scale));
        }

        // ------------------------------------------------------------------ Farm seasons (farm pixel art)
        // The farm lies under snow; summer spreads over it up to the current volume, and above 0 dB autumn begins.
        // The same scene is drawn once per season, then put together column by column.
        static readonly string[] Cow = { "ww.......kk.", ".wwwkkwwwwkw", ".wkkkkwwwwww", ".wkkkwwwwwpp", ".wwwwwwkkw..", ".w.w..w.w...", ".k.k..k.k..." };
        static readonly string[] CowSlim = { "w......kk", ".wkkwwwkw", ".wkkwwwpp", ".wwwwkw..", ".k.k.k.k." };

        static Pixels FarmScene(int season, int w, int h, bool slim, View v, Config c)
        {
            // season: 0 winter, 1 summer, 2 autumn
            var p = new Pixels(w, h);
            bool night = v.Muted;
            Func<int, int, int, Color> C = delegate(int r, int g, int b) { Color q = Color.FromArgb(r, g, b); return night ? Night(q) : q; };
            Func<Color[], Color> S = delegate(Color[] q) { return q[season]; };
            int gy = h - (slim ? 4 : 7); // where the buildings stand
            double time = c.Effects ? v.Time : 0;
            Color line = C(74, 42, 36), snow = C(248, 251, 255), snowLo = C(204, 220, 238);

            Color skyA = S(new[] { C(176, 198, 222), C(108, 190, 240), C(250, 178, 128) }), skyB = S(new[] { C(214, 226, 238), C(182, 228, 244), C(255, 218, 160) });
            for (int y = 0; y < h; y++) p.Fill(0, y, w, 1, y < gy / 2 ? skyA : skyB);
            if (!slim)
            {
                p.Fill(w - 13, 2, 5, 3, night ? Color.FromArgb(230, 234, 244) : C(255, 240, 150)); p.Fill(w - 12, 1, 3, 5, night ? Color.FromArgb(230, 234, 244) : C(255, 240, 150));
                for (int i = 0; i < 10; i++) { int x = (34 + (int)(time * 2) + i) % w; p.Set(x, 3, snow); if (i > 1 && i < 7) p.Set(x, 2, snow); }
            }
            // hills and grass
            Color hillA = S(new[] { snowLo, C(120, 192, 112), C(206, 148, 70) }), hillB = S(new[] { C(228, 236, 246), C(92, 170, 84), C(178, 122, 56) });
            Color grass = S(new[] { snow, C(110, 190, 74), C(202, 166, 70) }), grassLo = S(new[] { snowLo, C(74, 152, 62), C(166, 126, 50) });
            for (int x = 0; x < w; x++)
            {
                int a = gy - (slim ? 4 : 8) - (int)Math.Round((slim ? 1 : 2) * Math.Sin(x * .06 + .6)), b = gy - (slim ? 2 : 4) - (int)Math.Round(1.4 * Math.Sin(x * .11 + 3));
                p.Fill(x, a, 1, gy - a, hillA); p.Fill(x, b, 1, gy - b, hillB);
                p.Fill(x, gy, 1, h - gy, grass);
                for (int y = gy; y < h; y++) if (Hash(x, y + 200) % 6 == 0) p.Set(x, y, grassLo);
            }

            Color roof = c.Tint == Tint.DesignDefault ? C(196, 78, 58) : night ? Night(Main(c, Color.White)) : Mix(Main(c, Color.White), Color.FromArgb(90, 40, 40), .2);
            Color roofLo = Mix(roof, line, .35), wall = C(250, 232, 196), wallLo = C(220, 190, 146), glow = night ? Color.FromArgb(255, 214, 96) : C(124, 196, 224);
            Action<int, int, int, Color> bar = delegate(int x, int y, int n, Color q) { p.Fill(x, y, n, 1, q); };

            // farmhouse
            int hw = slim ? 15 : 22, hh = slim ? 4 : 8, rh = slim ? 4 : 7, hx = slim ? 3 : 5;
            p.Fill(hx - 1, gy - hh, hw + 2, hh, line); p.Fill(hx, gy - hh, hw, hh, wall);
            for (int y = gy - hh + 2; y < gy; y += 3) bar(hx, y, hw, wallLo);
            p.Fill(hx + hw - 5, gy - hh - rh - (slim ? 0 : 1), 3, 4, line); p.Fill(hx + hw - 4, gy - hh - rh, 1, 3, C(176, 120, 104)); // chimney
            for (int i = 0; i < rh; i++)
            {
                int inset = rh - 1 - i, y = gy - hh - rh + i;
                bar(hx - 2 + inset, y, hw + 4 - 2 * inset, line);
                bar(hx - 1 + inset, y, hw + 2 - 2 * inset, season == 0 && i < rh - (slim ? 1 : 2) ? snow : i % 2 == 0 ? roof : roofLo);
            }
            int door = hx + hw / 2 - 1;
            p.Fill(door, gy - (slim ? 3 : 5), 3, slim ? 3 : 5, C(134, 80, 48));
            foreach (int wx in new[] { hx + 2, hx + hw - (slim ? 4 : 5) })
            {
                p.Fill(wx, gy - hh + (slim ? 1 : 2), slim ? 2 : 3, slim ? 2 : 3, glow);
                if (!slim) p.Set(wx + 1, gy - hh + 3, line);
            }
            if (c.Effects && gy - hh - rh > 2)
                for (int i = 0; i < 4; i++) // smoke
                {
                    double t = (time * .7 + i * .25) % 1;
                    p.Fill(hx + hw - 4 + (int)(t * 6), gy - hh - rh - 1 - (int)(t * 6), t > .5 ? 2 : 1, 1, Color.FromArgb((int)(210 * (1 - t)), 255, 255, 255));
                }

            // fruit trees
            foreach (int tx0 in slim ? new[] { 23, 86 } : new[] { 32, 103 })
            {
                int r = slim ? 7 : 10, th = slim ? 6 : 9, ty = gy - th - (slim ? 2 : 4);
                Color trunk = C(116, 74, 48), leaf = S(new[] { C(168, 190, 214), C(66, 158, 66), C(230, 126, 40) }), leafLo = S(new[] { C(136, 160, 190), C(40, 116, 58), C(190, 82, 38) });
                p.Fill(tx0 + r / 2 - 1, gy - (slim ? 2 : 4), 2, slim ? 2 : 4, trunk);
                p.Fill(tx0 + 1, ty, r - 2, th, leaf); p.Fill(tx0, ty + 1, r, th - 2, leaf);
                p.Fill(tx0 + 1, ty + th - 2, r - 2, 2, leafLo); p.Fill(tx0 + r - 2, ty + 2, 2, th - 4, leafLo);
                if (season == 0) { p.Fill(tx0 + 1, ty, r - 2, slim ? 2 : 3, snow); p.Fill(tx0, ty + 1, r, 1, snow); }
                for (int i = 0; i < 5; i++)
                {
                    int fx = tx0 + 1 + Hash(i, tx0) % (r - 2), fy = ty + 1 + Hash(i, tx0 + 9) % (th - 3);
                    if (season == 0) { if (i < 3) p.Set(fx, fy, snow); } else p.Set(fx, fy, season == 1 ? C(236, 58, 58) : C(255, 200, 70));
                }
            }

            // red barn with silo
            int bx = slim ? 34 : 47, bw = slim ? 15 : 19, bh = slim ? 5 : 8, br = slim ? 3 : 6;
            Color red = C(200, 58, 48), redLo = C(158, 40, 42), white = C(255, 246, 230);
            if (!slim)
            {
                p.Fill(bx + bw + 1, gy - 14, 7, 14, line); p.Fill(bx + bw + 2, gy - 13, 5, 13, C(196, 200, 206)); p.Fill(bx + bw + 5, gy - 13, 2, 13, C(154, 160, 174));
                p.Fill(bx + bw + 2, gy - 16, 5, 3, line); p.Fill(bx + bw + 3, gy - 15, 3, 2, season == 0 ? snow : roof);
            }
            p.Fill(bx - 1, gy - bh, bw + 2, bh, line); p.Fill(bx, gy - bh, bw, bh, red);
            for (int x = bx + 2; x < bx + bw; x += 3) p.Fill(x, gy - bh, 1, bh, redLo);
            for (int i = 0; i < br; i++)
            {
                int inset = i < br / 2 ? (br - i) * 2 - br / 2 : (br - 1 - i) / 2, y = gy - bh - br + i;
                bar(bx - 2 + inset, y, bw + 4 - 2 * inset, line);
                bar(bx - 1 + inset, y, bw + 2 - 2 * inset, i < br - 1 && season == 0 ? snow : i == br - 1 ? white : red);
            }
            int dw = slim ? 5 : 7, dh = slim ? 4 : 6, dx = bx + bw / 2 - dw / 2;
            p.Fill(dx, gy - dh, dw, dh, white); p.Fill(dx + 1, gy - dh + 1, dw - 2, dh - 1, redLo);
            for (int i = 0; i < dh - 1; i++) { p.Set(dx + 1 + i * (dw - 3) / Math.Max(1, dh - 2), gy - dh + 1 + i, white); p.Set(dx + dw - 2 - i * (dw - 3) / Math.Max(1, dh - 2), gy - dh + 1 + i, white); }

            // windmill, turning
            int mx = slim ? 57 : 83, mh = slim ? 7 : 14;
            Color wood = C(226, 206, 176), woodLo = C(158, 126, 98);
            for (int y = 0; y < mh; y++) { int half = 1 + y * (slim ? 1 : 2) / mh; p.Fill(mx - half - 1, gy - mh + y, half * 2 + 3, 1, line); p.Fill(mx - half, gy - mh + y, half * 2 + 1, 1, y % 4 == 3 ? woodLo : wood); }
            double ang = time * 1.4 + .4; int blade = slim ? 4 : 8, hy = gy - mh;
            for (int k = 0; k < 4; k++)
                for (double d = 1; d <= blade; d += .5)
                {
                    double q = ang + k * Math.PI / 2; int px = mx + (int)Math.Round(Math.Cos(q) * d), py = hy + (int)Math.Round(Math.Sin(q) * d);
                    p.Set(px, py, white);
                    if (!slim && d > 3) p.Set(mx + (int)Math.Round(Math.Cos(q) * d - Math.Sin(q)), hy + (int)Math.Round(Math.Sin(q) * d + Math.Cos(q)), woodLo);
                }
            p.Set(mx, hy, line);

            // cow, hay bale, fence in front
            var hide = new Dictionary<char, Color> { { 'w', C(255, 252, 244) }, { 'k', C(70, 48, 48) }, { 'p', C(240, 164, 160) } };
            string[] cow = slim ? CowSlim : Cow;
            int graze = c.Effects && v.Kick > .4 && !night ? 1 : 0;
            p.Sprite(slim ? 67 : 88, gy + (slim ? 1 : 2) - cow.Length - graze, cow, hide);
            Color hay = season == 0 ? snow : C(242, 198, 88), hayLo = C(190, 140, 54);
            int by = slim ? 3 : 5, sx = slim ? 78 : 113;
            p.Fill(sx, gy + 1 - by, by + 1, by, hayLo); p.Fill(sx, gy + 1 - by, by, by - 1, hay); p.Set(sx + by / 2, gy + 1 - by / 2 - 1, hayLo);
            if (!slim)
            {
                Color rail = C(206, 160, 108), railLo = C(150, 106, 72);
                for (int x = 0; x < w; x++)
                {
                    if (x >= hx + hw / 2 - 5 && x < hx + hw / 2 + 5) { p.Fill(x, gy, 1, h - gy, season == 0 ? snowLo : C(222, 184, 126)); continue; } // path to the door
                    p.Set(x, h - 3, rail); p.Set(x, h - 2, railLo);
                    if (x % 9 == 2) { p.Fill(x, h - 5, 2, 5, rail); p.Fill(x + 1, h - 4, 1, 4, railLo); if (season == 0) p.Fill(x, h - 5, 2, 1, snow); }
                }
                if (season > 0)
                    for (int i = 0; i < 16; i++) { int fx = Hash(i, 301) % w; if (fx % 9 > 3) p.Set(fx, gy + 1 + i % 2, season == 1 ? i % 2 == 0 ? C(255, 240, 120) : C(250, 150, 190) : C(214, 90, 40)); }
            }
            if (season == 0 && c.Effects)
                for (int i = 0; i < (slim ? 14 : 34); i++) // falling snow
                    p.Set((Hash(i, 311) + (int)(2 * Math.Sin(v.Time + i))) % w, (Hash(i, 312) + (int)(v.Time * (5 + i % 4))) % h, Color.FromArgb(230, 255, 255, 255));
            return p;
        }

        static Bitmap Farmhouse(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            int reserve = slim ? SlimTextWidth(c) : 0, sw = slim ? 96 : 122, sx = slim ? 3 : 5, sh = slim ? 15 : 29, top = slim ? 3 : 17;
            int W = sw + sx * 2 + (reserve > 0 ? reserve + 7 : 0), H = slim ? 21 : 50;
            Color outline = Color.FromArgb(40, 34, 28), paint = Color.FromArgb(78, 116, 74), paintHi = Color.FromArgb(118, 160, 100), paintLo = Color.FromArgb(54, 84, 58),
                paper = Color.FromArgb(252, 236, 200), paperLo = Color.FromArgb(228, 200, 150), ink = v.Muted ? Color.FromArgb(190, 50, 40) : Color.FromArgb(66, 52, 36);
            var p = new Pixels(W, H);

            // green painted wood
            p.Fill(0, 0, W, H, outline); p.Fill(1, 1, W - 2, H - 2, paint);
            p.Fill(1, 1, W - 2, 1, paintHi); p.Fill(1, H - 2, W - 2, 1, paintLo);
            for (int i = 0; i < W / 6; i++) p.Fill(3 + Hash(i, 331) % (W - 12), 2 + Hash(i, 332) % (H - 4), 3 + Hash(i, 333) % 4, 1, Hash(i, 334) % 2 == 0 ? paintLo : paintHi);
            foreach (int x in new[] { 0, W - 1 }) foreach (int y in new[] { 0, H - 1 }) p.Clear(x, y);

            string text = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
            int tw = Pixels.TextWidth(text);
            if (!slim)
            {
                p.Fill(4, 3, W - 8, 12, outline); p.Fill(5, 4, W - 10, 10, paper); p.Fill(5, 13, W - 10, 1, paperLo);
                p.Text(W - 8 - tw, 5, text, ink);
                p.Text(8, 5, Pixels.Fit(v.Name.ToUpperInvariant(), W - 24 - tw), Color.FromArgb(92, 132, 70));
            }
            else if (reserve > 0)
            {
                int px = sx + sw + 3, pw = W - px - 3;
                p.Fill(px - 1, 2, pw + 2, 17, outline); p.Fill(px, 3, pw, 15, paper); p.Fill(px, 17, pw, 1, paperLo);
                p.Text(px + pw - 2 - tw, 7, text, ink);
            }

            p.Fill(sx - 1, top - 1, sw + 2, sh + 2, outline);
            var seasons = new Pixels[3];
            for (int i = 0; i < 3; i++) seasons[i] = FarmScene(i, sw, sh, slim, v, c);
            int edge = (int)Math.Round(v.Level * sw), zero = (int)Math.Round(Zero * sw);
            for (int x = 0; x < sw; x++)
                for (int y = 0; y < sh; y++) p.Set(sx + x, top + y, seasons[x >= edge ? 0 : x < zero ? 1 : 2].Get(x, y));
            if (edge > 0 && edge < sw) p.Fill(sx + edge, top, 1, sh, Color.FromArgb(v.Muted ? 90 : 190, 255, 255, 255));
            return p.ToBitmap(PixelStep(scale));
        }

        // ------------------------------------------------------------------ Neon tube
        // A glass tube that fills with light.
        static void Glow(Graphics g, string s, Font f, Color c, RectangleF r, StringFormat sf, int strength)
        {
            for (int i = 0; i < 8; i++)
            {
                RectangleF q = r;
                q.X += (float)Math.Cos(i * Math.PI / 4) * 1.8f; q.Y += (float)Math.Sin(i * Math.PI / 4) * 1.8f;
                DrawAt(g, s, f, A(strength, c), q, 0, sf);
            }
            DrawAt(g, s, f, Mix(c, Color.White, .82), r, 0, sf);
        }

        static Bitmap NeonTube(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            Color a = Main(c, Color.FromArgb(255, 60, 172)), z = c.Tint == Tint.DesignDefault ? Color.FromArgb(82, 132, 255) : Mix(a, Color.White, .35);
            Color warn = Color.FromArgb(255, 80, 80), off = Color.FromArgb(120, 116, 134);
            const float m = 6;
            // the gas flickers for a moment after a change
            double power = v.Muted ? 0 : c.Effects && v.Kick > .3 && Hash((int)(v.Time * 30), 7) % 3 == 0 ? .55 : 1;
            using (var font = new Font("Segoe UI", slim ? 13 : 17, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var near = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float tw = slim ? SlimVectorText(c, font) : 0, bar = slim ? 190 : 288;
                float W = slim ? 44 + bar + 18 + (tw > 0 ? tw : 0) : bar + 40, H = slim ? 30 : 68;
                Bitmap b = Make(W + 2 * m, H + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    using (var p = Round(m, m, W, H, slim ? 10 : 14))
                    {
                        using (var br = new SolidBrush(Color.FromArgb(236, 15, 12, 24))) g.FillPath(br, p);
                        using (var pen = new Pen(Color.FromArgb(40, 255, 255, 255), 1)) g.DrawPath(pen, p);
                    }
                    float x = m + (slim ? 44 : 20), cy = slim ? m + H / 2 : m + 48, t = slim ? 7 : 9, len = (float)(bar * v.Level);
                    // unlit glass and its metal ends
                    using (var p = Round(x, cy - t / 2, bar, t, t / 2))
                    {
                        using (var br = new SolidBrush(Color.FromArgb(34, 255, 255, 255))) g.FillPath(br, p);
                        using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1)) g.DrawPath(pen, p);
                    }
                    if (len > 1)
                    {
                        float w = Math.Max(t, len);
                        var span = new RectangleF(x - 14, cy - 20, bar + 28, 40);
                        if (power > 0)
                            for (int i = 6; i > 0; i--) // light spilling onto the panel
                                using (var br = new LinearGradientBrush(span, A((int)(22 * power), a), A((int)(22 * power), z), 0f))
                                using (var p = Round(x - i * 1.6f, cy - t / 2 - i * 1.6f, w + i * 3.2f, t + i * 3.2f, t / 2 + i * 1.6f)) g.FillPath(br, p);
                        using (var br = new LinearGradientBrush(span, v.Muted ? off : Mix(Color.FromArgb(40, 20, 50), a, power), v.Muted ? off : Mix(Color.FromArgb(40, 20, 50), z, power), 0f))
                        using (var p = Round(x, cy - t / 2, w, t, t / 2)) g.FillPath(br, p);
                        if (power > 0 && w > t)
                            using (var br = new SolidBrush(Color.FromArgb((int)(225 * power), 255, 255, 255)))
                            using (var p = Round(x + t * .4f, cy - t * .17f, w - t * .8f, t * .34f, t * .17f)) g.FillPath(br, p);
                    }
                    using (var br = new SolidBrush(Color.FromArgb(150, 150, 168)))
                    {
                        g.FillRectangle(br, x - 5, cy - t / 2 - 1, 5, t + 2);
                        g.FillRectangle(br, x + bar, cy - t / 2 - 1, 5, t + 2);
                    }
                    if (!slim && !v.Windows) using (var br = new SolidBrush(Color.FromArgb(120, 255, 255, 255))) g.FillRectangle(br, x + (float)(bar * Zero), cy + t / 2 + 3, 1, 4);

                    Speaker(g, m + (slim ? 13 : 20), slim ? m + H / 2 - 8 : m + 12, 1, v.Muted ? warn : Mix(a, Color.White, .5), v.Level, v.Muted);
                    Color end = v.Muted ? warn : z;
                    string s = slim ? SlimText(v, c) : v.Muted ? "MUTED" : v.Text;
                    var rt = slim ? new RectangleF(x + bar + 5, m, W + m - 8 - x - bar - 5, H + 1) : new RectangleF(m + 90, m + 7, W - 106, 26);
                    if (s.Length > 0) Glow(g, s, font, end, rt, far, (int)(34 * (v.Muted ? 1 : power)));
                    if (!slim)
                        using (var br = new SolidBrush(Mix(a, Color.White, .45)))
                            g.DrawString(v.Name, small, br, new RectangleF(m + 44, m + 8, Math.Max(20, W - 66 - g.MeasureString(s, font).Width), 25), near);
                }
                return b;
            }
        }

        // ------------------------------------------------------------------ Clay
        // Warm paper, a serif number and one terracotta brush stroke.
        static readonly string SerifFont = PickFont("Cambria", "Palatino Linotype", "Georgia", "Times New Roman");

        static float StrokeY(float x) { return (float)(Math.Sin(x * .05) * 1.3 + Math.Sin(x * .127 + 1) * .6); }

        static void Brush(Graphics g, float x, float y, float from, float to, float half, Color c)
        {
            if (to - from < 1) return;
            var up = new List<PointF>(); var down = new List<PointF>();
            for (float d = from; ; d = Math.Min(to, d + 3))
            {
                // thickness varies like a loaded brush and tapers in at the start
                float t = half * (float)(1 + .22 * Math.Sin(d * .083 + 2) + .1 * Math.Sin(d * .31)) * Math.Min(1, .45f + d / 22f);
                up.Add(new PointF(x + d, y + StrokeY(d) - t)); down.Add(new PointF(x + d, y + StrokeY(d) + t));
                if (d >= to) break;
            }
            down.Reverse(); up.AddRange(down);
            using (var p = new GraphicsPath())
            using (var b = new SolidBrush(c)) { p.AddPolygon(up.ToArray()); g.FillPath(b, p); }
        }

        static Bitmap Clay(View v, Config c, float scale)
        {
            bool slim = c.Simplistic;
            Color paper = Color.FromArgb(250, 246, 238), rim = Color.FromArgb(224, 214, 198), ink = Color.FromArgb(56, 50, 45), soft = Color.FromArgb(138, 126, 114);
            Color clay = Main(c, Color.FromArgb(206, 112, 82)), deep = Mix(clay, Color.FromArgb(96, 30, 24), .5);
            const float m = 9;
            using (var font = new Font(SerifFont, slim ? 16 : 25, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 13, GraphicsUnit.Pixel))
            using (var far = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var near = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float tw = slim ? SlimVectorText(c, font) : 0, bar = slim ? 170 : 288;
                float W = slim ? 44 + bar + 16 + (tw > 0 ? tw + 4 : 0) : bar + 44, H = slim ? 34 : 76;
                Bitmap b = Make(W + 2 * m, H + 2 * m, scale);
                using (Graphics g = Begin(b, scale))
                {
                    for (int i = 6; i > 0; i--)
                        using (var p = Round(m - i, m - i + 2, W + 2 * i, H + 2 * i - 1, 16 + i)) using (var br = new SolidBrush(Color.FromArgb(9, 60, 36, 20))) g.FillPath(br, p);
                    using (var p = Round(m, m, W, H, slim ? 15 : 18))
                    {
                        using (var br = new SolidBrush(paper)) g.FillPath(br, p);
                        using (var pen = new Pen(rim, 1)) g.DrawPath(pen, p);
                    }
                    Speaker(g, m + (slim ? 15 : 22), slim ? m + H / 2 - 8 : m + 18, 1, v.Muted ? soft : ink, v.Level, v.Muted);

                    float x = m + (slim ? 44 : 22), y = slim ? m + H / 2 : m + 56, half = slim ? 2.6f : 3.4f;
                    float len = (float)(bar * v.Level), zero = (float)(bar * Zero);
                    Brush(g, x, y, 0, bar, 1.1f, rim);
                    Brush(g, x, y, 0, Math.Min(len, zero), half, v.Muted ? Color.FromArgb(190, 178, 164) : clay);
                    if (len > zero) Brush(g, x, y, zero, len, half, v.Muted ? Color.FromArgb(190, 178, 164) : deep);
                    // round tip that breathes calmly and swells when the volume moves
                    float r = half + 2.4f + (c.Effects && !v.Muted ? (float)(.5 * Math.Sin(v.Time * 4) + 1.6 * v.Kick) : 0);
                    float ty = y + StrokeY(len);
                    using (var br = new SolidBrush(paper)) g.FillEllipse(br, x + len - r - 1.5f, ty - r - 1.5f, 2 * r + 3, 2 * r + 3);
                    using (var br = new SolidBrush(v.Muted ? soft : len > zero ? deep : clay)) g.FillEllipse(br, x + len - r, ty - r, 2 * r, 2 * r);

                    string s = slim ? SlimText(v, c) : v.Muted ? "Muted" : v.Text;
                    DrawAt(g, s, font, v.Muted ? soft : ink, slim ? new RectangleF(x + bar + 4, m, W - 44 - bar - 10, H + 1) : new RectangleF(m + 80, m + 9, W - 98, 34), 0, far);
                    if (!slim)
                        using (var br = new SolidBrush(soft))
                            g.DrawString(v.Name, small, br, new RectangleF(m + 46, m + 14, Math.Max(20, W - 70 - g.MeasureString(s, font).Width), 25), near);
                }
                return b;
            }
        }
    }
}
