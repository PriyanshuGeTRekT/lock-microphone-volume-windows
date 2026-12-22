using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MicLock
{
    internal sealed class MainForm : CanvasForm
    {
        readonly AppController app;
        readonly Timer poll, anim;
        readonly Dictionary<string, DateTime> flashes = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        const float W = 480, Pad = 16, HeroY = 56, HeroH = 96, CardH = 132, MissingH = 66, Gap = 10, ActRowH = 52, MaxRows = 5;

        public MainForm(AppController app)
        {
            this.app = app;
            DragHeight = 48;
            ShowInTaskbar = true;
            Icon = Theme.LoadIcon(32);
            KeyPreview = true;
            Text = "MicLock";
            app.StateChanged += OnState;
            poll = new Timer { Interval = 500 };
            poll.Tick += (s, e) => PollLive();
            anim = new Timer { Interval = 30 };
            anim.Tick += (s, e) =>
            {
                if (!flashes.Values.Any(t => (DateTime.Now - t).TotalMilliseconds < FlashMs)) anim.Stop();
                Invalidate();
            };
        }

        const double FlashMs = 1100;

        void OnState()
        {
            if (IsDisposed) return;
            ApplySize();
            Invalidate();
        }

        public void LiveChanged(string id)
        {
            if (IsDisposed || !Visible) return;
            var m = app.Mic(id);
            if (m != null) app.Reader.Read(m);
            Invalidate();
        }

        public void Flash(string id)
        {
            if (IsDisposed) return;
            flashes[id] = DateTime.Now;
            if (Visible) anim.Start();
        }

        void PollLive()
        {
            bool changed = false;
            foreach (var m in app.Mics)
            {
                float l = m.Level; bool mu = m.Muted;
                app.Reader.Read(m);
                if (Math.Abs(l - m.Level) > 0.0005f || mu != m.Muted) changed = true;
            }
            if (changed) Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { app.Refresh(); poll.Start(); } else poll.Stop();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { app.StateChanged -= OnState; poll.Dispose(); anim.Dispose(); }
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            foreach (var m in app.Mics)
            {
                if (!IsHover("sl_" + m.Id)) continue;
                float step = e.Delta > 0 ? 0.01f : -0.01f;
                var s = app.Settings.Get(m.Id);
                if (s != null && s.LockLevel) app.SetLockLevel(m, (float)Math.Round(s.Level * 100 + step * 100) / 100f, false);
                else { app.SetLiveLevel(m, (float)Math.Round(m.Level * 100 + step * 100) / 100f); app.Reader.Read(m); }
                Invalidate();
            }
        }

        public void ShowAndActivate()
        {
            if (!Visible)
            {
                var pt = Cursor.Position;
                UiScale = Native.DpiScaleAt(pt);
                var ps = PixelSize;
                var wa = Screen.FromPoint(pt).WorkingArea;
                Location = new Point(wa.Left + (wa.Width - ps.Width) / 2, wa.Top + Math.Max(0, (wa.Height - ps.Height) / 2));
                ClientSize = ps;
                Show();
                ApplySize();
            }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        // ---- layout ----------------------------------------------------------------------------------

        float ListTop => HeroY + HeroH + 48;

        float ListHeight
        {
            get
            {
                int n = app.Mics.Count, miss = app.MissingLocks.Count();
                if (n + miss == 0) return CardH * 0.6f;
                return n * (CardH + Gap) + miss * (MissingH + Gap) - Gap;
            }
        }

        int ActRows => Math.Max(1, Math.Min((int)MaxRows, app.Log.Entries.Count));

        public override SizeF LogicalSize
        {
            get
            {
                float actTop = ListTop + ListHeight + 22 + 26;
                float actH = app.Log.Entries.Count == 0 ? 70 : ActRows * ActRowH + 8;
                return new SizeF(W, actTop + actH + 16 + 40);
            }
        }

        protected override void Render(Graphics g)
        {
            DrawTitleBar(g, "MicLock", "microphone volume lock", true, Hide, (Theme.GSettings, "tb_settings", app.ShowSettings));
            DrawHero(g);

            float y = HeroY + HeroH + 22;
            SectionLabel(g, "Microphones", Pad + 2, y, 200);
            Theme.Text(g, "LOCK", Theme.Ui(10.5f, true), Theme.Faint, new RectangleF(W - Pad - 120, y, 118 - 14, 18), StringAlignment.Far);

            y = ListTop;
            if (app.Mics.Count == 0 && !app.MissingLocks.Any())
            {
                var r = new RectangleF(Pad, y, W - 2 * Pad, CardH * 0.6f);
                Theme.Fill(g, r, 12, Theme.Card);
                Theme.Text(g, "No active microphones found", Theme.Ui(13), Theme.SubText, r, StringAlignment.Center);
                y += r.Height + Gap;
            }
            foreach (var m in app.Mics) { DrawMic(g, m, y); y += CardH + Gap; }
            foreach (var s in app.MissingLocks.ToList()) { DrawMissing(g, s, y); y += MissingH + Gap; }
            y = ListTop + ListHeight + 22;
            DrawActivity(g, y);
        }

        void DrawHero(Graphics g)
        {
            var r = new RectangleF(Pad, HeroY, W - 2 * Pad, HeroH);
            var locks = app.ActiveLocks.ToList();
            bool paused = app.Paused, any = locks.Count > 0;
            Theme.Fill(g, r, 14, Theme.Card);
            if (paused) Theme.FillGradient(g, r, 14, Color.FromArgb(40, Theme.Warn), Color.FromArgb(18, Theme.Warn), 20f);
            else if (any) Theme.FillGradient(g, r, 14, Color.FromArgb(44, Theme.Accent), Color.FromArgb(34, Theme.Accent2), 20f);
            Theme.Stroke(g, r, 14, paused ? Color.FromArgb(80, Theme.Warn) : any ? Color.FromArgb(70, Theme.Accent) : Theme.Border);

            var ic = new RectangleF(r.X + 18, r.Y + 20, 56, 56);
            if (paused) Theme.FillCircleGradient(g, ic, Color.FromArgb(0xFB, 0xBF, 0x24), Color.FromArgb(0xD9, 0x77, 0x06));
            else if (any) Theme.FillCircleGradient(g, ic, Theme.Accent, Theme.Accent2);
            else Theme.Circle(g, ic, Theme.Chip);
            Theme.Glyph(g, paused ? Theme.GPause : any ? Theme.GLock : Theme.GUnlock, 24, any || paused ? Color.White : Theme.SubText, ic);

            bool showBtn = any;
            float tx = r.X + 90, tw = r.Width - 90 - (showBtn ? 124 : 18);
            string cap, title, sub;
            int today = app.Log.CountToday();
            var last = app.Log.Entries.FirstOrDefault(e => e.Source != "test");
            if (paused)
            {
                cap = "LOCKS PAUSED";
                title = "Apps can change your mic";
                sub = "Resume to put your levels back";
            }
            else if (!any)
            {
                cap = "NOTHING LOCKED YET";
                title = "Turn on Lock for your mic";
                sub = "MicLock then undoes any app's change instantly";
            }
            else
            {
                int mics = locks.Count;
                cap = mics == 1 ? "PROTECTING 1 MICROPHONE" : $"PROTECTING {mics} MICROPHONES";
                var l0 = locks[0];
                title = mics > 1 ? $"{mics} mics locked"
                      : l0.LockLevel ? $"Mic locked at {ActivityLog.Pct(l0.Level)}"
                      : l0.Mute == MuteLock.KeepMuted ? "Mic kept muted" : "Mic kept unmuted";
                sub = today == 0 ? "No changes blocked yet today"
                    : $"{today} change{(today == 1 ? "" : "s")} blocked today" + (last != null && last.Time.Date == DateTime.Today ? $"  \u00B7  last at {last.Time:HH:mm}" : "");
            }
            Theme.Text(g, cap, Theme.Ui(10.5f, true), paused ? Color.FromArgb(0xFD, 0xE6, 0x8A) : Theme.AccentText, new RectangleF(tx, r.Y + 18, tw, 16));
            Theme.Text(g, title, Theme.Ui(17, true), Theme.Fg, new RectangleF(tx, r.Y + 34, tw, 28));
            Theme.Text(g, sub, Theme.Ui(12), Theme.SubText, new RectangleF(tx, r.Y + 62, tw, 18));

            if (showBtn)
            {
                var b = new RectangleF(r.Right - 18 - 104, r.Y + (HeroH - 36) / 2, 104, 36);
                bool hov = IsHover("pause");
                Theme.Fill(g, b, 18, hov ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(38, 255, 255, 255));
                Theme.Stroke(g, b, 18, Color.FromArgb(50, 255, 255, 255));
                Theme.Glyph(g, paused ? Theme.GPlay : Theme.GPause, 13, Theme.Fg, new RectangleF(b.X + 12, b.Y, 20, b.Height));
                Theme.Text(g, paused ? "Resume" : "Pause", Theme.Ui(13, true), Theme.Fg, new RectangleF(b.X + 36, b.Y, b.Width - 40, b.Height));
                AddHit(b, "pause", () => app.SetPaused(!paused));
            }
        }

        float FlashAlpha(string id)
        {
            if (!flashes.TryGetValue(id, out var t)) return 0;
            double ms = (DateTime.Now - t).TotalMilliseconds;
            if (ms >= FlashMs) return 0;
            return (float)(1 - ms / FlashMs);
        }

        void DrawMic(Graphics g, MicDevice m, float y)
        {
            var s = app.Settings.Get(m.Id);
            bool locked = s != null && s.LockLevel, muteLock = s != null && s.Mute != MuteLock.Off;
            bool active = (locked || muteLock) && !app.Paused;
            var r = new RectangleF(Pad, y, W - 2 * Pad, CardH);
            Theme.Fill(g, r, 12, active ? Theme.CardActive : Theme.Card);
            float fa = FlashAlpha(m.Id);
            if (fa > 0) Theme.Fill(g, r, 12, Color.FromArgb((int)(70 * fa), Theme.Accent));
            Theme.Stroke(g, r, 12, active ? Color.FromArgb(130 + (int)(120 * fa), Theme.Accent) : Theme.Border, active ? 1.2f : 1f);

            // icon
            var ic = new RectangleF(r.X + 14, r.Y + 14, 40, 40);
            if (active) Theme.FillCircleGradient(g, ic, Theme.Accent, Theme.Accent2);
            else Theme.Circle(g, ic, Theme.Chip);
            Theme.Glyph(g, m.Muted ? Theme.GMicOff : Theme.GMic, 18, active ? Color.White : Theme.SubText, ic);
            if (locked)
            {
                var badge = new RectangleF(ic.Right - 14, ic.Bottom - 14, 18, 18);
                Theme.Circle(g, badge, active ? Theme.CardActive : Theme.Card);
                Theme.Circle(g, new RectangleF(badge.X + 2, badge.Y + 2, 14, 14), app.Paused ? Theme.Warn : Color.White);
                Theme.Glyph(g, Theme.GLock, 8, Color.FromArgb(0x12, 0x16, 0x2A), new RectangleF(badge.X + 2, badge.Y + 2, 14, 14));
            }

            // name + status
            float tx = r.X + 66, tw = r.Width - 66 - 110;
            Theme.Text(g, m.Name, Theme.Ui(13.5f, true), Theme.Fg, new RectangleF(tx, r.Y + 12, tw, 22));
            float x = tx, sy = r.Y + 37;
            if (m.Id == app.DefaultId) { Theme.Pill(g, "Default", x, sy, Theme.AccentText, Color.FromArgb(0x16, 0x4E, 0x4A), out float pw); x += pw + 6; }
            if (m.Id == app.CommsId) { Theme.Pill(g, "Calls", x, sy, Color.FromArgb(0xC7, 0xD2, 0xFE), Color.FromArgb(0x31, 0x2E, 0x81), out float pw); x += pw + 6; }
            string live = !m.HasVolume ? "Level unavailable" : m.Muted ? $"Muted  \u00B7  {ActivityLog.Pct(m.Level)}" : $"Now {ActivityLog.Pct(m.Level)}  \u00B7  {m.Db:0.0} dB";
            Theme.Text(g, live, Theme.Ui(11.5f), m.Muted ? Theme.Danger : Theme.Faint, new RectangleF(x, sy - 1, tx + tw - x + 40, 20));

            // lock toggle
            var tg = new RectangleF(r.Right - 14 - 42, r.Y + 22, 42, 22);
            string tkey = "lk_" + m.Id;
            Theme.Text(g, locked ? "Locked" : "Lock", Theme.Ui(12, true), locked ? Theme.AccentText : Theme.SubText,
                new RectangleF(tg.X - 70, tg.Y, 62, tg.Height), StringAlignment.Far);
            Theme.Toggle(g, tg, locked, IsHover(tkey));
            AddHit(new RectangleF(tg.X - 72, r.Y + 12, tg.Width + 72 + 8, 42), tkey, () => app.SetLevelLock(m, !locked));

            // slider
            float sx = r.X + 18, sw = r.Width - 18 - 86, vy = r.Y + 66;
            float val = locked ? s.Level : m.Level;
            var track = new RectangleF(sx, vy + 11, sw, 6);
            Theme.Fill(g, track, 3, Color.FromArgb(0x2E, 0x33, 0x58));
            if (val > 0.001f)
            {
                var fill = new RectangleF(sx, track.Y, Math.Max(6, sw * val), 6);
                if (locked && !app.Paused) Theme.FillGradient(g, fill, 3, Theme.Accent, Theme.Accent2, 0f);
                else Theme.Fill(g, fill, 3, Color.FromArgb(0x5A, 0x60, 0x90));
            }
            // where the level really is, if it differs from the lock (e.g. while paused)
            if (locked && m.HasVolume && Math.Abs(m.Level - s.Level) > 0.005f)
            {
                float lx = sx + sw * m.Level;
                Theme.Fill(g, new RectangleF(lx - 1.5f, track.Y - 5, 3, 16), 1.5f, Theme.Warn);
            }
            string skey = "sl_" + m.Id;
            float ks = IsHover(skey) || IsPressed(skey) ? 20 : 18;
            float kx = sx + sw * val;
            var knob = new RectangleF(kx - ks / 2, track.Y + 3 - ks / 2, ks, ks);
            Theme.Circle(g, new RectangleF(knob.X, knob.Y + 1.5f, knob.Width, knob.Height), Color.FromArgb(70, 0, 0, 0));
            Theme.Circle(g, knob, Color.White);
            if (locked) Theme.Glyph(g, Theme.GLock, 9, Color.FromArgb(0x1E, 0x24, 0x40), knob);
            AddHit(new RectangleF(sx - 10, vy, sw + 20, 28), skey, null, p =>
            {
                float nv = (float)Math.Round(Math.Max(0, Math.Min(1, (p.X - sx) / sw)) * 100) / 100f;
                if (locked) app.SetLockLevel(m, nv, false);
                else { app.SetLiveLevel(m, nv); app.Reader.Read(m); }
            });
            Theme.Text(g, ActivityLog.Pct(val), Theme.Ui(20, true), locked ? Theme.Fg : Theme.SubText, new RectangleF(r.Right - 82, vy - 2, 68, 32), StringAlignment.Far);

            // chips
            float cy = r.Y + 100, cx = r.X + 14;
            string mtext; Color mfg, mbg; string mg;
            var mute = s?.Mute ?? MuteLock.Off;
            if (mute == MuteLock.KeepUnmuted) { mtext = "Keep unmuted"; mfg = Theme.AccentText; mbg = Color.FromArgb(0x16, 0x4E, 0x4A); mg = Theme.GMic; }
            else if (mute == MuteLock.KeepMuted) { mtext = "Keep muted"; mfg = Color.FromArgb(0xFD, 0xE6, 0x8A); mbg = Color.FromArgb(0x4A, 0x3A, 0x12); mg = Theme.GMicOff; }
            else { mtext = "Mute: not locked"; mfg = Theme.SubText; mbg = Theme.Chip; mg = Theme.GMic; }
            cx += Chip(g, "mu_" + m.Id, mg, mtext, cx, cy, mfg, mbg, () => app.CycleMute(m)) + 8;
            if (locked)
                cx += Chip(g, "ts_" + m.Id, Theme.GBolt, "Test the lock", cx, cy, Theme.SubText, Theme.Chip, () => app.TestLock(m)) + 8;
            int n = app.Log.CountToday(m.Id);
            if (n > 0)
                Theme.Text(g, $"{n} blocked today", Theme.Ui(11.5f), Theme.Faint, new RectangleF(cx, cy, r.Right - 14 - cx, 24), StringAlignment.Far);
        }

        float Chip(Graphics g, string key, string glyph, string text, float x, float y, Color fg, Color bg, Action click)
        {
            var f = Theme.Ui(11.5f, true);
            float w = 12 + 16 + 6 + Theme.Measure(g, text, f) + 12;
            var r = new RectangleF(x, y, w, 24);
            bool hov = IsHover(key);
            Theme.Fill(g, r, 12, hov ? Theme.Mix(bg, Color.White, 0.10f) : bg);
            Theme.Glyph(g, glyph, 11, fg, new RectangleF(r.X + 10, r.Y, 18, r.Height));
            Theme.Text(g, text, f, fg, new RectangleF(r.X + 32, r.Y, w - 34, r.Height), StringAlignment.Near, StringAlignment.Center, false);
            AddHit(r, key, click);
            return w;
        }

        void DrawMissing(Graphics g, LockSpec s, float y)
        {
            var r = new RectangleF(Pad, y, W - 2 * Pad, MissingH);
            Theme.Fill(g, r, 12, Theme.Card);
            using (var pen = new Pen(Theme.Border, 1f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            using (var p = Theme.Round(r, 12)) g.DrawPath(pen, p);
            var ic = new RectangleF(r.X + 14, r.Y + 13, 40, 40);
            Theme.Circle(g, ic, Theme.Chip);
            Theme.Glyph(g, Theme.GUnplug, 17, Theme.Faint, ic);
            float tx = r.X + 66, tw = r.Width - 66 - 100;
            Theme.Text(g, s.Name, Theme.Ui(13.5f, true), Theme.SubText, new RectangleF(tx, r.Y + 11, tw, 22));
            var what = new List<string>();
            if (s.LockLevel) what.Add(ActivityLog.Pct(s.Level));
            if (s.Mute == MuteLock.KeepUnmuted) what.Add("keep unmuted");
            if (s.Mute == MuteLock.KeepMuted) what.Add("keep muted");
            Theme.Text(g, "Not connected  \u00B7  lock waits for it (" + string.Join(", ", what) + ")", Theme.Ui(11.5f), Theme.Faint, new RectangleF(tx, r.Y + 34, tw + 30, 20));
            Chip(g, "rm_" + s.Id, Theme.GClear, "Remove", r.Right - 14 - 92, r.Y + 21, Theme.SubText, Theme.Chip, () => app.RemoveLock(s));
        }

        void DrawActivity(Graphics g, float y)
        {
            SectionLabel(g, "Activity", Pad + 2, y, 200);
            if (app.Log.Entries.Count > 0)
            {
                float rx = W - Pad - 2;
                rx = Link(g, "clr", "Clear", rx, y, app.ClearLog);
                rx = Link(g, "log", "Open log", rx - 14, y, app.OpenLogFile);
            }
            y += 26;
            var entries = app.Log.Entries.Take((int)MaxRows).ToList();
            float h = entries.Count == 0 ? 70 : entries.Count * ActRowH + 8;
            var r = new RectangleF(Pad, y, W - 2 * Pad, h);
            Theme.Fill(g, r, 12, Theme.Card);
            if (entries.Count == 0)
            {
                Theme.Glyph(g, Theme.GHistory, 18, Theme.Faint, new RectangleF(r.X + 16, r.Y, 24, h));
                Theme.Text(g, "No changes blocked yet", Theme.Ui(12.5f, true), Theme.SubText, new RectangleF(r.X + 52, r.Y + 14, r.Width - 66, 20));
                Theme.Text(g, "When an app moves your mic level, it shows up here.", Theme.Ui(11.5f), Theme.Faint, new RectangleF(r.X + 52, r.Y + 35, r.Width - 66, 20));
            }
            bool many = app.ActiveLocks.Count() > 1 || entries.Select(e => e.DeviceId).Distinct().Count() > 1;
            float ry = r.Y + 4;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (i > 0) using (var pen = new Pen(Color.FromArgb(0x26, 0x2A, 0x48))) g.DrawLine(pen, r.X + 56, ry, r.Right - 14, ry);
                var ic = new RectangleF(r.X + 14, ry + 10, 30, 30);
                Color c = e.Failed ? Theme.Danger : e.Source == "test" ? Theme.Accent2 : e.IsMute ? Theme.Warn : Theme.Accent;
                Theme.Circle(g, ic, Color.FromArgb(48, c));
                Theme.Glyph(g, e.Failed ? Theme.GWarn : e.IsMute ? (e.MutedTo ? Theme.GMicOff : Theme.GMic) : e.Source == "test" ? Theme.GBolt : Theme.GRestore, 13, c, ic);

                string time = e.Time.Date == DateTime.Today ? e.Time.ToString("HH:mm:ss") : e.Time.ToString("MMM d, HH:mm");
                var tf = Theme.Ui(11.5f);
                float timeW = Theme.Measure(g, time, tf) + 4;
                float right = r.Right - 14;
                Theme.Text(g, time, tf, Theme.Faint, new RectangleF(right - timeW - 2, ry + 8, timeW + 4, 18), StringAlignment.Far, StringAlignment.Center, false);
                right -= timeW + 6;
                if (e.Count > 1)
                {
                    string cnt = "\u00D7" + e.Count;
                    var cf = Theme.Ui(10.5f, true);
                    float cw = Theme.Measure(g, cnt, cf) + 14;
                    Theme.Pill(g, cnt, right - cw, ry + 8, Theme.AccentText, Color.FromArgb(0x16, 0x4E, 0x4A), out _);
                    right -= cw + 6;
                }
                float tx = r.X + 56;
                Theme.Text(g, ActivityLog.Headline(e), Theme.Ui(12.5f, true), Theme.Fg, new RectangleF(tx, ry + 7, right - tx, 20));
                string detail = ActivityLog.Detail(e);
                if (many) detail = MicDevice.ShortenName(e.DeviceName) + "  \u00B7  " + detail;
                Theme.Text(g, detail, Theme.Ui(11.5f), Theme.SubText, new RectangleF(tx, ry + 27, r.Right - 14 - tx, 18));
                ry += ActRowH;
            }

            // honesty footer
            float fy = r.Bottom + 12;
            Theme.Glyph(g, Theme.GInfo, 12, Theme.Faint, new RectangleF(Pad + 2, fy + 1, 16, 16));
            Theme.Text(g, "Windows doesn't say which app changed your mic. \u201CLikely\u201D is a best guess:", Theme.Ui(11), Theme.Faint, new RectangleF(Pad + 24, fy, W - 2 * Pad - 24, 17), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, "the app in front at that moment, or the app that was using the mic.", Theme.Ui(11), Theme.Faint, new RectangleF(Pad + 24, fy + 16, W - 2 * Pad - 24, 17), StringAlignment.Near, StringAlignment.Center);
        }

        float Link(Graphics g, string key, string text, float right, float y, Action click)
        {
            var f = Theme.Ui(11.5f, true);
            float w = Theme.Measure(g, text, f) + 4;
            var r = new RectangleF(right - w, y - 1, w, 20);
            Theme.Text(g, text, f, IsHover(key) ? Theme.AccentText : Theme.SubText, r, StringAlignment.Far, StringAlignment.Center, false);
            AddHit(r, key, click);
            return right - w;
        }
    }
}
