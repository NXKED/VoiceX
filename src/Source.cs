using System;
using System.Collections.Generic;

namespace VoiceX
{
    sealed class Fader
    {
        public string Id;        // "Bus0", "Strip3", "Windows"
        public string Parameter; // Voicemeeter only: "Bus[0]", "Strip[3]"
        public string Name;      // "A1", "Virtual 1", "Speakers", ...
        public double Gain;      // position on the bar, -60 .. +12
        public bool Muted;

        // Windows volume: 0..1 and the real decibels of the device
        public bool Windows;
        public double Scalar, Db;

        public void SetWindows(double scalar, double db, bool muted)
        {
            Windows = true;
            Scalar = scalar;
            Db = db;
            Muted = muted;
            Gain = -60 + 72 * scalar; // full Windows volume fills the whole bar
        }
    }

    /// <summary>Something whose volume can be shown.</summary>
    abstract class Source : IDisposable
    {
        public string Error = "";
        public bool Online { get; protected set; }
        public List<Fader> Faders = new List<Fader>();
        /// <summary>A volume was changed or (un)muted by the user.</summary>
        public event Action<Fader> Changed;
        /// <summary>The source came, went, or switched to something else.</summary>
        public event Action StatusChanged;

        public abstract bool Load();
        public abstract void Poll();
        public abstract string Status { get; }
        public virtual void Dispose() { }

        protected void RaiseChanged(Fader f) { if (Changed != null) Changed(f); }
        protected void RaiseStatus() { if (StatusChanged != null) StatusChanged(); }

        public Fader Find(string id)
        {
            foreach (Fader f in Faders) if (f.Id == id) return f;
            return Faders.Count > 0 ? Faders[0] : null;
        }
    }
}
