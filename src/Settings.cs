using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MicLock
{
    /// <summary>Plain-text settings in %APPDATA%\MicLock\settings.ini.</summary>
    internal sealed class Settings
    {
        public bool ShowToast = true;
        public int ToastEverySeconds = 30;
        public bool SaveLog = true;
        public bool TrayClickPauses = false;
        public bool Paused = false;
        public readonly List<LockSpec> Locks = new List<LockSpec>();

        public bool IsNew = true;
        /// <summary>Screenshot mode never writes to disk.</summary>
        public bool ReadOnly;

        public static readonly int[] ToastChoices = { 0, 10, 30, 60, 300 };

        public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicLock");
        public static string FilePath => Path.Combine(Dir, "settings.ini");

        public LockSpec Get(string id) => Locks.FirstOrDefault(l => l.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

        public LockSpec GetOrAdd(MicDevice m)
        {
            var s = Get(m.Id);
            if (s == null) { s = new LockSpec { Id = m.Id, Name = m.Name, Level = m.Level }; Locks.Add(s); }
            s.Name = m.Name;
            return s;
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                s.IsNew = false;
                foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#' || line[0] == '[') continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    switch (k.ToLowerInvariant())
                    {
                        case "showtoast": s.ShowToast = Bool(v, true); break;
                        case "toasteveryseconds": if (int.TryParse(v, out int t)) s.ToastEverySeconds = Math.Max(0, Math.Min(3600, t)); break;
                        case "savelog": s.SaveLog = Bool(v, true); break;
                        case "trayclick": s.TrayClickPauses = v.Equals("pause", StringComparison.OrdinalIgnoreCase); break;
                        case "paused": s.Paused = Bool(v, false); break;
                        case "lock":
                            // Lock=<endpoint id>|<level 0..1>|<lock level 0/1>|<off|unmuted|muted>|<name>
                            var p = v.Split('|');
                            if (p.Length < 4 || p[0].Length == 0) break;
                            if (!float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float lv)) break;
                            var spec = new LockSpec
                            {
                                Id = p[0],
                                Level = Math.Max(0, Math.Min(1, lv)),
                                LockLevel = p[2] == "1",
                                Mute = p[3] == "unmuted" ? MuteLock.KeepUnmuted : p[3] == "muted" ? MuteLock.KeepMuted : MuteLock.Off,
                                Name = p.Length > 4 ? string.Join("|", p.Skip(4)) : p[0],
                            };
                            if (s.Get(spec.Id) == null) s.Locks.Add(spec);
                            break;
                    }
                }
            }
            catch { }
            return s;
        }

        static bool Bool(string v, bool def)
        {
            if (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase) || v.Equals("yes", StringComparison.OrdinalIgnoreCase)) return true;
            if (v == "0" || v.Equals("false", StringComparison.OrdinalIgnoreCase) || v.Equals("no", StringComparison.OrdinalIgnoreCase)) return false;
            return def;
        }

        public void Save()
        {
            if (ReadOnly) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("; MicLock settings - edit while MicLock is closed, or use the app.");
                sb.AppendLine("[MicLock]");
                sb.AppendLine("ShowToast=" + (ShowToast ? "true" : "false"));
                sb.AppendLine("ToastEverySeconds=" + ToastEverySeconds);
                sb.AppendLine("SaveLog=" + (SaveLog ? "true" : "false"));
                sb.AppendLine("TrayClick=" + (TrayClickPauses ? "pause" : "open"));
                sb.AppendLine("Paused=" + (Paused ? "true" : "false"));
                sb.AppendLine("; Lock=<endpoint id>|<level 0..1>|<lock level 0/1>|<mute: off|unmuted|muted>|<name>");
                foreach (var l in Locks.Where(x => x.Active))
                    sb.AppendLine("Lock=" + l.Id + "|" + l.Level.ToString("0.000000", CultureInfo.InvariantCulture) + "|" + (l.LockLevel ? "1" : "0") + "|" +
                                  (l.Mute == MuteLock.KeepUnmuted ? "unmuted" : l.Mute == MuteLock.KeepMuted ? "muted" : "off") + "|" + (l.Name ?? ""));
                Directory.CreateDirectory(Dir);
                File.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
                IsNew = false;
            }
            catch { }
        }
    }

    internal static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "MicLock";

        public static bool IsEnabled
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k?.GetValue(ValueName) != null; }
                catch { return false; }
            }
        }

        public static void Set(bool enable)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (enable) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --background");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }
    }
}
