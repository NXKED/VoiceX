using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VoiceX
{
    /// <summary>Settings window. Every change applies and saves at once.</summary>
    sealed class SettingsForm : Form
    {
        static readonly Color Back = Color.FromArgb(24, 22, 34), Panel = Color.FromArgb(40, 37, 56), Fore = Color.FromArgb(236, 234, 244),
            Soft = Color.FromArgb(165, 160, 185), Mark = Color.FromArgb(0, 214, 235);

        readonly Config cfg;
        Source vm;
        readonly float s; // display scaling
        readonly List<Card> cards = new List<Card>();
        readonly Timer animate = new Timer { Interval = 60 };
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly ToolTip tips = new ToolTip();
        ComboBox from, fader, unit, tint, place, icon;
        CheckBox others, mouse, hide, effects, autostart, simple, keys;
        TrackBar size, time, opacity, edge;
        Label sizeText, timeText, opacityText, edgeText, status;
        bool loading;

        public event Action SettingsChanged;
        public event Action TestRequested;

        sealed class Card : Control
        {
            public Design Design;
            public Card() { DoubleBuffered = true; SetStyle(ControlStyles.Selectable, true); TabStop = true; }
        }

        public SettingsForm(Config config, Source source)
        {
            cfg = config;
            vm = source;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) s = g.DpiX / 96f;
            Text = "VoiceX settings";
            Font = new Font("Segoe UI", 14 * s, GraphicsUnit.Pixel);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Back;
            ForeColor = Fore;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            ClientSize = new Size(P(1210), P(650));
            // small screens: scroll instead of cutting things off
            int room = Screen.PrimaryScreen.WorkingArea.Height - P(40);
            if (ClientSize.Height > room) { AutoScroll = true; ClientSize = new Size(P(1230), room); }

            int i = 0;
            foreach (Design d in Enum.GetValues(typeof(Design)))
            {
                var c = new Card { Design = d, Bounds = R(20 + i % 4 * 295, 16 + i / 4 * 110, 285, 104), Cursor = Cursors.Hand, AccessibleName = Names.Of(d) };
                c.Paint += PaintCard;
                c.Click += delegate(object o, EventArgs e) { Pick((Card)o); };
                c.KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) Pick((Card)o); };
                c.GotFocus += delegate(object o, EventArgs e) { ((Card)o).Invalidate(); };
                c.LostFocus += delegate(object o, EventArgs e) { ((Card)o).Invalidate(); };
                Controls.Add(c);
                cards.Add(c);
                i++;
            }

            const int L = 20, M = 635, T = 346;
            from = Combo("Volume of", L, T);
            fader = Combo("Fader to watch", L, T + 34);
            unit = Combo("Show volume as", L, T + 68);
            tint = Combo("Color", L, T + 102);
            place = Combo("Position", L, T + 136);
            size = Slider("Size", L, T + 172, 70, 220, 10, out sizeText);
            time = Slider("Stays for", L, T + 202, 500, 6000, 100, out timeText);

            opacity = Slider("Opacity", L, T + 232, 40, 100, 5, out opacityText);

            simple = Check("Simplistic: slim bar, no name or decoration", M, T);
            effects = Check("Animated effects", M, T + 28);
            mouse = Check("Show on the screen with the mouse", M, T + 56);
            autostart = Check("Start with Windows", M, T + 84);
            // only one of these two groups is visible, depending on the volume that is shown
            others = Check("Also show when other faders move", M, T + 112);
            hide = Check("Hide while the Voicemeeter window is active", M, T + 140);
            keys = Check("Replace the Windows volume popup", M, T + 112);
            icon = Combo("Taskbar icon", M, T + 184);
            edge = Slider("Edge distance", M, T + 232, 0, 300, 4, out edgeText);

            status = new Label { Bounds = R(L, 618, 700, 24), ForeColor = Soft, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
            Controls.Add(status);
            var test = new Button { Text = "Show popup", Bounds = R(1050, 606, 140, 36), FlatStyle = FlatStyle.Flat, BackColor = Mark, ForeColor = Color.FromArgb(10, 20, 28) };
            test.FlatAppearance.BorderSize = 0;
            test.Click += delegate { if (TestRequested != null) TestRequested(); };
            Controls.Add(test);

            foreach (SourceKind k in Enum.GetValues(typeof(SourceKind))) from.Items.Add(Names.Of(k));
            foreach (TrayStyle t in Enum.GetValues(typeof(TrayStyle))) icon.Items.Add(Names.Of(t));
            foreach (Unit u in Enum.GetValues(typeof(Unit))) unit.Items.Add(Names.Of(u));
            foreach (Tint t in Enum.GetValues(typeof(Tint))) tint.Items.Add(Names.Of(t));
            foreach (Place p in Enum.GetValues(typeof(Place))) place.Items.Add(Names.Of(p));
            tips.SetToolTip(unit, "In Voicemeeter, 0 dB is the normal full volume and the fader goes up to +12 dB.");
            tips.SetToolTip(from, "Automatic: Voicemeeter if it is installed, otherwise the Windows volume.");
            tips.SetToolTip(keys, "VoiceX handles the volume keys itself, so Windows does not show its own popup. Off: you see both.");
            ReloadAll();

            tint.SelectionChangeCommitted += delegate { if (tint.SelectedIndex == (int)Tint.Custom) PickColor(); };
            animate.Tick += delegate { if (WindowState != FormWindowState.Minimized) foreach (Card c in cards) c.Invalidate(); };
            animate.Start();
            ActiveControl = cards[(int)cfg.Design];
        }

        int P(int v) { return (int)Math.Round(v * s); }
        Rectangle R(int x, int y, int w, int h) { return new Rectangle(P(x), P(y), P(w), P(h)); }

        void Caption(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Bounds = R(x, y, 130, 28), TextAlign = ContentAlignment.MiddleLeft });
        }
        ComboBox Combo(string text, int x, int y)
        {
            Caption(text, x, y);
            var c = new ComboBox
            {
                Bounds = R(x + 135, y, 315, 28), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                BackColor = Panel, ForeColor = Fore, AccessibleName = text
            };
            c.SelectedIndexChanged += delegate { Apply(); };
            Controls.Add(c);
            return c;
        }
        CheckBox Check(string text, int x, int y)
        {
            var c = new CheckBox { Text = text, Bounds = R(x, y, 400, 26) };
            c.CheckedChanged += delegate { Apply(); };
            Controls.Add(c);
            return c;
        }
        TrackBar Slider(string text, int x, int y, int min, int max, int step, out Label value)
        {
            Caption(text, x, y);
            var t = new TrackBar { AutoSize = false, Bounds = R(x + 128, y, 260, 30), Minimum = min, Maximum = max, SmallChange = step, LargeChange = step * 3, TickStyle = TickStyle.None, AccessibleName = text };
            t.ValueChanged += delegate { Apply(); };
            Controls.Add(t);
            value = new Label { Bounds = R(x + 390, y, 60, 28), ForeColor = Soft, TextAlign = ContentAlignment.MiddleRight };
            Controls.Add(value);
            return t;
        }

        public void ReloadAll()
        {
            loading = true;
            from.SelectedIndex = (int)cfg.Source;
            keys.Checked = cfg.TakeKeys;
            unit.SelectedIndex = (int)cfg.Unit;
            tint.SelectedIndex = (int)cfg.Tint;
            place.SelectedIndex = (int)cfg.ActivePlace;
            others.Checked = cfg.OtherFaders;
            simple.Checked = cfg.Simplistic;
            icon.SelectedIndex = (int)cfg.TrayStyle;
            effects.Checked = cfg.Effects;
            mouse.Checked = cfg.FollowMouse;
            hide.Checked = cfg.HideWhenMixerActive;
            autostart.Checked = WindowsLook.Autostart;
            size.Value = cfg.SizePercent;
            time.Value = cfg.DurationMs;
            opacity.Value = cfg.OpacityPercent;
            edge.Value = cfg.EdgeDistance;
            loading = false;
            ReloadFaders();
            ShowValues();
        }

        public void ShowStatus() { status.Text = vm.Status; }

        public void UseSource(Source source)
        {
            vm = source;
            ReloadFaders();
        }

        public void ReloadFaders()
        {
            loading = true;
            fader.Items.Clear();
            foreach (Fader f in vm.Faders)
            {
                fader.Items.Add((f.Id.StartsWith("Strip") ? "Input: " : "Output: ") + f.Name);
                if (f.Id == cfg.Fader) fader.SelectedIndex = fader.Items.Count - 1;
            }
            if (fader.Items.Count == 0) fader.Items.Add("Output: A1");
            if (fader.SelectedIndex < 0) fader.SelectedIndex = 0;
            bool mixer = vm is Voicemeeter;
            fader.Enabled = vm.Online && mixer;
            others.Visible = hide.Visible = mixer;
            keys.Visible = !mixer;
            ShowStatus();
            loading = false;
        }

        void Apply()
        {
            if (loading) return;
            if (vm is Voicemeeter && vm.Online && fader.SelectedIndex >= 0 && fader.SelectedIndex < vm.Faders.Count) cfg.Fader = vm.Faders[fader.SelectedIndex].Id;
            cfg.Source = (SourceKind)from.SelectedIndex;
            cfg.TakeKeys = keys.Checked;
            cfg.Unit = (Unit)unit.SelectedIndex;
            cfg.Tint = (Tint)tint.SelectedIndex;
            cfg.ActivePlace = (Place)place.SelectedIndex;
            cfg.OtherFaders = others.Checked;
            cfg.Simplistic = simple.Checked;
            cfg.TrayStyle = (TrayStyle)icon.SelectedIndex;
            cfg.Effects = effects.Checked;
            cfg.FollowMouse = mouse.Checked;
            cfg.HideWhenMixerActive = hide.Checked;
            cfg.SizePercent = size.Value;
            cfg.DurationMs = time.Value;
            cfg.OpacityPercent = opacity.Value;
            cfg.EdgeDistance = edge.Value;
            if (WindowsLook.Autostart != autostart.Checked) WindowsLook.Autostart = autostart.Checked;
            ShowValues();
            if (SettingsChanged != null) SettingsChanged();
        }

        void ShowValues()
        {
            sizeText.Text = cfg.SizePercent + "%";
            timeText.Text = (cfg.DurationMs / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";
            opacityText.Text = cfg.OpacityPercent + "%";
            place.Enabled = edge.Enabled = cfg.Design != Design.Notch; // the notch always sits at the top
            edgeText.Text = cfg.EdgeDistance + " px";
            foreach (Card c in cards) c.Invalidate();
        }

        void Pick(Card c)
        {
            c.Focus();
            cfg.Design = c.Design;
            loading = true;
            place.SelectedIndex = (int)cfg.ActivePlace;
            loading = false;
            ShowValues();
            if (SettingsChanged != null) SettingsChanged();
        }

        void PickColor()
        {
            using (var d = new ColorDialog { Color = Color.FromArgb(255, Color.FromArgb(cfg.CustomColor)), FullOpen = true })
                if (d.ShowDialog(this) == DialogResult.OK) cfg.CustomColor = d.Color.ToArgb() & 0xFFFFFF;
            Apply();
        }

        // The cards are live previews, drawn by the same code as the real popup.
        void PaintCard(object sender, PaintEventArgs e)
        {
            var c = (Card)sender;
            Graphics g = e.Graphics;
            Rectangle r = c.ClientRectangle;
            using (var b = new LinearGradientBrush(new Rectangle(r.X, r.Y, r.Width + 1, r.Height + 1), Color.FromArgb(70, 66, 104), Color.FromArgb(38, 60, 78), 25f)) g.FillRectangle(b, r);
            double t = clock.Elapsed.TotalSeconds, beat = t % 4;
            double gain = -26 + 30 * Math.Sin(t * 0.7);
            var demo = new Fader { Name = "A1", Gain = gain };
            if (vm is WindowsVolume) demo.SetWindows((gain + 60) / 72, gain, false);
            var v = new View { Gain = gain, Name = demo.Name, Text = VolumeText.Format(demo, cfg.Unit), Windows = demo.Windows, Time = t, Open = 1, Kick = beat < 0.3 ? 1 - beat / 0.3 : 0 };
            Fader f = vm.Online ? vm.Find(cfg.Fader) : null;
            if (f != null) v.Name = f.Name;
            using (Bitmap b = Designs.Render(c.Design, v, cfg, Designs.IsPixel(c.Design) ? Math.Max(1, (int)(s * 2.7)) / 3f : s))
            {
                float k = Math.Min(1, Math.Min((r.Width - P(16)) / (float)b.Width, (r.Height - P(26)) / (float)b.Height));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float w = b.Width * k, h = b.Height * k;
                g.DrawImage(b, (int)((r.Width - w) / 2), c.Design == Design.Notch ? 0 : (int)((r.Height - P(22) - h) / 2), w, h);
            }
            bool on = cfg.Design == c.Design;
            using (var br = new SolidBrush(on ? Mark : Panel)) g.FillRectangle(br, 0, r.Height - P(22), r.Width, P(22));
            TextRenderer.DrawText(g, Names.Of(c.Design), Font, new Rectangle(0, r.Height - P(22), r.Width, P(22)), on ? Color.FromArgb(10, 20, 28) : Fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (on || c.Focused)
                using (var pen = new Pen(on ? Mark : Soft, P(on ? 3 : 1)) { Alignment = PenAlignment.Inset }) g.DrawRectangle(pen, 0, 0, r.Width - 1, r.Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            animate.Dispose();
            tips.Dispose();
            base.OnFormClosed(e);
        }
    }
}
