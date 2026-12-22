using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MicLock
{
    /// <summary>Turns a process or window into a short, human app name ("Discord", "Google Chrome").</summary>
    internal static class AppNames
    {
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr lp);
        delegate bool EnumProc(IntPtr hwnd, IntPtr lp);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder sb, ref int size);

        static readonly Dictionary<string, string> cache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Executables whose own description is unhelpful.
        static readonly Dictionary<string, string> known = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SystemSettings"] = "Windows Settings",
            ["SndVol"] = "Volume Mixer",
            ["explorer"] = "Windows Explorer",
            ["ShellExperienceHost"] = "Windows quick settings",
            ["ShellHost"] = "Windows quick settings",
            ["msedgewebview2"] = "an app using Edge WebView2",
            ["Teams"] = "Microsoft Teams",
            ["ms-teams"] = "Microsoft Teams",
            ["Discord"] = "Discord",
            ["DiscordPTB"] = "Discord PTB",
            ["DiscordCanary"] = "Discord Canary",
            ["Zoom"] = "Zoom",
            ["chrome"] = "Google Chrome",
            ["msedge"] = "Microsoft Edge",
            ["firefox"] = "Firefox",
            ["obs64"] = "OBS Studio",
            ["steamwebhelper"] = "Steam",
            ["Skype"] = "Skype",
            ["slack"] = "Slack",
            ["WindowsTerminal"] = "Windows Terminal",
            ["powershell"] = "Windows PowerShell",
            ["pwsh"] = "PowerShell",
            ["cmd"] = "Command Prompt",
            ["Notepad"] = "Notepad",
        };

        /// <summary>Apps that exist to change volume: if one of these is in front, it's almost certainly the one.</summary>
        static readonly HashSet<string> volumeUis = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "SystemSettings", "SndVol", "ShellExperienceHost", "ShellHost", "rundll32", "mmsys" };

        public static string FromPid(uint pid) => FromPid(pid, out _);

        public static int PidOfWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return 0;
            GetWindowThreadProcessId(hwnd, out uint pid);
            return (int)pid;
        }

        static string FromPid(uint pid, out string exe)
        {
            exe = null;
            string path = ImagePath(pid);
            if (path == null) return null;
            exe = Path.GetFileNameWithoutExtension(path);
            lock (cache)
            {
                if (cache.TryGetValue(path, out var c)) return c;
                string name;
                if (known.TryGetValue(exe, out var k)) name = k;
                else
                {
                    try
                    {
                        var vi = FileVersionInfo.GetVersionInfo(path);
                        name = !string.IsNullOrWhiteSpace(vi.FileDescription) ? vi.FileDescription.Trim()
                             : !string.IsNullOrWhiteSpace(vi.ProductName) ? vi.ProductName.Trim() : exe;
                    }
                    catch { name = exe; }
                    if (name.Length > 40) name = exe;
                }
                cache[path] = name;
                return name;
            }
        }

        static string ImagePath(uint pid)
        {
            IntPtr h = OpenProcess(0x1000 /*PROCESS_QUERY_LIMITED_INFORMATION*/, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                var sb = new StringBuilder(1024);
                int size = sb.Capacity;
                return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString(0, size) : null;
            }
            finally { CloseHandle(h); }
        }

        /// <summary>Name of the app that owns a top-level window. Looks through UWP frame hosts.</summary>
        public static string FromWindow(IntPtr hwnd, out bool isVolumeUi)
        {
            isVolumeUi = false;
            if (hwnd == IntPtr.Zero) return null;
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == 0) return null;
            string name = FromPid(pid, out string exe);
            if (exe == null) return null;

            if (exe.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))
            {
                // Store apps (Settings, ...) live in a child CoreWindow owned by the real process.
                uint inner = 0;
                EnumChildWindows(hwnd, (c, lp) =>
                {
                    GetWindowThreadProcessId(c, out uint cp);
                    if (cp != 0 && cp != pid) { inner = cp; return false; }
                    return true;
                }, IntPtr.Zero);
                if (inner != 0) { name = FromPid(inner, out exe) ?? name; }
            }
            if (exe != null && exe.Equals("rundll32", StringComparison.OrdinalIgnoreCase))
            {
                // The classic Sound control panel (mmsys.cpl) and its Properties dialogs run in rundll32.
                var cls = new StringBuilder(64);
                GetClassName(hwnd, cls, 64);
                if (cls.ToString() == "#32770") name = "Sound control panel";
            }
            isVolumeUi = exe != null && volumeUis.Contains(exe);
            return name;
        }
    }
}
