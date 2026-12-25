using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VoiceX
{
    /// <summary>
    /// The normal Windows volume of the default playback device, for use without Voicemeeter.
    /// Can also take over the volume keys: then Windows does not see them and shows no popup of its own.
    /// </summary>
    sealed class WindowsVolume : Source
    {
        // ---- the parts of the Windows Core Audio API that are needed ----
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int context, IntPtr param, [MarshalAs(UnmanagedType.IUnknown)] out object o);
            [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out int count);
            [PreserveSig] int GetAt(int i, out PropKey key);
            [PreserveSig] int GetValue(ref PropKey key, out PropValue value);
        }
        [StructLayout(LayoutKind.Sequential)] struct PropKey { public Guid Set; public int Id; }
        [StructLayout(LayoutKind.Sequential)] struct PropValue { public short Type, R1, R2, R3; public IntPtr A, B; }
        [DllImport("ole32")] static extern int PropVariantClear(ref PropValue v);

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr n);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
            [PreserveSig] int GetChannelCount(out int n);
            [PreserveSig] int SetMasterVolumeLevel(float db, IntPtr context);
            [PreserveSig] int SetMasterVolumeLevelScalar(float level, IntPtr context);
            [PreserveSig] int GetMasterVolumeLevel(out float db);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(int ch, float db, IntPtr context);
            [PreserveSig] int SetChannelVolumeLevelScalar(int ch, float level, IntPtr context);
            [PreserveSig] int GetChannelVolumeLevel(int ch, out float db);
            [PreserveSig] int GetChannelVolumeLevelScalar(int ch, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        /// <summary>Hidden window that receives the volume keys.</summary>
        sealed class Keys : NativeWindow
        {
            [DllImport("user32")] static extern bool RegisterHotKey(IntPtr h, int id, int mod, int vk);
            [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr h, int id);
            public const int Mute = 0xAD, Down = 0xAE, Up = 0xAF;
            public Action<int> Pressed;
            public bool Active, Failed;

            public void Set(bool on)
            {
                if (on == Active) return;
                if (Handle == IntPtr.Zero) CreateHandle(new CreateParams());
                Failed = false;
                for (int k = Mute; k <= Up; k++)
                {
                    if (!on) UnregisterHotKey(Handle, k);
                    else if (!RegisterHotKey(Handle, k, 0, k)) Failed = true;
                }
                Active = on;
            }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x312 && Pressed != null) Pressed(m.WParam.ToInt32());
                base.WndProc(ref m);
            }
        }

        const float Step = 0.02f; // the same step as Windows

        readonly Fader fader = new Fader { Id = "Windows", Name = "Speakers", Windows = true };
        readonly Keys keys = new Keys();
        IMMDeviceEnumerator devices;
        IAudioEndpointVolume volume;
        string deviceId = "";
        DateTime nextDeviceCheck;

        public WindowsVolume()
        {
            Faders.Add(fader);
            keys.Pressed = OnKey;
        }

        public bool TakeKeys { get { return keys.Active; } set { keys.Set(value && Online); } }

        public override string Status
        {
            get
            {
                if (!Online) return "No playback device found";
                return "Showing the Windows volume" + (keys.Active && keys.Failed ? " (another app already uses the volume keys)" : "");
            }
        }

        public override bool Load()
        {
            try { devices = (IMMDeviceEnumerator)new MMDeviceEnumerator(); }
            catch (COMException) { Error = "The Windows audio system is not available."; return false; }
            Poll();
            return true;
        }

        public override void Poll()
        {
            if (devices == null) return;
            if (DateTime.UtcNow >= nextDeviceCheck)
            {
                nextDeviceCheck = DateTime.UtcNow.AddSeconds(1);
                CheckDevice();
            }
            Read(false);
        }

        // Follows the default device, for example when headphones are plugged in.
        void CheckDevice()
        {
            IMMDevice d;
            string id = "";
            if (devices.GetDefaultAudioEndpoint(0, 1, out d) == 0 && d != null) d.GetId(out id);
            if (id == deviceId && (volume != null || id == "")) { Free(d); return; }
            Free(volume);
            volume = null;
            deviceId = id ?? "";
            if (deviceId != "")
            {
                object o;
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                if (d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0) volume = (IAudioEndpointVolume)o;
                fader.Name = NameOf(d);
            }
            Free(d);
            float level, db; bool mute;
            Online = volume != null && Get(out level, out db, out mute) && Store(level, db, mute);
            RaiseStatus(); // a new device is no volume change: no popup
        }

        static string NameOf(IMMDevice d)
        {
            IPropertyStore s;
            if (d.OpenPropertyStore(0, out s) != 0) return "Speakers";
            var key = new PropKey { Set = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 2 }; // "Speakers", "Headphones"
            PropValue v;
            string name = null;
            if (s.GetValue(ref key, out v) == 0)
            {
                if (v.Type == 31) name = Marshal.PtrToStringUni(v.A);
                PropVariantClear(ref v);
            }
            Free(s);
            return string.IsNullOrEmpty(name) ? "Speakers" : name;
        }

        static void Free(object o) { if (o != null) Marshal.ReleaseComObject(o); }

        bool Get(out float level, out float db, out bool mute)
        {
            db = 0; mute = false;
            return volume.GetMasterVolumeLevelScalar(out level) == 0 && volume.GetMasterVolumeLevel(out db) == 0 && volume.GetMute(out mute) == 0;
        }
        bool Store(float level, float db, bool mute) { fader.SetWindows(level, db, mute); return true; }

        void Read(bool always)
        {
            if (volume == null) return;
            float level, db; bool mute;
            if (!Get(out level, out db, out mute)) { deviceId = "?"; nextDeviceCheck = DateTime.MinValue; return; } // unplugged
            bool changed = Math.Abs(level - fader.Scalar) > 0.002 || mute != fader.Muted;
            if (!changed && !always) return;
            Store(level, db, mute);
            RaiseChanged(fader);
        }

        void OnKey(int key)
        {
            if (volume == null) return;
            float level, db; bool mute;
            if (!Get(out level, out db, out mute)) return;
            if (key == Keys.Mute) volume.SetMute(!mute, IntPtr.Zero);
            else
            {
                float to = (float)Math.Round(level / Step) * Step + (key == Keys.Up ? Step : -Step);
                volume.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(1, to)), IntPtr.Zero);
                if (mute && key == Keys.Up) volume.SetMute(false, IntPtr.Zero);
            }
            Read(true); // show the popup even at 0% or 100%
        }

        public override void Dispose()
        {
            keys.Set(false);
            if (keys.Handle != IntPtr.Zero) keys.DestroyHandle();
            Free(volume);
            volume = null;
        }
    }
}
