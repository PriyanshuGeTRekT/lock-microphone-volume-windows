using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace MicLock
{
    internal static class Program
    {
        const string MutexName = "Local\\MicLock.SingleInstance.3f9c21";
        const string ShowEventName = "Local\\MicLock.Show.3f9c21";
        const string QuitEventName = "Local\\MicLock.Quit.3f9c21";

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => CrashLog(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => CrashLog(e.ExceptionObject as Exception);

            int si = Array.FindIndex(args, a => a.Equals("--screenshot", StringComparison.OrdinalIgnoreCase));
            if (si >= 0)
            {
                string dir = si + 1 < args.Length ? args[si + 1] : "docs";
                return Screenshots.Run(Path.GetFullPath(dir));
            }

            bool quit = args.Any(a => a.Equals("--quit", StringComparison.OrdinalIgnoreCase));
            bool background = args.Any(a => a.Equals("--background", StringComparison.OrdinalIgnoreCase) ||
                                            a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

            using (var mutex = new Mutex(true, MutexName, out bool first))
            {
                if (!first)
                {
                    try { using (var ev = EventWaitHandle.OpenExisting(quit ? QuitEventName : ShowEventName)) ev.Set(); } catch { }
                    return 0;
                }
                if (quit) return 0;

                using (var showEv = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (var quitEv = new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName))
                {
                    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                    var app = new AppController(false, background);
                    var ui = SynchronizationContext.Current;
                    var waiter = new Thread(() =>
                    {
                        var handles = new WaitHandle[] { showEv, quitEv };
                        while (true)
                        {
                            int i;
                            try { i = WaitHandle.WaitAny(handles); } catch { return; }
                            if (i == 0) ui.Post(_ => app.ShowMain(), null);
                            else { ui.Post(_ => app.ExitApp(), null); return; }
                        }
                    }) { IsBackground = true, Name = "MicLock instance signal" };
                    waiter.Start();
                    Application.Run(app);
                }
            }
            return 0;
        }

        /// <summary>Writes unexpected errors to %APPDATA%\MicLock\error.log so a bug report can include them.</summary>
        static void CrashLog(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                File.AppendAllText(Path.Combine(Settings.Dir, "error.log"), DateTime.Now.ToString("s") + "  " + ex + Environment.NewLine);
            }
            catch { }
        }
    }

    /// <summary>
    /// --screenshot &lt;folder&gt;: renders the real UI with this PC's real microphones and the real activity log
    /// to PNG at 2x, then exits. Never changes a level and never writes settings.
    /// </summary>
    internal static class Screenshots
    {
        public static int Run(string dir)
        {
            Directory.CreateDirectory(dir);
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            var app = new AppController(true, true);
            const float S = 2f;

            // If nothing is locked yet, show the default mic locked at its *current* level (in memory only).
            if (!app.ActiveLocks.Any())
            {
                var m = app.Mic(app.DefaultId) ?? app.Mics.FirstOrDefault();
                if (m != null)
                {
                    var s = app.Settings.GetOrAdd(m);
                    s.LockLevel = true; s.Level = m.Level; s.Mute = MuteLock.KeepUnmuted;
                }
            }

            using (var main = new MainForm(app)) Save(main.RenderToBitmap(S), Path.Combine(dir, "main.png"));
            using (var settings = new SettingsForm(app)) Save(settings.RenderToBitmap(S), Path.Combine(dir, "settings.png"));
            using (var menu = new TrayMenuForm(app)) Save(menu.RenderToBitmap(S, 8), Path.Combine(dir, "tray-menu.png"));

            var real = app.Log.Entries.FirstOrDefault(e => e.Source == "callback" && !e.IsMute && !e.Failed)
                       ?? app.Log.Entries.FirstOrDefault(e => !e.Failed);
            if (real != null) Save(Toast.Render(AppController.ToastFor(real), S), Path.Combine(dir, "toast.png"));
            var mute = app.Log.Entries.FirstOrDefault(e => e.IsMute && !e.Failed);
            if (mute != null) Save(Toast.Render(AppController.ToastFor(mute), S), Path.Combine(dir, "toast-mute.png"));
            app.Reader.Dispose();
            return 0;
        }

        static void Save(Bitmap b, string path)
        {
            using (b) b.Save(path, ImageFormat.Png);
        }
    }
}
