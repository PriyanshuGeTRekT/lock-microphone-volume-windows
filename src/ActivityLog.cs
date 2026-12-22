using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace MicLock
{
    /// <summary>
    /// Every time MicLock put a mic back. Kept in memory (identical bursts merged) and, if enabled, appended to
    /// %APPDATA%\MicLock\activity.log as tab-separated text (one raw event per line, newest last).
    /// </summary>
    internal sealed class ActivityLog
    {
        const int MaxFileLines = 2000, MaxEntries = 300;
        public static string FilePath => Path.Combine(Settings.Dir, "activity.log");

        public readonly List<Intervention> Entries = new List<Intervention>(); // newest first
        public bool WriteToFile = true;

        public void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                if (lines.Length > MaxFileLines)
                {
                    lines = lines.Skip(lines.Length - MaxFileLines).ToArray();
                    if (WriteToFile) File.WriteAllLines(FilePath, lines, new UTF8Encoding(false));
                }
                foreach (var l in lines)
                {
                    var iv = Parse(l);
                    if (iv != null) Merge(iv);
                }
            }
            catch { }
        }

        /// <summary>Adds an event; returns the (possibly merged) entry.</summary>
        public Intervention Add(Intervention iv)
        {
            if (WriteToFile)
            {
                try
                {
                    Directory.CreateDirectory(Settings.Dir);
                    File.AppendAllText(FilePath, Format(iv) + "\r\n", new UTF8Encoding(false));
                }
                catch { }
            }
            return Merge(iv);
        }

        /// <summary>An app that fights the lock (AGC) causes bursts; fold repeats within 10 s into one row.</summary>
        Intervention Merge(Intervention iv)
        {
            var last = Entries.FirstOrDefault(e => e.DeviceId == iv.DeviceId);
            if (last != null && Entries[0] == last && last.IsMute == iv.IsMute && last.Culprit == iv.Culprit && last.Source == iv.Source &&
                Math.Abs(last.To - iv.To) < 0.004f && (iv.Time - last.Time).TotalSeconds <= 10 && (iv.Time - last.Time).TotalSeconds >= 0)
            {
                if (Math.Abs(last.From - iv.From) > 0.004f || last.MutedFrom != iv.MutedFrom) last.FromVaries = true;
                last.Count += iv.Count;
                last.Time = iv.Time;
                last.From = iv.From;
                last.MutedFrom = iv.MutedFrom;
                last.RestoreMs = iv.RestoreMs;
                if (!string.IsNullOrEmpty(iv.MicUsers)) last.MicUsers = iv.MicUsers;
                return last;
            }
            Entries.Insert(0, iv);
            if (Entries.Count > MaxEntries) Entries.RemoveAt(Entries.Count - 1);
            return iv;
        }

        public int CountToday(string deviceId = null) =>
            Entries.Where(e => e.Time.Date == DateTime.Today && e.Source != "test" && (deviceId == null || e.DeviceId == deviceId)).Sum(e => e.Count);

        public void Clear()
        {
            Entries.Clear();
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { }
        }

        static string Clean(string s) => (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        static string F(float v) => v.ToString("0.0000", CultureInfo.InvariantCulture);

        static string Format(Intervention i) => string.Join("\t", new[]
        {
            "1", i.Time.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture), Clean(i.DeviceId), Clean(i.DeviceName),
            i.IsMute ? "mute" : "level", F(i.From), F(i.To), i.MutedFrom ? "1" : "0", i.MutedTo ? "1" : "0",
            Clean(i.Culprit), Clean(i.Foreground), Clean(i.MicUsers),
            i.RestoreMs.ToString("0.000", CultureInfo.InvariantCulture), Clean(i.Source), i.Failed ? "failed" : "ok",
        });

        static Intervention Parse(string line)
        {
            var p = line.Split('\t');
            if (p.Length < 15 || p[0] != "1") return null;
            var ci = CultureInfo.InvariantCulture;
            if (!DateTime.TryParseExact(p[1], "yyyy-MM-ddTHH:mm:ss.fff", ci, DateTimeStyles.None, out var t)) return null;
            float.TryParse(p[5], NumberStyles.Float, ci, out float from);
            float.TryParse(p[6], NumberStyles.Float, ci, out float to);
            double.TryParse(p[12], NumberStyles.Float, ci, out double ms);
            return new Intervention
            {
                Time = t, DeviceId = p[2], DeviceName = p[3], IsMute = p[4] == "mute", From = from, To = to,
                MutedFrom = p[7] == "1", MutedTo = p[8] == "1", Culprit = p[9], Foreground = p[10], MicUsers = p[11],
                RestoreMs = ms, Source = p[13], Failed = p[14] == "failed",
            };
        }

        // ---- text used by the window, the toast and the tray ----------------------------------------

        public static string Pct(float v) => Math.Round(v * 100) + "%";

        public static string Headline(Intervention i)
        {
            if (i.Failed) return i.IsMute ? "Couldn't restore the mute state" : $"Changed to {Pct(i.From)}, couldn't restore {Pct(i.To)}";
            if (i.IsMute) return i.MutedTo ? "Unmuted by something, muted again" : "Muted by something, unmuted again";
            if (i.Source == "reconnect") return $"Reconnected at {Pct(i.From)}, set back to {Pct(i.To)}";
            if (i.Source == "startup") return $"Was {Pct(i.From)} at start, set back to {Pct(i.To)}";
            if (i.Count > 1 && i.FromVaries) return $"Changed {i.Count} times (last to {Pct(i.From)}), restored to {Pct(i.To)}";
            return $"Changed to {Pct(i.From)}, restored to {Pct(i.To)}";
        }

        /// <summary>"Likely Discord · 0.4 ms" with honest wording about the guess.</summary>
        public static string Detail(Intervention i)
        {
            var parts = new List<string>();
            if (i.Source == "test") parts.Add("Test button");
            else if (i.Source == "reconnect") parts.Add("after the mic reconnected");
            else if (i.Source == "startup") parts.Add("changed while MicLock wasn't running");
            else if (!string.IsNullOrEmpty(i.Culprit)) parts.Add("likely " + i.Culprit);
            else parts.Add("app unknown");
            if (i.Source == "callback" && !string.IsNullOrEmpty(i.Foreground) && i.Foreground != i.Culprit)
                parts.Add("in front: " + i.Foreground);
            if (i.Source == "check") parts.Add("caught by safety check");
            if (!i.Failed && (i.Source == "callback" || i.Source == "test")) parts.Add(Ms(i.RestoreMs));
            return string.Join("  \u00B7  ", parts);
        }

        public static string Ms(double ms) => ms < 10 ? $"fixed in {ms.ToString("0.0", CultureInfo.CurrentCulture)} ms" : $"fixed in {Math.Round(ms)} ms";
    }
}
