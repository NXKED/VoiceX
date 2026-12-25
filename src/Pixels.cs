using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace VoiceX
{
    /// <summary>A tiny low-resolution canvas. Drawn 1:1, then enlarged in whole steps so pixels stay sharp.</summary>
    sealed class Pixels
    {
        public readonly int W, H;
        readonly int[] p;
        public Pixels(int w, int h) { W = w; H = h; p = new int[w * h]; }

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            if (c.A == 255) { p[y * W + x] = c.ToArgb(); return; }
            Color o = Color.FromArgb(p[y * W + x]);
            if (o.A == 0) { p[y * W + x] = c.ToArgb(); return; }
            double a = c.A / 255.0;
            p[y * W + x] = Color.FromArgb(o.A, (int)(o.R + (c.R - o.R) * a), (int)(o.G + (c.G - o.G) * a),
                (int)(o.B + (c.B - o.B) * a)).ToArgb();
        }
        public void Clear(int x, int y) { if (x >= 0 && y >= 0 && x < W && y < H) p[y * W + x] = 0; }
        public Color Get(int x, int y) { return Color.FromArgb(p[y * W + x]); }
        public void Fill(int x, int y, int w, int h, Color c)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, c);
        }
        public void Sprite(int x, int y, string[] rows, Color c)
        {
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++) if (rows[j][i] == '#') Set(x + i, y + j, c);
        }
        /// <summary>Sprite with several colours: each letter is looked up in the palette, '.' is empty.</summary>
        public void Sprite(int x, int y, string[] rows, Dictionary<char, Color> palette)
        {
            Color c;
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++) if (palette.TryGetValue(rows[j][i], out c)) Set(x + i, y + j, c);
        }
        public void ShiftRow(int y, int dx)
        {
            var r = new int[W];
            for (int x = 0; x < W; x++) { int s = x - dx; r[x] = s >= 0 && s < W ? p[y * W + s] : 0; }
            Array.Copy(r, 0, p, y * W, W);
        }

        public Bitmap ToBitmap(int k)
        {
            var bmp = new Bitmap(W * k, H * k, PixelFormat.Format32bppPArgb);
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, W * k, H * k), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            var row = new int[W * k];
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int v = p[y * W + x];
                    int a = (v >> 24) & 255;
                    if (a < 255)
                        v = (a << 24) | ((((v >> 16) & 255) * a / 255) << 16) | ((((v >> 8) & 255) * a / 255) << 8) | ((v & 255) * a / 255);
                    for (int i = 0; i < k; i++) row[x * k + i] = v;
                }
                for (int j = 0; j < k; j++) Marshal.Copy(row, 0, d.Scan0 + (y * k + j) * d.Stride, row.Length);
            }
            bmp.UnlockBits(d);
            return bmp;
        }

        // ---- 5x7 pixel font, one byte per column, lowest bit = top row ----
        static readonly Dictionary<char, byte[]> Font = MakeFont();
        static Dictionary<char, byte[]> MakeFont()
        {
            const string src =
                "0:3E51493E|1:427F40|2:62514946|3:2241493E|4:0F08087F|5:4F494931|6:3E494932|7:01710907|8:36494936|9:2649493E|" +
                "A:7E11117E|B:7F494936|C:3E414122|D:7F41413E|E:7F494941|F:7F090901|G:3E41497A|H:7F08087F|I:417F41|J:2040413F|" +
                "K:7F081463|L:7F404040|M:7F020C027F|N:7F0608307F|O:3E41413E|P:7F090906|Q:3E41615E|R:7F091966|S:46494931|T:01017F0101|" +
                "U:3F40403F|V:1F2040201F|W:3F4038403F|X:6314081463|Y:0708700807|Z:61594D43|d:3844447F|" +
                "-:080808|+:08083E0808|.:60|%:6313086463|/:601C03|_:40404040|#:147F147F14|&:3649562050|(:3E41|):413E|::24";
            var f = new Dictionary<char, byte[]>();
            foreach (string g in src.Split('|'))
            {
                string hex = g.Substring(2);
                var b = new byte[hex.Length / 2];
                for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                f[g[0]] = b;
            }
            f['0'] = new byte[] { 0x3E, 0x41, 0x41, 0x3E };
            f['3'] = new byte[] { 0x22, 0x49, 0x49, 0x36 };
            f[' '] = new byte[2];
            return f;
        }
        static byte[] Glyph(char c)
        {
            byte[] g;
            if (Font.TryGetValue(c, out g) || Font.TryGetValue(char.ToUpperInvariant(c), out g)) return g;
            switch (char.ToUpperInvariant(c))
            {
                case 'Ä': return Font['A'];
                case 'Ö': return Font['O'];
                case 'Ü': return Font['U'];
                default: return Font[' '];
            }
        }
        public static int TextWidth(string s)
        {
            int w = 0;
            foreach (char c in s) w += Glyph(c).Length + 1;
            return Math.Max(0, w - 1);
        }
        public static string Fit(string s, int max)
        {
            while (s.Length > 0 && TextWidth(s) > max) s = s.Substring(0, s.Length - 1);
            return s;
        }
        public void Text(int x, int y, string s, Color c)
        {
            foreach (char ch in s)
            {
                byte[] g = Glyph(ch);
                for (int i = 0; i < g.Length; i++)
                    for (int j = 0; j < 7; j++) if ((g[i] >> j & 1) != 0) Set(x + i, y + j, c);
                x += g.Length + 1;
            }
        }
        /// <summary>Same font with freely scaled squares, for the tray icon.</summary>
        public static void TextScaled(Graphics g, Brush b, float x, float y, float s, string text)
        {
            foreach (char ch in text)
            {
                byte[] gl = ch == '-' ? new byte[] { 8, 8 } : Glyph(ch);
                for (int i = 0; i < gl.Length; i++)
                    for (int j = 0; j < 7; j++) if ((gl[i] >> j & 1) != 0) g.FillRectangle(b, x + i * s, y + j * s, s, s);
                x += (gl.Length + 1) * s;
            }
        }
        public static int TrayWidth(string s)
        {
            int w = TextWidth(s);
            return s.StartsWith("-") ? w - 1 : w;
        }
    }
}
