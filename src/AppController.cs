using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace MicLock
{
    /// <summary>Owns settings, the lock engine, the activity log, the tray icon and all windows.</summary>
    internal sealed class AppController : ApplicationContext
    {
        public readonly Settings Settings;
        public readonly MicReader Reader;
        public readonly ActivityLog Log = new ActivityLog();
        public List<MicDevice> Mics = new List<MicDevice>();
        public string DefaultId, CommsId;
        public event Action StateChanged;

        readonly bool screenshotMode;
        readonly SynchronizationContext ui;
        readonly LockEngine engine;
        readonly System.Windows.Forms.Timer refreshDebounce, saveDebounce;
        readonly Dictionary<string, DateTime> lastToast = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        NotifyIcon tray;
        Icon iconOn, iconPaused;
        MainForm main;
        SettingsForm settingsForm;
        TrayMenuForm trayMenu;
        Toast toast;

        public AppController(bool screenshotMode, bool startHidden)
        {
            this.screenshotMode = screenshotMode;
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            Settings = Settings.Load();
            if (screenshotMode) Settings.ReadOnly = true;
            Log.WriteToFile = Settings.SaveLog && !screenshotMode;
            Log.Load();
            Reader = new MicReader();
            Refresh();
            if (screenshotMode) return;

            refreshDebounce = new System.Windows.Forms.Timer { Interval = 250 };
            refreshDebounce.Tick += (s, e) => { refreshDebounce.Stop(); Refresh(); };
            saveDebounce = new System.Windows.Forms.Timer { Interval = 400 };
            saveDebounce.Tick += (s, e) => { saveDebounce.Stop(); Settings.Save(); };

            engine = new LockEngine();
            engine.Intervened += iv => ui.Post(_ => OnIntervened(iv), null);
            engine.DevicesChanged += () => ui.Post(_ => { refreshDebounce.Stop(); refreshDebounce.Start(); }, null);
            engine.LevelChanged += id => ui.Post(_ => main?.LiveChanged(id), null);
            engine.Paused = Settings.Paused;
            engine.SetSpecs(Settings.Locks, "startup");

            iconOn = Theme.LoadIcon(SystemInformation.SmallIconSize.Width);
            iconPaused = Theme.GreyIcon(SystemInformation.SmallIconSize.Width);
            tray = new NotifyIcon { Icon = iconOn, Visible = true };
            tray.MouseUp += Tray_MouseUp;
            UpdateTray();
            if (!startHidden) ShowMain();
        }

        // ---- state ---------------------------------------------------------------------------------

        public void Refresh()
        {
            try
            {
                Mics = Reader.GetMics();
                DefaultId = Reader.GetDefaultId(ERole.Console);
                CommsId = Reader.GetDefaultId(ERole.Communications);
                // Keep saved names fresh (used while a locked mic is unplugged).
                foreach (var m in Mics) { var s = Settings.Get(m.Id); if (s != null && s.Name != m.Name) { s.Name = m.Name; QueueSave(); } }
            }
            catch { }
            UpdateTray();
            StateChanged?.Invoke();
        }

        public MicDevice Mic(string id) => Mics.FirstOrDefault(m => m.Id == id);

        /// <summary>Locked mics that aren't connected right now (the lock waits for them).</summary>
        public IEnumerable<LockSpec> MissingLocks => Settings.Locks.Where(l => l.Active && Mic(l.Id) == null);

        public IEnumerable<LockSpec> ActiveLocks => Settings.Locks.Where(l => l.Active);

        public bool Paused => Settings.Paused;

        void QueueSave()
        {
            if (saveDebounce == null) return;
            saveDebounce.Stop(); saveDebounce.Start();
        }

        void Apply(bool saveNow = true)
        {
            engine?.SetSpecs(Settings.Locks);
            if (saveNow) Settings.Save(); else QueueSave();
            UpdateTray();
            StateChanged?.Invoke();
        }

        // ---- actions -------------------------------------------------------------------------------

        public void SetLevelLock(MicDevice m, bool on)
        {
            var s = Settings.GetOrAdd(m);
            if (on && !s.LockLevel)
            {
                Reader.Read(m);
                s.Level = m.HasVolume ? m.Level : s.Level;   // lock exactly where it is now: nothing jumps
            }
            s.LockLevel = on;
            Cleanup();
            Apply();
        }

        public void SetLockLevel(MicDevice m, float level, bool final)
        {
            var s = Settings.GetOrAdd(m);
            s.Level = Math.Max(0, Math.Min(1, level));
            Apply(final);
        }

        public void CycleMute(MicDevice m)
        {
            var s = Settings.GetOrAdd(m);
            s.Mute = s.Mute == MuteLock.Off ? MuteLock.KeepUnmuted : s.Mute == MuteLock.KeepUnmuted ? MuteLock.KeepMuted : MuteLock.Off;
            Cleanup();
            Apply();
        }

        public void RemoveLock(LockSpec s)
        {
            Settings.Locks.Remove(s);
            Apply();
        }

        void Cleanup() => Settings.Locks.RemoveAll(l => !l.Active && Mic(l.Id) == null);

        public void SetPaused(bool p)
        {
            Settings.Paused = p;
            if (engine != null) engine.Paused = p;
            Settings.Save();
            UpdateTray();
            StateChanged?.Invoke();
        }

        /// <summary>Moves the level the way another app would, so you can watch it snap back.</summary>
        public void TestLock(MicDevice m)
        {
            var s = Settings.Get(m.Id);
            if (s == null || !s.LockLevel) return;
            if (Paused) { ShowToast(new ToastInfo { Caption = "LOCKS ARE PAUSED", Title = "Resume MicLock to test it", Glyph = Theme.GPause, Error = true }); return; }
            float to = s.Level >= 0.5f ? Math.Max(0, s.Level - 0.35f) : Math.Min(1, s.Level + 0.35f);
            Reader.SetLevel(m.Id, to, MicReader.TestContext);
        }

        /// <summary>Used by the window's slider when a mic is NOT locked: just sets its level.</summary>
        public void SetLiveLevel(MicDevice m, float level) => Reader.SetLevel(m.Id, level, MicReader.UiContext);

        void OnIntervened(Intervention raw)
        {
            var iv = Log.Add(raw);
            UpdateTray();
            StateChanged?.Invoke();
            main?.Flash(iv.DeviceId);
            if (!Settings.ShowToast || screenshotMode) return;
            bool test = iv.Source == "test";
            if (!test && Settings.ToastEverySeconds > 0 && lastToast.TryGetValue(iv.DeviceId, out var t) &&
                (DateTime.Now - t).TotalSeconds < Settings.ToastEverySeconds)
                return;
            lastToast[iv.DeviceId] = DateTime.Now;
            ShowToast(ToastFor(iv));
        }

        public static ToastInfo ToastFor(Intervention iv)
        {
            string name = MicDevice.ShortenName(iv.DeviceName);
            if (iv.Failed)
                return new ToastInfo { Caption = "COULD NOT RESTORE YOUR MIC", Title = name, Sub = ActivityLog.Headline(iv), Glyph = Theme.GWarn, Error = true };
            if (iv.IsMute)
                return new ToastInfo
                {
                    Caption = iv.MutedTo ? "MIC KEPT MUTED" : "MIC KEPT UNMUTED",
                    Title = name,
                    Sub = (iv.MutedTo ? "Something unmuted it" : "Something muted it") + "  \u00B7  " + ActivityLog.Detail(iv),
                    Glyph = iv.MutedTo ? Theme.GMicOff : Theme.GMic,
                };
            string by = iv.Source == "test" ? "Test button" : !string.IsNullOrEmpty(iv.Culprit) ? "likely " + iv.Culprit : "app unknown";
            return new ToastInfo
            {
                Caption = iv.Source == "test" ? "LOCK TEST PASSED" : "MIC LEVEL RESTORED",
                Title = $"{name} back to {ActivityLog.Pct(iv.To)}",
                Sub = $"Was set to {ActivityLog.Pct(iv.From)}  \u00B7  {by}" + (iv.Source == "callback" || iv.Source == "test" ? "  \u00B7  " + ActivityLog.Ms(iv.RestoreMs) : ""),
                Glyph = Theme.GLock,
            };
        }

        void ShowToast(ToastInfo info)
        {
            if (screenshotMode) return;
            if (toast == null) toast = new Toast();
            toast.Show(info);
        }

        public void ClearLog()
        {
            Log.Clear();
            StateChanged?.Invoke();
        }

        public void SetSaveLog(bool on)
        {
            Settings.SaveLog = on;
            Log.WriteToFile = on;
            Settings.Save();
            StateChanged?.Invoke();
        }

        public void SaveSettings()
        {
            Settings.Save();
            StateChanged?.Invoke();
        }

        public void OpenSettingsFolder()
        {
            try
            {
                System.IO.Directory.CreateDirectory(Settings.Dir);
                Process.Start("explorer.exe", "\"" + Settings.Dir + "\"");
            }
            catch { }
        }

        public void OpenLogFile()
        {
            try
            {
                if (!System.IO.File.Exists(ActivityLog.FilePath)) { OpenSettingsFolder(); return; }
                Process.Start("notepad.exe", "\"" + ActivityLog.FilePath + "\"");
            }
            catch { }
        }

        // ---- tray & windows ------------------------------------------------------------------------

        public string StatusLine
        {
            get
            {
                if (Paused) return "Locks paused";
                var locks = ActiveLocks.ToList();
                if (locks.Count == 0) return "Nothing locked";
                if (locks.Count == 1)
                {
                    var l = locks[0];
                    string n = MicDevice.ShortenName(l.Name);
                    return l.LockLevel ? $"{n} locked at {ActivityLog.Pct(l.Level)}" : $"{n} kept {(l.Mute == MuteLock.KeepMuted ? "muted" : "unmuted")}";
                }
                return $"{locks.Count} mics locked";
            }
        }

        void UpdateTray()
        {
            if (tray == null) return;
            tray.Icon = Paused ? iconPaused : iconOn;
            string text = "MicLock \u00B7 " + StatusLine;
            int n = Log.CountToday();
            if (n > 0) text += $" \u00B7 {n} blocked today";
            if (text.Length > 63) text = text.Substring(0, 62) + "\u2026";
            tray.Text = text;
        }

        void Tray_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (Settings.TrayClickPauses) SetPaused(!Paused); else ShowMain();
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (trayMenu == null) trayMenu = new TrayMenuForm(this);
                trayMenu.ShowAt(Cursor.Position);
            }
        }

        public void ShowMain()
        {
            if (main == null || main.IsDisposed) main = new MainForm(this);
            main.ShowAndActivate();
        }

        public void ShowSettings()
        {
            if (settingsForm == null || settingsForm.IsDisposed) settingsForm = new SettingsForm(this);
            settingsForm.ShowAndActivate();
        }

        public void ExitApp()
        {
            if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
            saveDebounce?.Stop();
            Settings.Save();
            toast?.Close();
            engine?.Dispose();
            Reader.Dispose();
            ExitThread();
        }
    }
}
