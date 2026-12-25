using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace VoiceX
{
    /// <summary>
    /// Read-only connection to Voicemeeter through its official Remote API DLL, which Voicemeeter
    /// itself installs. Nothing in Voicemeeter is ever changed from here.
    /// </summary>
    sealed class Voicemeeter : Source
    {
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryW(string path);
        [DllImport("kernel32", CharSet = CharSet.Ansi)]
        static extern IntPtr GetProcAddress(IntPtr module, string name);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnVoid();
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnType(out int type);
        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        delegate int FnFloat([MarshalAs(UnmanagedType.LPStr)] string name, out float value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int FnString([MarshalAs(UnmanagedType.LPStr)] string name, IntPtr buffer);

        FnVoid login, logout, dirty;
        FnType getType;
        FnFloat getFloat;
        FnString getString;
        bool loggedIn;
        DateTime settleUntil, nextLogin;

        public override string Status
        {
            get { return Online ? "Connected to Voicemeeter" : Error.Length > 0 ? Error : "Waiting for Voicemeeter to start..."; }
        }

        public static bool Installed
        {
            get { string dir = FindFolder(); return dir != null && File.Exists(Path.Combine(dir, DllName)); }
        }
        static string DllName { get { return IntPtr.Size == 8 ? "VoicemeeterRemote64.dll" : "VoicemeeterRemote.dll"; } }

        public override bool Load()
        {
            string dir = FindFolder();
            string file = DllName;
            if (dir == null || !File.Exists(Path.Combine(dir, file)))
            {
                Error = "Voicemeeter is not installed (its " + file + " was not found).";
                return false;
            }
            IntPtr m = LoadLibraryW(Path.Combine(dir, file));
            if (m == IntPtr.Zero)
            {
                Error = "Could not load " + file + " (Windows error " + Marshal.GetLastWin32Error() + ").";
                return false;
            }
            try
            {
                login = Get<FnVoid>(m, "VBVMR_Login");
                logout = Get<FnVoid>(m, "VBVMR_Logout");
                dirty = Get<FnVoid>(m, "VBVMR_IsParametersDirty");
                getType = Get<FnType>(m, "VBVMR_GetVoicemeeterType");
                getFloat = Get<FnFloat>(m, "VBVMR_GetParameterFloat");
                getString = Get<FnString>(m, "VBVMR_GetParameterStringW");
            }
            catch (EntryPointNotFoundException e)
            {
                Error = "This Voicemeeter version is too old: " + e.Message;
                login = null;
                return false;
            }
            return true;
        }

        static T Get<T>(IntPtr module, string name) where T : class
        {
            IntPtr p = GetProcAddress(module, name);
            if (p == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }

        // The lookup that the Voicemeeter SDK prescribes: the uninstall entry in the registry.
        static string FindFolder()
        {
            const string key = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\VB:Voicemeeter {17359A74-1236-5467}";
            foreach (RegistryView view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
            {
                try
                {
                    using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (var k = root.OpenSubKey(key))
                    {
                        string s = k == null ? null : k.GetValue("UninstallString") as string;
                        if (!string.IsNullOrEmpty(s)) return Path.GetDirectoryName(s.Trim().Trim('"'));
                    }
                }
                catch (Exception) { }
            }
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string guess = Path.Combine(pf, "VB", "Voicemeeter");
            return Directory.Exists(guess) ? guess : null;
        }

        /// <summary>Called about 30 times a second. Cheap: one call unless something changed.</summary>
        public override void Poll()
        {
            if (login == null) return;
            DateTime now = DateTime.UtcNow;
            if (!loggedIn || (!Online && now >= nextLogin))
            {
                if (now < nextLogin) return;
                nextLogin = now.AddSeconds(5);
                if (loggedIn) logout();
                loggedIn = login() >= 0; // 0 = connected, 1 = connected but Voicemeeter not running
                if (!loggedIn) return;
            }

            int d = dirty();
            if (d < 0) { SetOnline(false); return; }

            if (!Online)
            {
                int type;
                if (getType(out type) != 0) return;
                BuildFaders(type);
                settleUntil = now.AddSeconds(2); // values trickle in after connecting: no popups for those
                SetOnline(true);
            }
            bool settling = now < settleUntil;
            if (d == 0 && !settling) return;

            foreach (Fader f in Faders.ToArray())
            {
                float g, m;
                if (getFloat(f.Parameter + ".Gain", out g) != 0) continue;
                if (getFloat(f.Parameter + ".Mute", out m) != 0) m = 0;
                double gain = Math.Max(-60, Math.Min(12, g));
                bool muted = m > 0.5f;
                if (Math.Abs(gain - f.Gain) < 0.05 && muted == f.Muted) continue;
                f.Gain = gain;
                f.Muted = muted;
                if (settling) { RaiseStatus(); }
                else RaiseChanged(f);
            }
        }

        void SetOnline(bool on)
        {
            if (Online == on) return;
            Online = on;
            if (!on) nextLogin = DateTime.UtcNow.AddSeconds(5);
            RaiseStatus();
        }

        void BuildFaders(int type)
        {
            string[] strips, buses;
            if (type == 1)
            {
                strips = new[] { "Input 1", "Input 2", "Virtual 1" };
                buses = new[] { "A", "B" };
            }
            else if (type == 2)
            {
                strips = new[] { "Input 1", "Input 2", "Input 3", "Virtual 1", "Virtual 2" };
                buses = new[] { "A1", "A2", "A3", "B1", "B2" };
            }
            else
            {
                strips = new[] { "Input 1", "Input 2", "Input 3", "Input 4", "Input 5", "Virtual 1", "Virtual 2", "Virtual 3" };
                buses = new[] { "A1", "A2", "A3", "A4", "A5", "B1", "B2", "B3" };
            }
            Faders.Clear();
            for (int i = 0; i < buses.Length; i++) Faders.Add(Make("Bus", i, buses[i]));
            for (int i = 0; i < strips.Length; i++) Faders.Add(Make("Strip", i, strips[i]));
        }

        Fader Make(string kind, int i, string name)
        {
            var f = new Fader { Id = kind + i, Parameter = kind + "[" + i + "]", Name = name, Gain = 0 };
            IntPtr buf = Marshal.AllocHGlobal(2048);
            try
            {
                Marshal.WriteInt16(buf, 0);
                if (getString(f.Parameter + ".Label", buf) == 0)
                {
                    string label = (Marshal.PtrToStringUni(buf) ?? "").Trim();
                    if (label.Length > 0) f.Name = label;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return f;
        }

        public override void Dispose()
        {
            if (loggedIn) logout();
            loggedIn = false;
        }
    }
}
