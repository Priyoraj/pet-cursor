using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PetCursor
{
    /// <summary>The Windows calls the app needs. Nothing here records what is typed: the keyboard is never read,
    /// only the time of the last input (see Live.cs, "typing buddy").</summary>
    static class N
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SZ { public int W, H; public SZ(int w, int h) { W = w; H = h; } }
        [StructLayout(LayoutKind.Sequential)] public struct RC { public int L, T, R, B; public int W { get { return R - L; } } public int H { get { return B - T; } } public bool Has(int x, int y) { return x >= L && x < R && y >= T && y < B; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)] public struct BMI { public int Size, Width, Height; public short Planes, Bits; public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant, Colors; }
        [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int Size, Flags; public IntPtr Cursor; public PT Pos; }
        [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public int Size; public uint Time; }
        [StructLayout(LayoutKind.Sequential)] public struct RAWDEVICE { public ushort Page, Usage; public int Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)] public struct POWER { public byte Ac, Flag, Percent, Saver; public int Life, FullLife; }
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr Hwnd; public int Message; public IntPtr W, L; public uint Time; public PT P; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int Size; public RC Monitor, Work; public int Flags; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASS { public int Size, Style; public IntPtr Proc; public int ClsExtra, WndExtra; public IntPtr Instance, Icon, Cursor, Background; public string Menu, Name; public IntPtr IconSm; }

        public delegate IntPtr WndProc(IntPtr h, int m, IntPtr w, IntPtr l);
        public delegate void WinEvent(IntPtr hook, int ev, IntPtr hwnd, int obj, int child, int thread, int time);

        // windows
        [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern ushort RegisterClassEx(ref WNDCLASS c);
        [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr DefWindowProc(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32", SetLastError = true)] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
        [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcDst, ref PT dst, ref SZ size, IntPtr dcSrc, ref PT src, int key, ref BLEND b, int flags);
        [DllImport("user32", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcDst, IntPtr dst, IntPtr size, IntPtr dcSrc, IntPtr src, int key, ref BLEND b, int flags);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int flags, int ms, out IntPtr res);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
        [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h, int cmd);
        [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RC r);
        [DllImport("user32")] public static extern IntPtr WindowFromPoint(PT p);
        [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr h, int flags);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32")] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32")] public static extern bool ReleaseCapture();
        [DllImport("user32")] static extern bool GetWindowBand(IntPtr h, out int band);
        [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32")] public static extern int GetSystemMetrics(int index);
        [DllImport("user32")] public static extern bool DestroyIcon(IntPtr h);

        // pointer
        [DllImport("user32")] public static extern bool GetCursorPos(out PT p);
        [DllImport("user32")] public static extern bool GetCursorInfo(ref CURSORINFO c);
        [DllImport("user32")] public static extern IntPtr LoadCursor(IntPtr inst, IntPtr id);
        [DllImport("user32")] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32", SetLastError = true)] public static extern bool RegisterRawInputDevices(RAWDEVICE[] d, int n, int size);
        [DllImport("user32")] public static extern int GetRawInputData(IntPtr h, int cmd, IntPtr data, ref int size, int header);
        [DllImport("user32")] public static extern bool GetLastInputInfo(ref LASTINPUT l);
        [DllImport("user32")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("magnification")] public static extern bool MagInitialize();
        [DllImport("magnification")] public static extern bool MagUninitialize();
        [DllImport("magnification")] public static extern bool MagShowSystemCursor(bool show);

        // screens
        [DllImport("user32")] public static extern IntPtr MonitorFromPoint(PT p, int flags);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m, int type, out int x, out int y);
        [DllImport("shell32")] public static extern int SHQueryUserNotificationState(out int state);
        [DllImport("dwmapi")] public static extern int DwmFlush();
        [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);

        // drawing surfaces
        [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32", SetLastError = true)] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BMI bmi, int usage, out IntPtr bits, IntPtr section, int offset);

        // system
        [DllImport("user32", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, int mods, int vk);
        [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32")] public static extern IntPtr SetWinEventHook(int min, int max, IntPtr mod, WinEvent proc, int pid, int tid, int flags);
        [DllImport("user32")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32", SetLastError = true)] static extern IntPtr OpenInputDesktop(int flags, bool inherit, int access);
        [DllImport("user32")] static extern bool CloseDesktop(IntPtr d);
        [DllImport("kernel32")] public static extern bool GetSystemPowerStatus(out POWER p);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("kernel32")] public static extern int GetTickCount();

        public const int WS_POPUP = unchecked((int)0x80000000), EX_LAYERED = 0x80000, EX_THROUGH = 0x20, EX_TOP = 8, EX_TOOL = 0x80, EX_NOACT = 0x08000000;
        public const int SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOREDRAW = 8, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40, SWP_NOOWNERZORDER = 0x200, SWP_NOSENDCHANGING = 0x400;
        public static readonly IntPtr TOPMOST = new IntPtr(-1);

        /// <summary>Windows draws some things (Start, notifications, Alt+Tab) in a layer above every normal window.</summary>
        public static int Band(IntPtr h)
        {
            int b; try { return GetWindowBand(h, out b) ? b : 1; } catch (EntryPointNotFoundException) { return 1; }
        }
        public static string ClassOf(IntPtr h) { StringBuilder s = new StringBuilder(128); return GetClassName(h, s, 128) > 0 ? s.ToString() : ""; }

        /// <summary>False while a password or permission prompt is showing, because we cannot draw there.</summary>
        public static bool OnNormalDesktop()
        {
            IntPtr d = OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return false; CloseDesktop(d); return true;
        }

        public static double ScaleAt(PT p)
        {
            int x, y; try { if (GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out x, out y) == 0 && x > 0) return x / 96.0; } catch (DllNotFoundException) { }
            return 1;
        }
        public static MONITORINFO MonitorAt(PT p) { MONITORINFO i = new MONITORINFO(); i.Size = Marshal.SizeOf(typeof(MONITORINFO)); GetMonitorInfo(MonitorFromPoint(p, 2), ref i); return i; }
    }
}
