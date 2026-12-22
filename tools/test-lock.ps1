# MicLock test helper: acts like "another app" that changes your microphone level, from a separate process,
# through the same Windows Core Audio API that Discord, Teams, Zoom or Chrome use. It never records audio.
#
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 list
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 set  <index|default> <percent>
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 mute <index|default> <0|1>
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 poke <index|default> <percent>   # change it, then time how long until it snaps back
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 pokemute <index|default> <0|1>
#   powershell -ExecutionPolicy Bypass -File tools\test-lock.ps1 restore <id> <scalar> <0|1>     # exact restore by endpoint id
param([string]$Cmd = "list", [string]$Dev = "default", [string]$Val = "")

Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace MicTest {
  [StructLayout(LayoutKind.Sequential)] public struct PK { public Guid f; public uint p; }
  [StructLayout(LayoutKind.Sequential)] public struct PV { public ushort vt, r1, r2, r3; public IntPtr p1, p2; }
  [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceEnumerator {
    [PreserveSig] int EnumAudioEndpoints(int flow, uint mask, out IMMDeviceCollection c);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d);
    [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
  }
  [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDeviceCollection { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IMMDevice d); }
  [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IMMDevice {
    [PreserveSig] int Activate(ref Guid iid, uint ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [PreserveSig] int OpenPropertyStore(uint a, out IPropertyStore s);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    [PreserveSig] int GetState(out uint s);
  }
  [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PK k); [PreserveSig] int GetValue(ref PK k, out PV v); }
  [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IAudioEndpointVolume {
    [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n);
    [PreserveSig] int GetChannelCount(out uint n);
    [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid c); [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid c);
    [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
    [PreserveSig] int SetChannelVolumeLevel(uint ch, float db, ref Guid c); [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float v, ref Guid c);
    [PreserveSig] int GetChannelVolumeLevel(uint ch, out float db); [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float v);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid c); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
  }
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDE { }

  public class Mic { public int Index; public string Id, Name; public float Level; public bool Muted; public bool IsDefault; }

  public static class T {
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PV p);
    static IMMDeviceEnumerator E = (IMMDeviceEnumerator)new MMDE();
    static Guid Ctx = new Guid("7e57c0de-0000-4000-8000-00000000a11b"); // "some other app"

    static IAudioEndpointVolume Vol(string id) {
      IMMDevice d; if (E.GetDevice(id, out d) != 0) return null;
      Guid iid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A"); object o;
      d.Activate(ref iid, 23, IntPtr.Zero, out o); return (IAudioEndpointVolume)o;
    }

    public static List<Mic> List() {
      var r = new List<Mic>(); IMMDeviceCollection c; E.EnumAudioEndpoints(1, 1, out c);
      string defId = null; IMMDevice dd; if (E.GetDefaultAudioEndpoint(1, 0, out dd) == 0) dd.GetId(out defId);
      uint n; c.GetCount(out n);
      for (uint i = 0; i < n; i++) {
        IMMDevice d; c.Item(i, out d); string id; d.GetId(out id);
        IPropertyStore s; d.OpenPropertyStore(0, out s);
        PK k = new PK { f = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), p = 14 }; PV v; s.GetValue(ref k, out v);
        string name = Marshal.PtrToStringUni(v.p1); PropVariantClear(ref v);
        var m = new Mic { Index = (int)i, Id = id, Name = name, IsDefault = id == defId };
        var vol = Vol(id); vol.GetMasterVolumeLevelScalar(out m.Level); vol.GetMute(out m.Muted);
        r.Add(m);
      }
      return r;
    }

    public static void Set(string id, float v) { var x = Vol(id); x.SetMasterVolumeLevelScalar(v, ref Ctx); }
    public static void Mute(string id, bool m) { var x = Vol(id); x.SetMute(m, ref Ctx); }
    public static float Get(string id) { float v; Vol(id).GetMasterVolumeLevelScalar(out v); return v; }
    public static bool GetMute(string id) { bool m; Vol(id).GetMute(out m); return m; }

    // Changes the level like another app would, then times how long until something puts it back.
    public static string Poke(string id, float v) {
      var x = Vol(id); float before; x.GetMasterVolumeLevelScalar(out before);
      var sw = Stopwatch.StartNew(); x.SetMasterVolumeLevelScalar(v, ref Ctx);
      float now = v; double seen = -1;
      while (sw.ElapsedMilliseconds < 3000) {
        x.GetMasterVolumeLevelScalar(out now);
        if (Math.Abs(now - v) > 0.004f) { seen = sw.Elapsed.TotalMilliseconds; break; }
      }
      Thread.Sleep(150); float settled; x.GetMasterVolumeLevelScalar(out settled);
      return String.Format("before={0:0.0}% set={1:0.0}% restored={2} after={3:0.000}ms settled={4:0.0}%",
        before * 100, v * 100, seen >= 0 ? "yes" : "NO", seen, settled * 100);
    }
    public static string PokeMute(string id, bool m) {
      var x = Vol(id); bool before; x.GetMute(out before);
      var sw = Stopwatch.StartNew(); x.SetMute(m, ref Ctx); bool now = m; double seen = -1;
      while (sw.ElapsedMilliseconds < 3000) { x.GetMute(out now); if (now != m) { seen = sw.Elapsed.TotalMilliseconds; break; } }
      Thread.Sleep(150); bool settled; x.GetMute(out settled);
      return String.Format("before={0} set={1} restored={2} after={3:0.000}ms settled={4}", before, m, seen >= 0 ? "yes" : "NO", seen, settled);
    }
  }
}
"@

$mics = [MicTest.T]::List()
function Pick($d) {
    if ($d -eq "default") { return ($mics | Where-Object { $_.IsDefault } | Select-Object -First 1) }
    return ($mics | Where-Object { $_.Index -eq [int]$d } | Select-Object -First 1)
}
switch ($Cmd) {
    "list" { foreach ($m in $mics) { "{0}`t{1}`t{2:0.000000}`t{3}`t{4}`t{5}" -f $m.Index, $m.Name, $m.Level, $m.Muted, $(if ($m.IsDefault) { "default" } else { "" }), $m.Id } }
    "set" { $m = Pick $Dev; [MicTest.T]::Set($m.Id, [float]$Val / 100); "{0}: {1:0.0}%" -f $m.Name, ([MicTest.T]::Get($m.Id) * 100) }
    "mute" { $m = Pick $Dev; [MicTest.T]::Mute($m.Id, $Val -eq "1"); "{0}: muted={1}" -f $m.Name, [MicTest.T]::GetMute($m.Id) }
    "poke" { $m = Pick $Dev; "{0}: {1}" -f $m.Name, [MicTest.T]::Poke($m.Id, [float]$Val / 100) }
    "pokemute" { $m = Pick $Dev; "{0}: {1}" -f $m.Name, [MicTest.T]::PokeMute($m.Id, $Val -eq "1") }
    "restore" {
        $parts = $Val -split ","
        [MicTest.T]::Set($Dev, [float]::Parse($parts[0], [Globalization.CultureInfo]::InvariantCulture))
        [MicTest.T]::Mute($Dev, $parts[1] -eq "1")
        "{0:0.000000}`t{1}" -f [MicTest.T]::Get($Dev), [MicTest.T]::GetMute($Dev)
    }
}
