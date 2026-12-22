using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MicLock
{
    /// <summary>Owner-drawn tray menu (a ContextMenuStrip can't be themed this far or rendered for screenshots).</summary>
    internal sealed class TrayMenuForm : CanvasForm
    {
        readonly AppController app;
        const float W = 320, HeaderH = 30, DevH = 46, ItemH = 36, SepH = 11, Pad = 6;

        public TrayMenuForm(AppController app)
        {
            this.app = app;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            Text = "MicLock menu";
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_TOOLWINDOW;
                cp.ClassStyle |= Native.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Hide(); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void ShowAt(Point anchor)
        {
            app.Refresh();
            if (!IsHandleCreated) CreateHandle();
            UiScale = Native.DpiScaleAt(anchor);
            var ps = PixelSize;
            var wa = Screen.FromPoint(anchor).WorkingArea;
            int x = anchor.X - ps.Width, y = anchor.Y - ps.Height;
            if (x < wa.Left) x = anchor.X;
            if (y < wa.Top) y = anchor.Y;
            x = Math.Max(wa.Left, Math.Min(x, wa.Right - ps.Width));
            y = Math.Max(wa.Top, Math.Min(y, wa.Bottom - ps.Height));
            Bounds = new Rectangle(x, y, ps.Width, ps.Height);
            Show();
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        public override SizeF LogicalSize
        {
            get
            {
                int n = Math.Max(1, app.Mics.Count);
                return new SizeF(W, Pad * 2 + HeaderH + n * DevH + SepH * 3 + ItemH * 5);
            }
        }

        void Do(Action a) { Hide(); a(); }

        protected override void Render(Graphics g)
        {
            g.Clear(Color.FromArgb(0x16, 0x18, 0x2B));
            float y = Pad;
            Theme.Text(g, "LOCK MICROPHONE LEVEL", Theme.Ui(10.5f, true), Theme.Faint, new RectangleF(18, y, 220, HeaderH));
            y += HeaderH;
            if (app.Mics.Count == 0)
            {
                Theme.Text(g, "No active microphones", Theme.Ui(12.5f), Theme.SubText, new RectangleF(18, y, W - 36, DevH));
                y += DevH;
            }
            foreach (var m in app.Mics)
            {
                var s = app.Settings.Get(m.Id);
                bool locked = s != null && s.LockLevel;
                string key = "d_" + m.Id;
                var r = new RectangleF(Pad, y, W - 2 * Pad, DevH);
                if (IsHover(key)) Theme.Fill(g, r, 7, Theme.CardHover);
                if (locked)
                {
                    Theme.Fill(g, r, 7, Color.FromArgb(IsHover(key) ? 64 : 40, Theme.Accent));
                    Theme.FillGradient(g, new RectangleF(r.X, r.Y + 12, 3, DevH - 24), 1.5f, Theme.Accent, Theme.Accent2, 90f);
                }
                Theme.Glyph(g, m.Muted ? Theme.GMicOff : Theme.GMic, 16, locked ? Theme.Accent : Theme.SubText, new RectangleF(r.X + 10, r.Y, 26, DevH));
                Theme.Text(g, m.ShortName, Theme.Ui(13, locked), locked ? Theme.Fg : Color.FromArgb(0xD5, 0xD9, 0xF2), new RectangleF(r.X + 44, r.Y + 5, r.Width - 44 - 96, 20));
                string sub = locked ? (app.Paused ? "Paused" : "Locked at " + ActivityLog.Pct(s.Level)) : "Click to lock at " + ActivityLog.Pct(m.Level);
                Theme.Text(g, sub, Theme.Ui(11), locked ? (app.Paused ? Theme.Warn : Theme.AccentText) : Theme.Faint, new RectangleF(r.X + 44, r.Y + 24, r.Width - 44 - 60, 16));
                Theme.Toggle(g, new RectangleF(r.Right - 12 - 36, r.Y + (DevH - 20) / 2, 36, 20), locked, IsHover(key));
                AddHit(r, key, () => Do(() => app.SetLevelLock(m, !locked)));
                y += DevH;
            }
            y = Sep(g, y);
            bool any = app.ActiveLocks.Any();
            if (app.Paused) Item(g, ref y, Theme.GPlay, "Resume locks", () => app.SetPaused(false), true);
            else Item(g, ref y, Theme.GPause, any ? "Pause all locks" : "Pause all locks (none set)", () => app.SetPaused(true));
            y = Sep(g, y);
            Item(g, ref y, Theme.GOpen, "Open MicLock", app.ShowMain);
            Item(g, ref y, Theme.GSettings, "Settings", app.ShowSettings);
            bool startup = Startup.IsEnabled;
            Item(g, ref y, Theme.GStartup, "Start with Windows", () => Startup.Set(!startup), false, startup);
            y = Sep(g, y);
            Item(g, ref y, Theme.GPower, "Exit", app.ExitApp);
        }

        float Sep(Graphics g, float y)
        {
            using (var p = new Pen(Color.FromArgb(0x2A, 0x2E, 0x4D), 1f)) g.DrawLine(p, 14, y + SepH / 2, W - 14, y + SepH / 2);
            return y + SepH;
        }

        void Item(Graphics g, ref float y, string glyph, string text, Action act, bool accentGlyph = false, bool? toggle = null)
        {
            string key = "i_" + text;
            var r = new RectangleF(Pad, y, W - 2 * Pad, ItemH);
            if (IsHover(key)) Theme.Fill(g, r, 7, Theme.CardHover);
            Theme.Glyph(g, glyph, 14, accentGlyph ? Theme.Accent : Theme.SubText, new RectangleF(r.X + 10, r.Y, 26, ItemH));
            Theme.Text(g, text, Theme.Ui(13), Theme.Fg, new RectangleF(r.X + 44, r.Y, 220, ItemH));
            if (toggle.HasValue)
                Theme.Toggle(g, new RectangleF(r.Right - 12 - 36, r.Y + (ItemH - 20) / 2, 36, 20), toggle.Value, IsHover(key));
            AddHit(r, key, () => Do(act));
            y += ItemH;
        }
    }
}
