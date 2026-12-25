using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace VoiceX
{
    static class Program
    {
        [DllImport("user32")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            bool first;
            using (var again = new EventWaitHandle(false, EventResetMode.AutoReset, "VoiceX.OpenSettings", out first))
            {
                if (!first) { again.Set(); return; } // already running: just open its settings
                try { SetProcessDPIAware(); } catch (EntryPointNotFoundException) { }
                WindowsLook.MoveOldAutostart();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var app = new App(again)) Application.Run(app);
            }
        }
    }

    sealed class App : ApplicationContext
    {
        [DllImport("user32")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int max);

        readonly Config cfg = Config.Load();
        Source source;
        SourceKind loaded = SourceKind.Automatic; // which kind "source" is
        readonly Popup popup;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer { Interval = 30 };
        readonly EventWaitHandle openSettings;
        readonly Dictionary<string, double> last = new Dictionary<string, double>();
        SettingsForm settings;
        string trayState = "";
        Icon trayIcon;
        int slow;

        public App(EventWaitHandle openSettings)
        {
            this.openSettings = openSettings;
            popup = new Popup(cfg);
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.ContextMenuStrip.Opening += delegate { BuildMenu(); };
            BuildMenu();
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowNow(); };
            tray.MouseDoubleClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenSettings(); };

            UseSource();
            if (cfg.IsNew && loaded == SourceKind.Windows) cfg.Unit = Unit.Percent; // what Windows users expect
            UpdateTray();
            tray.Visible = true;
            if (source.Error.Length > 0) tray.ShowBalloonTip(8000, "VoiceX", source.Error, ToolTipIcon.Warning);
            poll.Tick += delegate { Tick(); };
            poll.Start();
        }

        // Connects to Voicemeeter or to the Windows volume, whichever the settings ask for.
        void UseSource()
        {
            SourceKind want = cfg.Source != SourceKind.Automatic ? cfg.Source : Voicemeeter.Installed ? SourceKind.Voicemeeter : SourceKind.Windows;
            if (want != loaded)
            {
                if (source != null) source.Dispose();
                loaded = want;
                last.Clear();
                source = want == SourceKind.Windows ? (Source)new WindowsVolume() : new Voicemeeter();
                Source mine = source;
                source.Changed += delegate(Fader f) { if (source == mine) OnChanged(f); };
                source.StatusChanged += delegate
                {
                    if (source != mine) return;
                    foreach (Fader f in source.Faders) last[f.Id] = f.Gain;
                    SetKeys();
                    UpdateTray();
                    if (settings != null) settings.ReloadFaders();
                };
                source.Load();
                if (settings != null) settings.UseSource(source);
            }
            SetKeys();
            if (settings != null) settings.ShowStatus();
        }

        void SetKeys()
        {
            var w = source as WindowsVolume;
            if (w != null) w.TakeKeys = cfg.TakeKeys;
        }

        void Tick()
        {
            source.Poll();
            if (++slow < 15) return; // twice a second
            slow = 0;
            if (openSettings.WaitOne(0)) OpenSettings();
            UpdateTray(); // also picks up a changed Windows theme
        }

        void OnChanged(Fader f)
        {
            double before;
            if (!last.TryGetValue(f.Id, out before)) before = f.Gain;
            last[f.Id] = f.Gain;
            Fader main = source.Find(cfg.Fader);
            if (main == f) UpdateTray();
            else if (!cfg.OtherFaders) return;
            if (!f.Windows && cfg.HideWhenMixerActive && MixerActive()) return;
            popup.ShowVolume(f, before);
        }

        static bool MixerActive()
        {
            var s = new StringBuilder(64);
            GetClassNameW(GetForegroundWindow(), s, 64);
            return s.ToString().StartsWith("VBCABLE0Voicemeeter", StringComparison.Ordinal);
        }

        void ShowNow()
        {
            Fader f = source.Find(cfg.Fader) ?? new Fader { Id = "Demo", Name = "A1", Gain = -12 };
            popup.ShowVolume(f, f.Gain);
        }

        void OpenSettings()
        {
            if (settings == null)
            {
                settings = new SettingsForm(cfg, source);
                settings.SettingsChanged += delegate { cfg.Save(); UseSource(); trayState = ""; UpdateTray(); };
                settings.TestRequested += ShowNow;
                settings.FormClosed += delegate { settings = null; };
                settings.Show();
            }
            if (settings.WindowState == FormWindowState.Minimized) settings.WindowState = FormWindowState.Normal;
            settings.Activate();
        }

        void BuildMenu()
        {
            ToolStripItemCollection m = tray.ContextMenuStrip.Items;
            m.Clear();
            var designs = new ToolStripMenuItem("Design");
            foreach (Design d in Enum.GetValues(typeof(Design)))
            {
                Design pick = d;
                designs.DropDownItems.Add(new ToolStripMenuItem(Names.Of(d), null, delegate { cfg.Design = pick; Applied(); ShowNow(); }) { Checked = cfg.Design == d });
            }
            var units = new ToolStripMenuItem("Show volume as");
            foreach (Unit u in Enum.GetValues(typeof(Unit)))
            {
                Unit pick = u;
                units.DropDownItems.Add(new ToolStripMenuItem(Names.Of(u), null, delegate { cfg.Unit = pick; Applied(); ShowNow(); }) { Checked = cfg.Unit == u });
            }
            m.Add("Settings...", null, delegate { OpenSettings(); });
            m.Add(designs);
            m.Add(units);
            m.Add(new ToolStripMenuItem("Simplistic", null, delegate { cfg.Simplistic = !cfg.Simplistic; Applied(); ShowNow(); }) { Checked = cfg.Simplistic });
            m.Add(new ToolStripSeparator());
            m.Add("Exit", null, delegate { ExitThread(); });
        }

        void Applied()
        {
            cfg.Save();
            trayState = "";
            UpdateTray();
            if (settings != null) settings.ReloadAll();
        }

        void UpdateTray()
        {
            Fader f = source.Online ? source.Find(cfg.Fader) : null;
            bool light = WindowsLook.LightTaskbar;
            string text = f == null ? "" : VolumeText.Tray(f, cfg.Unit);
            string state = text + "|" + (f == null ? "off" : f.Muted + "|" + f.Gain.ToString("0.0") + f.Name) + "|" + light + cfg.Tint + cfg.CustomColor + cfg.TrayStyle;
            if (state == trayState) return;
            trayState = state;

            Icon old = trayIcon;
            trayIcon = TrayArt.Draw(SystemInformation.SmallIconSize.Width, text, f, cfg, light);
            tray.Icon = trayIcon;
            if (old != null) { DestroyIcon(old.Handle); old.Dispose(); }
            string tip = f == null
                ? "VoiceX: " + source.Status
                : f.Name + ": " + (f.Muted ? "muted" : VolumeText.Format(f, cfg.Unit == Unit.Hidden ? Unit.Percent : cfg.Unit));
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
        }

        protected override void ExitThreadCore()
        {
            poll.Stop();
            tray.Visible = false;
            source.Dispose();
            base.ExitThreadCore();
        }
    }

    static class Names
    {
        public static string Of(Design d)
        {
            switch (d)
            {
                case Design.Windows11: return "Windows 11";
                case Design.PixelArt: return "Pixel art";
                case Design.Cyberpunk: return "Cyberpunk";
                case Design.CozyFarm: return "Cozy farm";
                case Design.Notch: return "Notch (top edge)";
                case Design.Pill: return "Notch 2 (floating pill)";
                case Design.NeonHighway: return "Neon highway";
                case Design.Farmhouse: return "Farm seasons";
                case Design.NeonTube: return "Neon";
                case Design.Clay: return "Clay";
                case Design.StreetHud: return "Cyberpunk street HUD";
                default: return "Cyberpunk + pixel art";
            }
        }
        public static string Of(Unit u)
        {
            switch (u)
            {
                case Unit.Decibel: return "Decibel (-12.5 dB)";
                case Unit.Percent: return "Percent (0 dB = 100%)";
                case Unit.PercentLoudness: return "Percent, as loud as it sounds";
                case Unit.PercentFader: return "Percent of the whole fader";
                case Unit.DecibelAndPercent: return "Decibel and percent";
                case Unit.Steps: return "Steps (13/20)";
                default: return "No number, bar only";
            }
        }
        public static string Of(TrayStyle t)
        {
            string[] n = { "Number on a color tile", "Equalizer", "Ring", "Plain number" };
            return n[(int)t];
        }
        public static string Of(SourceKind s)
        {
            string[] n = { "Automatic", "Voicemeeter", "Windows volume" };
            return n[(int)s];
        }
        public static string Of(Place p)
        {
            string[] n = { "Bottom center", "Bottom left", "Bottom right", "Top center", "Top left", "Top right" };
            return n[(int)p];
        }
        public static string Of(Tint t)
        {
            string[] n = { "Design default", "Lime", "Cyan", "Magenta", "Amber", "Windows accent color", "My own color..." };
            return n[(int)t];
        }
    }
}
