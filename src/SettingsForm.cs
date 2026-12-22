using System;
using System.Drawing;
using System.Windows.Forms;

namespace MicLock
{
    internal sealed class SettingsForm : CanvasForm
    {
        readonly AppController app;
        const float W = 470, Pad = 16, RowH = 66, StackH = 102;

        public SettingsForm(AppController app)
        {
            this.app = app;
            DragHeight = 48;
            ShowInTaskbar = true;
            Icon = Theme.LoadIcon(32);
            KeyPreview = true;
            Text = "MicLock settings";
            app.StateChanged += OnState;
        }

        void OnState() { if (!IsDisposed) Invalidate(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) app.StateChanged -= OnState;
            base.Dispose(disposing);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Hide(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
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

        public override SizeF LogicalSize => new SizeF(W, 56 + 26 + RowH * 2 + 22 + 26 + RowH + StackH + 22 + 26 + RowH + 60 + 44);

        protected override void Render(Graphics g)
        {
            DrawTitleBar(g, "Settings", null, false, Hide);
            var st = app.Settings;
            float y = 56;

            SectionLabel(g, "General", Pad + 2, y, 200); y += 26;
            Card(g, y, RowH * 2);
            bool startup = Startup.IsEnabled;
            ToggleRow(g, ref y, "su", "Start with Windows", "Runs in the tray after you sign in, so your locks always apply", startup, () => { Startup.Set(!startup); app.SaveSettings(); });
            ChoiceRow(g, ref y, "tc", "Tray icon click", "What a left-click on the tray icon does",
                new[] { "Open window", "Pause locks" }, st.TrayClickPauses ? 1 : 0, i => { st.TrayClickPauses = i == 1; app.SaveSettings(); }, true, false);
            y += 22;

            SectionLabel(g, "Notifications", Pad + 2, y, 200); y += 26;
            Card(g, y, RowH + StackH);
            ToggleRow(g, ref y, "nt", "Notify when a change is blocked", "A small popup in the corner; it never takes focus", st.ShowToast, () => { st.ShowToast = !st.ShowToast; app.SaveSettings(); });
            int idx = Array.IndexOf(Settings.ToastChoices, st.ToastEverySeconds);
            if (idx < 0) idx = 2;
            ChoiceRow(g, ref y, "te", "At most one popup per mic every", "Apps that fight the lock can't spam you",
                new[] { "Always", "10 s", "30 s", "1 min", "5 min" }, idx, i => { st.ToastEverySeconds = Settings.ToastChoices[i]; app.SaveSettings(); }, st.ShowToast, false);
            y += 22;

            SectionLabel(g, "Activity log", Pad + 2, y, 200); y += 26;
            Card(g, y, RowH);
            ToggleRow(g, ref y, "lg", "Keep an activity log file", "activity.log in %APPDATA%\\MicLock (plain text)", st.SaveLog, () => app.SetSaveLog(!st.SaveLog), false);

            y += 14;
            float bx = Pad;
            bx += Button(g, "of", Theme.GFolder, "Open settings folder", bx, y, app.OpenSettingsFolder) + 10;
            Button(g, "cl", Theme.GClear, "Clear activity", bx, y, app.ClearLog);

            y += 36 + 20;
            Theme.Text(g, "MicLock 1.0  \u00B7  free and open source (MIT)  \u00B7  no network, no telemetry", Theme.Ui(11.5f), Theme.Faint,
                new RectangleF(Pad, y, W - 2 * Pad, 18), StringAlignment.Center);
        }

        void Card(Graphics g, float y, float h) => Theme.Fill(g, new RectangleF(Pad, y, W - 2 * Pad, h), 12, Theme.Card);

        void Divider(Graphics g, float y)
        {
            using (var p = new Pen(Color.FromArgb(0x26, 0x2A, 0x48))) g.DrawLine(p, Pad + 16, y, W - Pad - 16, y);
        }

        void ToggleRow(Graphics g, ref float y, string key, string title, string sub, bool on, Action toggle, bool divider = true)
        {
            var r = new RectangleF(Pad, y, W - 2 * Pad, RowH);
            if (IsHover(key)) Theme.Fill(g, r, 12, Color.FromArgb(12, 255, 255, 255));
            Theme.Text(g, title, Theme.Ui(13.5f, true), Theme.Fg, new RectangleF(r.X + 16, r.Y + 13, r.Width - 90, 22));
            Theme.Text(g, sub, Theme.Ui(11.5f), Theme.SubText, new RectangleF(r.X + 16, r.Y + 35, r.Width - 90, 18));
            Theme.Toggle(g, new RectangleF(r.Right - 16 - 42, r.Y + (RowH - 22) / 2, 42, 22), on, IsHover(key));
            AddHit(r, key, toggle);
            y += RowH;
            if (divider) Divider(g, y);
        }

        void ChoiceRow(Graphics g, ref float y, string key, string title, string sub, string[] opts, int sel, Action<int> pick, bool enabled, bool divider)
        {
            var f = Theme.Ui(11.5f, true);
            float total = 0;
            var widths = new float[opts.Length];
            for (int i = 0; i < opts.Length; i++) { widths[i] = Theme.Measure(g, opts[i], f) + 18; total += widths[i]; }
            total += 4;
            bool stacked = total > W - 2 * Pad - 32 - 180;
            var r = new RectangleF(Pad, y, W - 2 * Pad, stacked ? StackH : RowH);
            Color tc = enabled ? Theme.Fg : Theme.Faint;
            Theme.Text(g, title, Theme.Ui(13.5f, true), tc, new RectangleF(r.X + 16, r.Y + 13, r.Width - 32 - (stacked ? 0 : total), 22));
            Theme.Text(g, sub, Theme.Ui(11.5f), enabled ? Theme.SubText : Theme.Faint, new RectangleF(r.X + 16, r.Y + 35, r.Width - 32 - (stacked ? 0 : total), 18));
            float sx = stacked ? r.X + 16 : r.Right - 16 - total, syy = stacked ? r.Y + 58 : r.Y + (RowH - 28) / 2;
            var seg = new RectangleF(sx, syy, total, 28);
            Theme.Fill(g, seg, 8, Color.FromArgb(0x12, 0x15, 0x27));
            float x = sx + 2;
            for (int i = 0; i < opts.Length; i++)
            {
                var b = new RectangleF(x, syy + 2, widths[i], 24);
                string k = key + i;
                if (i == sel)
                {
                    if (enabled) Theme.FillGradient(g, b, 6, Color.FromArgb(0x1C, 0x8F, 0x86), Color.FromArgb(0x47, 0x4A, 0xC0), 0f);
                    else Theme.Fill(g, b, 6, Theme.Chip);
                }
                else if (IsHover(k) && enabled) Theme.Fill(g, b, 6, Theme.CardHover);
                Theme.Text(g, opts[i], f, i == sel ? (enabled ? Color.White : Theme.SubText) : enabled ? Theme.SubText : Theme.Faint, b, StringAlignment.Center, StringAlignment.Center, false);
                int ii = i;
                if (enabled) AddHit(b, k, () => pick(ii));
                x += widths[i];
            }
            y += r.Height;
            if (divider) Divider(g, y);
        }

        float Button(Graphics g, string key, string glyph, string text, float x, float y, Action click)
        {
            var f = Theme.Ui(12.5f, true);
            float w = Theme.Measure(g, text, f) + 50;
            var r = new RectangleF(x, y, w, 36);
            Theme.Fill(g, r, 9, IsHover(key) ? Theme.CardHover : Theme.Card);
            Theme.Stroke(g, r, 9, Theme.Border);
            Theme.Glyph(g, glyph, 13, Theme.SubText, new RectangleF(r.X + 12, r.Y, 20, r.Height));
            Theme.Text(g, text, f, Theme.Fg, new RectangleF(r.X + 38, r.Y, w - 40, r.Height), StringAlignment.Near, StringAlignment.Center, false);
            AddHit(r, key, click);
            return w;
        }
    }
}
