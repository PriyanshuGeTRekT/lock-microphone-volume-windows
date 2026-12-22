using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace MicLock
{
    internal enum MuteLock { Off = 0, KeepUnmuted = 1, KeepMuted = 2 }

    /// <summary>What the user wants for one microphone (an endpoint ID survives unplugging and reboots).</summary>
    internal sealed class LockSpec
    {
        public string Id, Name;
        public bool LockLevel;
        public float Level;
        public MuteLock Mute;

        public bool Active => LockLevel || Mute != MuteLock.Off;
        public LockSpec Clone() => (LockSpec)MemberwiseClone();
    }

    /// <summary>One time MicLock put a microphone back (possibly several identical ones merged).</summary>
    internal sealed class Intervention
    {
        public DateTime Time;
        public string DeviceId, DeviceName;
        public bool IsMute;
        public float From, To;
        public bool MutedFrom, MutedTo;
        /// <summary>Best guess at who did it (may be empty).</summary>
        public string Culprit = "";
        public string Foreground = "";
        public string MicUsers = "";
        public double RestoreMs;
        /// <summary>callback | check | reconnect | startup | test</summary>
        public string Source = "callback";
        public bool Failed;
        public int Count = 1;
        /// <summary>Set when merged events started from different levels.</summary>
        public bool FromVaries;
    }

    /// <summary>
    /// The lock. Runs on its own MTA thread with its own Core Audio objects. For every locked microphone it
    /// registers an IAudioEndpointVolumeCallback; Windows calls it the moment *anything* changes that endpoint's
    /// level or mute, and the engine writes the locked value straight back. MicLock's own writes carry a private
    /// event-context GUID, so they are recognised and never fought. A slow safety check (every 2 s) covers the
    /// rare cases where a notification can't arrive (audio service restart, driver reload).
    /// </summary>
    internal sealed class LockEngine : IDisposable
    {
        public static Guid OwnContext = new Guid("6d1c10c4-0000-4000-8000-00000000106c");
        const float Tolerance = 0.004f;   // below half a percent counts as "the same"
        const int CheckMs = 2000;

        readonly BlockingCollection<Action> queue = new BlockingCollection<Action>();
        readonly Thread thread;
        readonly Dictionary<string, Watch> watches = new Dictionary<string, Watch>(StringComparer.OrdinalIgnoreCase);
        readonly int ownPid = Process.GetCurrentProcess().Id;
        IMMDeviceEnumerator en;
        DeviceSink sink;
        volatile Dictionary<string, LockSpec> specs = new Dictionary<string, LockSpec>(StringComparer.OrdinalIgnoreCase);
        volatile bool paused;
        bool started;

        /// <summary>Raised on the engine thread after a microphone was put back.</summary>
        public event Action<Intervention> Intervened;
        /// <summary>Raised when a capture device appears, disappears or changes state.</summary>
        public event Action DevicesChanged;
        /// <summary>Raised from the Core Audio callback thread whenever a watched mic's level/mute changes.</summary>
        public event Action<string> LevelChanged;

        public LockEngine()
        {
            thread = new Thread(Loop) { IsBackground = true, Name = "MicLock engine" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        // ---- public, thread-safe API -------------------------------------------------------------

        /// <summary>Replaces the set of locks. Levels that already differ are corrected right away (not logged).</summary>
        public void SetSpecs(IEnumerable<LockSpec> list, string source = "user")
        {
            var d = new Dictionary<string, LockSpec>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in list) if (s.Active) d[s.Id] = s.Clone();
            specs = d;
            Post(() => { Sync(); foreach (var w in watches.Values.ToList()) Enforce(w, source, source != "user", null, 0); });
        }

        public bool Paused
        {
            get => paused;
            set
            {
                paused = value;
                if (!value) Post(() => { foreach (var w in watches.Values.ToList()) Enforce(w, "resume", false, null, 0); });
            }
        }

        public bool IsWatching(string id) { lock (watches) return watches.ContainsKey(id); }

        void Post(Action a) { try { queue.Add(a); } catch (InvalidOperationException) { } }

        // ---- engine thread -------------------------------------------------------------------------

        void Loop()
        {
            try
            {
                en = CoreAudio.NewEnumerator();
                sink = new DeviceSink(this);
                en.RegisterEndpointNotificationCallback(sink);
                started = true;
            }
            catch { }

            var sw = Stopwatch.StartNew();
            while (!queue.IsCompleted)
            {
                Action a = null;
                try { queue.TryTake(out a, CheckMs); }
                catch (ObjectDisposedException) { break; }
                catch (InvalidOperationException) { break; }
                if (a != null) { try { a(); } catch { } }
                if (sw.ElapsedMilliseconds >= CheckMs)
                {
                    sw.Restart();
                    try { SafetyCheck(); } catch { }
                }
            }

            foreach (var w in watches.Values.ToList()) Detach(w);
            if (en != null)
            {
                if (sink != null) try { en.UnregisterEndpointNotificationCallback(sink); } catch { }
                try { Marshal.ReleaseComObject(en); } catch { }
            }
        }

        /// <summary>Attaches callbacks to locked mics that are present, detaches everything else.</summary>
        void Sync()
        {
            if (!started) return;
            var want = specs;
            foreach (var w in watches.Values.ToList())
                if (!want.ContainsKey(w.Id) || !w.Alive()) Detach(w);
            foreach (var s in want.Values)
            {
                if (watches.ContainsKey(s.Id)) continue;
                Attach(s.Id);
            }
        }

        Watch Attach(string id)
        {
            IMMDevice dev = null;
            try
            {
                if (en.GetDevice(id, out dev) != 0 || dev == null) return null;
                if (dev.GetState(out uint st) != 0 || st != CoreAudio.DEVICE_STATE_ACTIVE) return null;
                var vol = CoreAudio.ActivateVolume(dev);
                if (vol == null) return null;
                var w = new Watch(this, id, vol);
                if (vol.RegisterControlChangeNotify(w) != 0) { Marshal.ReleaseComObject(vol); return null; }
                w.Name = CoreAudio.ReadName(dev) ?? id;
                lock (watches) watches[id] = w;
                return w;
            }
            catch { return null; }
            finally { if (dev != null) Marshal.ReleaseComObject(dev); }
        }

        void Detach(Watch w)
        {
            lock (watches) watches.Remove(w.Id);
            try { w.Vol.UnregisterControlChangeNotify(w); } catch { }
            try { Marshal.ReleaseComObject(w.Vol); } catch { }
        }

        void SafetyCheck()
        {
            if (!started) return;
            // Re-attach anything that went away (audio service restart, device re-enumerated) and verify values.
            var want = specs;
            foreach (var s in want.Values)
            {
                bool had = watches.TryGetValue(s.Id, out var w);
                if (had && !w.Alive()) { Detach(w); had = false; }
                if (!had)
                {
                    w = Attach(s.Id);
                    if (w != null) Enforce(w, "reconnect", true, null, 0);
                    continue;
                }
                if (!paused) Enforce(w, "check", true, null, 0);
            }
        }

        /// <summary>Called on a Core Audio thread for every change to a watched endpoint.</summary>
        void OnNotify(Watch w, Guid ctx, float level, bool muted)
        {
            try { LevelChanged?.Invoke(w.Id); } catch { }
            if (ctx == OwnContext || paused) return;
            if (!specs.TryGetValue(w.Id, out var s)) return;
            bool bad = (s.LockLevel && Differs(level, s, w)) || (s.Mute != MuteLock.Off && muted != (s.Mute == MuteLock.KeepMuted));
            if (!bad) return;
            // Grab the foreground window *now*, while the culprit is most likely still in front.
            IntPtr fg = Native.GetForegroundWindow();
            long t0 = Stopwatch.GetTimestamp();
            var hint = new Observed { Level = level, Muted = muted, Foreground = fg, Test = ctx == MicReader.TestContext, UiChange = ctx == MicReader.UiContext };
            Post(() => Enforce(w, hint.Test ? "test" : "callback", true, hint, t0));
        }

        sealed class Observed { public float Level; public bool Muted; public IntPtr Foreground; public bool Test, UiChange; }

        static bool Differs(float level, LockSpec s, Watch w) =>
            Math.Abs(level - s.Level) > Tolerance && !(w.AchievedFor == s.Level && Math.Abs(level - w.Achieved) <= Tolerance);

        /// <summary>Puts the locked values back if needed. Runs on the engine thread.</summary>
        void Enforce(Watch w, string source, bool log, Observed hint, long t0)
        {
            if (paused || !specs.TryGetValue(w.Id, out var s)) return;
            if (!watches.ContainsKey(w.Id)) return;
            if (t0 == 0) t0 = Stopwatch.GetTimestamp();
            float cur; bool curMuted;
            try
            {
                if (w.Vol.GetMasterVolumeLevelScalar(out cur) != 0 || w.Vol.GetMute(out curMuted) != 0) return;
            }
            catch { return; }

            bool levelBad = s.LockLevel && Differs(cur, s, w);
            bool wantMuted = s.Mute == MuteLock.KeepMuted;
            bool muteBad = s.Mute != MuteLock.Off && curMuted != wantMuted;
            if (!levelBad && !muteBad) return;

            var g = OwnContext;
            bool ok = true;
            try
            {
                if (levelBad)
                {
                    ok &= w.Vol.SetMasterVolumeLevelScalar(s.Level, ref g) == 0;
                    // Some drivers only have coarse steps: remember what the hardware actually took.
                    if (w.Vol.GetMasterVolumeLevelScalar(out float got) == 0) { w.Achieved = got; w.AchievedFor = s.Level; }
                }
                if (muteBad) ok &= w.Vol.SetMute(wantMuted, ref g) == 0;
            }
            catch { ok = false; }
            double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            if (!log) return;

            var iv = new Intervention
            {
                Time = DateTime.Now,
                DeviceId = w.Id,
                DeviceName = w.Name,
                IsMute = !levelBad && muteBad,
                From = hint?.Level ?? cur,
                To = s.Level,
                MutedFrom = hint?.Muted ?? curMuted,
                MutedTo = muteBad ? wantMuted : curMuted,
                RestoreMs = ms,
                Source = source,
                Failed = !ok,
            };
            if (iv.IsMute) iv.From = iv.To = cur;
            try { Blame(iv, w.Id, hint); } catch { }
            try { Intervened?.Invoke(iv); } catch { }
        }

        /// <summary>
        /// Windows does not report which process changed an endpoint's level, so this is a labelled guess:
        /// the foreground app at that moment, and the apps that had the mic open.
        /// </summary>
        void Blame(Intervention iv, string id, Observed hint)
        {
            if (hint != null && hint.Test) { iv.Culprit = "MicLock test button"; iv.Foreground = "MicLock"; return; }
            var users = CoreAudio.ActiveCapturePids(en, id).Where(p => p != ownPid).Select(AppNames.FromPid)
                                 .Where(n => !string.IsNullOrEmpty(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            iv.MicUsers = string.Join(", ", users);
            bool volumeUi = false;
            if (hint == null)
            {
                // Found by the safety check / on reconnect: we did not see the moment it happened.
                if (iv.Source == "reconnect") iv.Culprit = "";
                else if (users.Count == 1) iv.Culprit = users[0];
                return;
            }
            string fg = AppNames.PidOfWindow(hint.Foreground) == ownPid ? null : AppNames.FromWindow(hint.Foreground, out volumeUi);
            iv.Foreground = fg ?? "";
            if (fg != null && (volumeUi || users.Contains(fg, StringComparer.OrdinalIgnoreCase))) iv.Culprit = fg;
            else if (users.Count == 1) iv.Culprit = users[0];
            else if (users.Count > 1) iv.Culprit = string.Join(" or ", users.Take(2));
            else iv.Culprit = "";   // only "in front", which proves nothing: don't accuse it
        }

        public void Dispose()
        {
            queue.CompleteAdding();
            thread.Join(2000);
        }

        // ---- COM callbacks -------------------------------------------------------------------------

        [ComVisible(true)]
        sealed class Watch : IAudioEndpointVolumeCallback
        {
            readonly LockEngine owner;
            public readonly string Id;
            public readonly IAudioEndpointVolume Vol;
            public string Name;
            public float Achieved = -1, AchievedFor = -1;

            public Watch(LockEngine o, string id, IAudioEndpointVolume v) { owner = o; Id = id; Vol = v; }

            public bool Alive()
            {
                try { return Vol.GetMute(out _) == 0; } catch { return false; }
            }

            // AUDIO_VOLUME_NOTIFICATION_DATA { GUID guidEventContext; BOOL bMuted; float fMasterVolume; UINT nChannels; float afChannelVolumes[1]; }
            public int OnNotify(IntPtr p)
            {
                try
                {
                    if (p == IntPtr.Zero) return 0;
                    var ctx = (Guid)Marshal.PtrToStructure(p, typeof(Guid));
                    bool muted = Marshal.ReadInt32(p, 16) != 0;
                    float level = BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(p, 20)), 0);
                    owner.OnNotify(this, ctx, level, muted);
                }
                catch { }
                return 0;
            }
        }

        [ComVisible(true)]
        sealed class DeviceSink : IMMNotificationClient
        {
            readonly LockEngine owner;
            public DeviceSink(LockEngine o) { owner = o; }
            void Changed()
            {
                owner.Post(() => { owner.Sync(); foreach (var w in owner.watches.Values.ToList()) owner.Enforce(w, "reconnect", true, null, 0); });
                try { owner.DevicesChanged?.Invoke(); } catch { }
            }
            public void OnDeviceStateChanged(string deviceId, uint newState) => Changed();
            public void OnDeviceAdded(string deviceId) => Changed();
            public void OnDeviceRemoved(string deviceId) => Changed();
            public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string id) { if (flow == EDataFlow.Capture) try { owner.DevicesChanged?.Invoke(); } catch { } }
            public void OnPropertyValueChanged(string deviceId, PropertyKey key) { }
        }
    }
}
