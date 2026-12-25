using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace VoiceX
{
    enum Design { Windows11, PixelArt, Cyberpunk, CyberPixel, CozyFarm, StreetHud, Notch, Pill, NeonHighway, Farmhouse, NeonTube, Clay }
    enum Unit { Decibel, Percent, PercentLoudness, PercentFader, DecibelAndPercent, Steps, Hidden }
    enum SourceKind { Automatic, Voicemeeter, Windows }
    enum TrayStyle { Tile, Equalizer, Ring, Number }
    enum Place { BottomCenter, BottomLeft, BottomRight, TopCenter, TopLeft, TopRight }
    enum Tint { DesignDefault, Lime, Cyan, Magenta, Amber, WindowsAccent, Custom }

    /// <summary>All settings. Stored as plain text in %APPDATA%\VoiceX\settings.ini.</summary>
    sealed class Config
    {
        public Design Design = Design.CyberPixel;
        public Unit Unit = Unit.Decibel;
        public SourceKind Source = SourceKind.Automatic; // Voicemeeter if it is installed, otherwise Windows
        public bool TakeKeys = true;           // Windows volume: handle the volume keys, so that Windows shows no popup
        public bool IsNew;                     // no settings file yet
        public Place Place = Place.BottomCenter;
        public Place PillPlace = Place.TopCenter; // the floating pill remembers its own position
        public Tint Tint = Tint.DesignDefault;
        public int CustomColor = 0x7CFF2E;
        public string Fader = "Bus0";          // "Bus0" = A1, "Strip3" = first virtual input of Banana
        public bool OtherFaders = false;       // also pop up when a different fader moves
        public bool FollowMouse = false;       // show on the screen with the mouse
        public bool HideWhenMixerActive = true;
        public bool Effects = true;
        public TrayStyle TrayStyle = TrayStyle.Tile;
        public bool Simplistic = false;        // slim bar without fader name and decoration
        public int SizePercent = 100;
        public int DurationMs = 1600;
        public int OpacityPercent = 100;
        public int EdgeDistance = 24;

        /// <summary>Position of the design that is in use.</summary>
        public Place ActivePlace
        {
            get { return Design == Design.Notch ? Place.TopCenter : Design == Design.Pill ? PillPlace : Place; }
            set { if (Design == Design.Pill) PillPlace = value; else if (Design != Design.Notch) Place = value; }
        }

        static string FilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "VoiceX", "settings.ini");
            }
        }

        public static Config Load()
        {
            var c = new Config();
            try
            {
                string file = FilePath;
                // the app was called VolBit before: take its settings over once
                string old = file.Replace(@"\VoiceX\", @"\VolBit\");
                bool moved = !File.Exists(file) && File.Exists(old);
                if (moved) file = old;
                if (!File.Exists(file)) { c.IsNew = true; return c; }
                var v = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(file))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) v[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
                if (moved && v.ContainsKey("Design") && v["Design"] == "CozyChicks") v["Design"] = "Farmhouse";
                c.Design = GetEnum(v, "Design", c.Design);
                c.Unit = GetEnum(v, "Unit", c.Unit);
                c.Place = GetEnum(v, "Place", c.Place);
                c.Source = GetEnum(v, "Source", c.Source);
                c.TakeKeys = GetBool(v, "TakeKeys", c.TakeKeys);
                c.PillPlace = GetEnum(v, "PillPlace", c.PillPlace);
                c.Tint = GetEnum(v, "Tint", c.Tint);
                c.CustomColor = GetInt(v, "CustomColor", c.CustomColor, 0, 0xFFFFFF);
                if (v.ContainsKey("Fader")) c.Fader = v["Fader"];
                c.OtherFaders = GetBool(v, "OtherFaders", c.OtherFaders);
                c.FollowMouse = GetBool(v, "FollowMouse", c.FollowMouse);
                c.HideWhenMixerActive = GetBool(v, "HideWhenMixerActive", c.HideWhenMixerActive);
                c.Effects = GetBool(v, "Effects", c.Effects);
                c.Simplistic = GetBool(v, "Simplistic", c.Simplistic);
                // older versions only had "number on/off"
                if (!GetBool(v, "TrayNumber", true)) c.TrayStyle = TrayStyle.Equalizer;
                c.TrayStyle = GetEnum(v, "TrayStyle", c.TrayStyle);
                c.SizePercent = GetInt(v, "SizePercent", c.SizePercent, 70, 220);
                c.DurationMs = GetInt(v, "DurationMs", c.DurationMs, 500, 6000);
                c.OpacityPercent = GetInt(v, "OpacityPercent", c.OpacityPercent, 40, 100);
                c.EdgeDistance = GetInt(v, "EdgeDistance", c.EdgeDistance, 0, 300);
                if (moved) c.Save();
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[]
                {
                    "Source=" + Source, "TakeKeys=" + TakeKeys, "Design=" + Design, "Unit=" + Unit, "Place=" + Place, "PillPlace=" + PillPlace, "Tint=" + Tint,
                    "CustomColor=" + CustomColor, "Fader=" + Fader,
                    "OtherFaders=" + OtherFaders, "FollowMouse=" + FollowMouse,
                    "HideWhenMixerActive=" + HideWhenMixerActive, "Effects=" + Effects,
                    "Simplistic=" + Simplistic, "TrayStyle=" + TrayStyle, "SizePercent=" + SizePercent,
                    "DurationMs=" + DurationMs, "OpacityPercent=" + OpacityPercent,
                    "EdgeDistance=" + EdgeDistance
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static T GetEnum<T>(Dictionary<string, string> v, string key, T fallback) where T : struct
        {
            string s; T r;
            if (v.TryGetValue(key, out s) && Enum.TryParse(s, true, out r) && Enum.IsDefined(typeof(T), r)) return r;
            return fallback;
        }

        static int GetInt(Dictionary<string, string> v, string key, int fallback, int min, int max)
        {
            string s; int r;
            if (v.TryGetValue(key, out s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out r))
                return Math.Max(min, Math.Min(max, r));
            return fallback;
        }

        static bool GetBool(Dictionary<string, string> v, string key, bool fallback)
        {
            string s; bool r;
            return v.TryGetValue(key, out s) && bool.TryParse(s, out r) ? r : fallback;
        }
    }

    /// <summary>Turns the fader value (-60 to +12 dB) into the text the user chose.</summary>
    static class VolumeText
    {
        static string N(double d, string f) { return d.ToString(f, CultureInfo.InvariantCulture); }

        public static int Percent(double db) { return (int)Math.Round((db + 60) / 60 * 100); }
        // Rule of thumb: 10 dB less sounds half as loud. The very bottom counts as silence.
        public static int Loudness(double db) { return db <= -59.9 ? 0 : (int)Math.Round(100 * Math.Pow(2, db / 10)); }
        public static int FaderPercent(double db) { return (int)Math.Round((db + 60) / 72 * 100); }

        static string Db(double db)
        {
            double r = Math.Round(db, 1);
            return (r > 0 ? "+" : "") + N(r == 0 ? 0 : r, "0.0") + " dB";
        }

        /// <summary>Windows has one percent value; decibels are those of the device.</summary>
        public static string Format(Fader f, Unit u)
        {
            if (!f.Windows) return Format(f.Gain, u);
            string percent = (int)Math.Round(f.Scalar * 100) + "%";
            switch (u)
            {
                case Unit.Decibel: return Db(f.Db);
                case Unit.DecibelAndPercent: return Db(f.Db) + "  " + percent;
                case Unit.Steps: return (int)Math.Round(f.Scalar * 20) + "/20";
                case Unit.Hidden: return "";
                default: return percent;
            }
        }

        public static string Tray(Fader f, Unit u)
        {
            if (!f.Windows) return Tray(f.Gain, u);
            double n = u == Unit.Decibel || u == Unit.DecibelAndPercent ? f.Db : u == Unit.Steps ? f.Scalar * 20 : f.Scalar * 100;
            return ((int)Math.Round(n)).ToString();
        }

        public static string Format(double db, Unit u)
        {
            switch (u)
            {
                case Unit.Percent: return Percent(db) + "%";
                case Unit.PercentLoudness: return Loudness(db) + "%";
                case Unit.PercentFader: return FaderPercent(db) + "%";
                case Unit.DecibelAndPercent: return Db(db) + "  " + Percent(db) + "%";
                case Unit.Steps: return (int)Math.Round((db + 60) / 72 * 20) + "/20";
                case Unit.Hidden: return "";
                default: return Db(db);
            }
        }

        /// <summary>Short whole number for the tray icon.</summary>
        public static string Tray(double db, Unit u)
        {
            switch (u)
            {
                case Unit.Percent: return Percent(db).ToString();
                case Unit.PercentLoudness: return Loudness(db).ToString();
                case Unit.PercentFader: return FaderPercent(db).ToString();
                case Unit.Steps: return ((int)Math.Round((db + 60) / 72 * 20)).ToString();
                default: return ((int)Math.Round(db)).ToString();
            }
        }
    }

    static class WindowsLook
    {
        static int ReadDword(string key, string name, int fallback)
        {
            try
            {
                object o = Registry.GetValue(@"HKEY_CURRENT_USER\" + key, name, fallback);
                return o is int ? (int)o : fallback;
            }
            catch (Exception) { return fallback; }
        }

        const string Themes = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        public static bool LightTaskbar { get { return ReadDword(Themes, "SystemUsesLightTheme", 0) == 1; } }

        public static Color Accent
        {
            get
            {
                int abgr = ReadDword(@"Software\Microsoft\Windows\DWM", "AccentColor", unchecked((int)0xFFD47800));
                return Color.FromArgb(abgr & 255, (abgr >> 8) & 255, (abgr >> 16) & 255);
            }
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        /// <summary>Replaces the autostart entry of the old name, so that only one of the two starts.</summary>
        public static void MoveOldAutostart()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (k == null || k.GetValue("VolBit") == null) return;
                k.DeleteValue("VolBit", false);
            }
            Autostart = true;
        }

        public static bool Autostart
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("VoiceX") != null;
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) k.SetValue("VoiceX", "\"" + System.Windows.Forms.Application.ExecutablePath + "\"");
                    else k.DeleteValue("VoiceX", false);
                }
            }
        }
    }
}
