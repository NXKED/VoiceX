using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VoiceX
{
    /// <summary>The on-screen display: a click-through window that never takes the focus.</summary>
    sealed class Popup : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }
        [DllImport("user32", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT srcPos, int key, ref Blend blend, int flags);
        [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
        [DllImport("user32")] static extern bool ShowWindow(IntPtr h, int cmd);

        readonly Config cfg;
        readonly Timer timer = new Timer { Interval = 15 };
        readonly Stopwatch clock = Stopwatch.StartNew();
        double alpha, pop, popSpeed, shown, target, lastChange = -99, lastTick;
        bool muted, visible;
        Fader current;
        Rectangle area;

        public Popup(Config config)
        {
            cfg = config;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            timer.Tick += delegate { Step(); };
            CreateHandle();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x08000000; // layered, click-through, topmost, tool window, no focus
                return p;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        public void ShowVolume(Fader f, double previousGain)
        {
            double now = clock.Elapsed.TotalSeconds;
            if (!visible || current != f)
            {
                shown = previousGain;
                Screen s = cfg.FollowMouse ? Screen.FromPoint(Cursor.Position) : Screen.PrimaryScreen;
                area = s.WorkingArea;
            }
            current = f;
            target = f.Gain;
            muted = f.Muted;
            lastChange = now;
            if (!visible)
            {
                visible = true;
                lastTick = now;
                Step();
                ShowWindow(Handle, 8); // show without activating
                timer.Start();
            }
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); // back on top of other topmost windows
        }

        void Step()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(0.2, now - lastTick);
            lastTick = now;
            bool fadingOut = now - lastChange > cfg.DurationMs / 1000.0;
            double open = cfg.Design == Design.Notch ? 0.22 : 0.1; // the notch grows instead of fading in
            alpha = Math.Max(0, Math.Min(1, alpha + (fadingOut ? -dt / 0.25 : dt / open)));
            bool pill = cfg.Design == Design.Pill;
            if (pill) Spring(fadingOut ? 0 : 1, dt);
            if (fadingOut && (pill ? pop < 0.02 : alpha <= 0))
            {
                timer.Stop();
                visible = false;
                alpha = pop = popSpeed = 0;
                ShowWindow(Handle, 0);
                return;
            }
            shown += (target - shown) * (1 - Math.Exp(-dt * 28));
            if (Math.Abs(target - shown) < 0.05) shown = target;

            var v = new View
            {
                Gain = shown, Muted = muted, Name = current.Name, Text = VolumeText.Format(current, cfg.Unit), Windows = current.Windows,
                Time = now, Open = pill ? pop : alpha, Kick = Math.Max(0, 1 - (now - lastChange) / 0.3)
            };
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            using (Bitmap b = Designs.Render(cfg.Design, v, cfg, dpi * cfg.SizePercent / 100f))
                Present(b, dpi);
        }

        // A real spring, so a volume change during closing turns the movement around without a jump.
        void Spring(double goal, double dt)
        {
            double speed = goal > 0 ? 21 : 25, damping = goal > 0 ? 0.62 : 1; // bouncy open, calm close
            for (double left = dt; left > 0; left -= 0.004)
            {
                double h = Math.Min(0.004, left);
                popSpeed += ((goal - pop) * speed * speed - 2 * damping * speed * popSpeed) * h;
                pop += popSpeed * h;
            }
        }

        void Present(Bitmap b, float dpi)
        {
            bool notch = cfg.Design == Design.Notch, solid = notch || cfg.Design == Design.Pill, top = cfg.ActivePlace >= Place.TopCenter;
            int gap = (int)(cfg.EdgeDistance * dpi), slide = solid ? 0 : (int)((1 - alpha) * (1 - alpha) * 14 * dpi);
            int x, y = top ? area.Top + gap - slide : area.Bottom - b.Height - gap + slide;
            if (notch) y = area.Top;
            switch (cfg.ActivePlace)
            {
                case Place.BottomLeft: case Place.TopLeft: x = area.Left + gap; break;
                case Place.BottomRight: case Place.TopRight: x = area.Right - b.Width - gap; break;
                default: x = area.Left + (area.Width - b.Width) / 2; break;
            }
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, hb);
            try
            {
                PT pos = new PT(x, y), size = new PT(b.Width, b.Height), zero = new PT(0, 0);
                var bl = new Blend { Alpha = (byte)(255 * (solid ? 1 : alpha) * cfg.OpacityPercent / 100), Format = 1 };
                UpdateLayeredWindow(Handle, screen, ref pos, ref size, mem, ref zero, 0, ref bl, 2);
            }
            finally
            {
                SelectObject(mem, old);
                DeleteObject(hb);
                DeleteDC(mem);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }
}
