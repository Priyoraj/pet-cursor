using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace PetCursor
{
    /// <summary>Watches the volume slider of the PC and whether anything is playing. It only reads two numbers
    /// (the volume and the current loudness); it never records or listens to anything.</summary>
    sealed class Sound : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceList { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDeviceList { [PreserveSig] int EnumAudioEndpoints(int flow, int state, out IntPtr list); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice { [PreserveSig] int Activate(ref Guid iid, int context, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr n); [PreserveSig] int UnregisterControlChangeNotify(IntPtr n); [PreserveSig] int GetChannelCount(out int n);
            [PreserveSig] int SetMasterVolumeLevel(float db, IntPtr ctx); [PreserveSig] int SetMasterVolumeLevelScalar(float level, IntPtr ctx); [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(int ch, float db, IntPtr ctx); [PreserveSig] int SetChannelVolumeLevelScalar(int ch, float level, IntPtr ctx); [PreserveSig] int GetChannelVolumeLevel(int ch, out float db); [PreserveSig] int GetChannelVolumeLevelScalar(int ch, out float level);
            [PreserveSig] int SetMute(int mute, IntPtr ctx); [PreserveSig] int GetMute(out int mute);
        }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMeter { [PreserveSig] int GetPeakValue(out float peak); }

        /// <summary>Level 0..1 and muted. Raised only when it changes, on the watcher's own thread.</summary>
        public Action<double, bool> Changed;
        /// <summary>Something has been playing for a few seconds.</summary>
        public volatile bool Playing;
        public double Level { get { return level; } }
        public bool Muted { get { return muted; } }
        public volatile bool WatchMusic;

        double level = -1; bool muted; volatile bool quit; double goal = -1; readonly AutoResetEvent wake = new AutoResetEvent(false); readonly Thread thread;

        public Sound() { thread = new Thread(Run); thread.IsBackground = true; thread.Name = "Volume watcher"; thread.SetApartmentState(ApartmentState.MTA); thread.Start(); }
        /// <summary>Set the volume of the PC (used by the slider in the Playground).</summary>
        public void Turn(double to) { goal = U.Clamp01(to); wake.Set(); }
        public void Dispose() { quit = true; wake.Set(); }

        void Run()
        {
            IDeviceList list = null; IVolume vol = null; IMeter meter = null; int age = 0; double loud = 0;
            while (!quit)
            {
                try
                {
                    // the default device can change (headphones plugged in), so look it up again every few seconds
                    if (vol == null || age++ > 40)
                    {
                        age = 0; Free(vol); Free(meter); vol = null; meter = null; if (list == null) list = (IDeviceList)new DeviceList(); IDevice d;
                        if (list.GetDefaultAudioEndpoint(0, 1, out d) == 0 && d != null)
                        {
                            object o; Guid g = typeof(IVolume).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) vol = (IVolume)o; g = typeof(IMeter).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) meter = (IMeter)o; Free(d);
                        }
                    }
                    if (vol != null)
                    {
                        if (goal >= 0) { vol.SetMasterVolumeLevelScalar((float)goal, IntPtr.Zero); goal = -1; }
                        float v; int m; if (vol.GetMasterVolumeLevelScalar(out v) == 0 && vol.GetMute(out m) == 0)
                        {
                            bool first = level < 0, change = Math.Abs(v - level) > 0.004 || (m != 0) != muted; level = v; muted = m != 0; if (change && !first && Changed != null) Changed(level, muted);
                        }
                    }
                    float pk = 0; if (WatchMusic && meter != null) meter.GetPeakValue(out pk); loud += ((pk > 0.004 ? 1 : 0) - loud) * 0.06; Playing = WatchMusic && (Playing ? loud > 0.25 : loud > 0.75);
                }
                catch (COMException) { vol = null; meter = null; Thread.Sleep(1500); }
                catch (InvalidCastException e) { Log.Write(e); return; }
                wake.WaitOne(goal >= 0 ? 10 : 80);
            }
        }
        static void Free(object o) { if (o != null) Marshal.ReleaseComObject(o); }
    }
}
