using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MicLock
{
    // ---------------------------------------------------------------------------------------------
    // Minimal Core Audio (MMDevice / EndpointVolume / AudioSession) interop. Capture devices only.
    // ---------------------------------------------------------------------------------------------

    internal enum EDataFlow { Render = 0, Capture = 1, All = 2 }
    internal enum ERole { Console = 0, Multimedia = 1, Communications = 2 }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid fmtid;
        public uint pid;
        public PropertyKey(string g, uint p) { fmtid = new Guid(g); pid = p; }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropVariant
    {
        public ushort vt;
        public ushort r1, r2, r3;
        public IntPtr p1;
        public IntPtr p2;
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(EDataFlow dataFlow, uint stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(uint access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out uint state);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMNotificationClient
    {
        void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint newState);
        void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        void OnDefaultDeviceChanged(EDataFlow flow, ERole role, [MarshalAs(UnmanagedType.LPWStr)] string defaultDeviceId);
        void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, PropertyKey key);
    }

    [ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolumeCallback
    {
        [PreserveSig] int OnNotify(IntPtr notifyData);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
        [PreserveSig] int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, uint flags, out IntPtr ctl);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, uint flags, out IntPtr vol);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionControl2
    {
        // IAudioSessionControl
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr a, IntPtr b);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr a, IntPtr b);
        [PreserveSig] int GetGroupingParam(out Guid g);
        [PreserveSig] int SetGroupingParam(IntPtr a, IntPtr b);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        // IAudioSessionControl2
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference(bool optOut);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] internal class MMDeviceEnumeratorComObject { }

    /// <summary>A capture endpoint as listed in Windows' Sound settings.</summary>
    internal sealed class MicDevice
    {
        public string Id;
        public string Name;
        public float Level;
        public bool Muted;
        public bool HasVolume;
        public float Db;
        public bool Connected = true;

        /// <summary>"Microphone (Razer BlackShark V2 Pro)" -> "Razer BlackShark V2 Pro".</summary>
        public string ShortName => ShortenName(Name);

        public static string ShortenName(string n)
        {
            n = n ?? "";
            int p = n.IndexOf(" (");
            if (p <= 0 || !n.EndsWith(")")) return n;
            string head = n.Substring(0, p), inner = n.Substring(p + 2, n.Length - p - 3);
            var h = head.ToLowerInvariant();
            bool generic = h == "microphone" || h == "mic" || h == "headset microphone" || h == "headset" || h == "line in" ||
                           h == "microphone array" || h == "external microphone" || h == "mikrofon" || h == "microphone input";
            return generic && inner.Length > 0 ? inner : head;
        }
    }

    internal static class CoreAudio
    {
        public const uint DEVICE_STATE_ACTIVE = 0x1;
        public const uint CLSCTX_ALL = 23;
        public static readonly PropertyKey PKEY_Device_FriendlyName = new PropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
        public static Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");
        public static Guid IID_IAudioSessionManager2 = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");

        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant pvar);

        public static IMMDeviceEnumerator NewEnumerator() => (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();

        public static string ReadName(IMMDevice dev)
        {
            if (dev.OpenPropertyStore(0 /*STGM_READ*/, out var store) != 0 || store == null) return null;
            try
            {
                var key = PKEY_Device_FriendlyName;
                if (store.GetValue(ref key, out var pv) != 0) return null;
                try { return pv.vt == 31 /*VT_LPWSTR*/ ? Marshal.PtrToStringUni(pv.p1) : null; }
                finally { PropVariantClear(ref pv); }
            }
            finally { Marshal.ReleaseComObject(store); }
        }

        public static IAudioEndpointVolume ActivateVolume(IMMDevice dev)
        {
            var iid = IID_IAudioEndpointVolume;
            return dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object o) == 0 ? (IAudioEndpointVolume)o : null;
        }

        /// <summary>Process IDs that currently have an *active* capture stream open on this endpoint.</summary>
        public static List<uint> ActiveCapturePids(IMMDeviceEnumerator en, string id)
        {
            var pids = new List<uint>();
            IMMDevice dev = null; IAudioSessionManager2 mgr = null; IAudioSessionEnumerator se = null;
            try
            {
                if (en.GetDevice(id, out dev) != 0 || dev == null) return pids;
                var iid = IID_IAudioSessionManager2;
                if (dev.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object o) != 0) return pids;
                mgr = (IAudioSessionManager2)o;
                if (mgr.GetSessionEnumerator(out se) != 0 || se == null) return pids;
                se.GetCount(out int n);
                for (int i = 0; i < n; i++)
                {
                    if (se.GetSession(i, out object so) != 0 || so == null) continue;
                    try
                    {
                        var s2 = so as IAudioSessionControl2;
                        if (s2 == null) continue;
                        if (s2.GetState(out int st) == 0 && st == 1 /*AudioSessionStateActive*/ &&
                            s2.GetProcessId(out uint pid) == 0 && pid != 0 && !pids.Contains(pid))
                            pids.Add(pid);
                    }
                    catch { }
                    finally { Marshal.ReleaseComObject(so); }
                }
            }
            catch { }
            finally
            {
                if (se != null) Marshal.ReleaseComObject(se);
                if (mgr != null) Marshal.ReleaseComObject(mgr);
                if (dev != null) Marshal.ReleaseComObject(dev);
            }
            return pids;
        }
    }

    /// <summary>
    /// UI-thread reader: lists capture devices and reads/sets level and mute. The lock itself lives in
    /// <see cref="LockEngine"/>, which has its own COM objects on its own thread.
    /// </summary>
    internal sealed class MicReader : IDisposable
    {
        readonly IMMDeviceEnumerator en = CoreAudio.NewEnumerator();
        readonly Dictionary<string, IAudioEndpointVolume> vols = new Dictionary<string, IAudioEndpointVolume>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Changes made by MicLock's own UI use this context so the engine can tell them apart.</summary>
        public static Guid UiContext = new Guid("6d1c10c4-0000-4000-8000-0000000000a1");
        /// <summary>The "Test the lock" button pretends to be another app with this context.</summary>
        public static Guid TestContext = new Guid("6d1c10c4-0000-4000-8000-000000007e57");

        public List<MicDevice> GetMics()
        {
            var list = new List<MicDevice>();
            if (en.EnumAudioEndpoints(EDataFlow.Capture, CoreAudio.DEVICE_STATE_ACTIVE, out var coll) != 0 || coll == null) return list;
            try
            {
                coll.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    if (coll.Item(i, out var dev) != 0 || dev == null) continue;
                    try
                    {
                        dev.GetId(out string id);
                        var m = new MicDevice { Id = id, Name = CoreAudio.ReadName(dev) ?? id };
                        Read(m);
                        list.Add(m);
                    }
                    finally { Marshal.ReleaseComObject(dev); }
                }
            }
            finally { Marshal.ReleaseComObject(coll); }
            list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        public string GetDefaultId(ERole role)
        {
            if (en.GetDefaultAudioEndpoint(EDataFlow.Capture, role, out var dev) != 0 || dev == null) return null;
            try { dev.GetId(out string id); return id; }
            finally { Marshal.ReleaseComObject(dev); }
        }

        IAudioEndpointVolume Vol(string id)
        {
            if (id == null) return null;
            if (vols.TryGetValue(id, out var v)) return v;
            if (en.GetDevice(id, out var dev) != 0 || dev == null) return null;
            try { v = CoreAudio.ActivateVolume(dev); }
            finally { Marshal.ReleaseComObject(dev); }
            if (v != null) vols[id] = v;
            return v;
        }

        void Drop(string id)
        {
            if (id != null && vols.TryGetValue(id, out var v)) { vols.Remove(id); try { Marshal.ReleaseComObject(v); } catch { } }
        }

        public bool Read(MicDevice m)
        {
            try
            {
                var v = Vol(m.Id);
                m.HasVolume = v != null && v.GetMasterVolumeLevelScalar(out m.Level) == 0 && v.GetMute(out m.Muted) == 0;
                if (m.HasVolume && v.GetMasterVolumeLevel(out float db) == 0) m.Db = db;
                return m.HasVolume;
            }
            catch (COMException) { Drop(m.Id); m.HasVolume = false; return false; }
        }

        public bool TryGet(string id, out float level, out bool muted)
        {
            level = 0; muted = false;
            try
            {
                var v = Vol(id);
                return v != null && v.GetMasterVolumeLevelScalar(out level) == 0 && v.GetMute(out muted) == 0;
            }
            catch (COMException) { Drop(id); return false; }
        }

        public bool SetLevel(string id, float level, Guid ctx)
        {
            try { var v = Vol(id); return v != null && v.SetMasterVolumeLevelScalar(Math.Max(0f, Math.Min(1f, level)), ref ctx) == 0; }
            catch (COMException) { Drop(id); return false; }
        }

        public bool SetMute(string id, bool mute, Guid ctx)
        {
            try { var v = Vol(id); return v != null && v.SetMute(mute, ref ctx) == 0; }
            catch (COMException) { Drop(id); return false; }
        }

        public List<uint> ActiveCapturePids(string id) => CoreAudio.ActiveCapturePids(en, id);

        public void Dispose()
        {
            foreach (var v in vols.Values) try { Marshal.ReleaseComObject(v); } catch { }
            vols.Clear();
            Marshal.ReleaseComObject(en);
        }
    }
}
