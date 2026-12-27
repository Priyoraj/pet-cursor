using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace PetCursor
{
    /// <summary>Puts Pet Cursor on this PC and takes it off again. Everything is only for the person who is signed in,
    /// so no administrator is ever needed and nothing of Windows itself is touched.</summary>
    static class Install
    {
        public const string Name = "Pet Cursor";
        const string Entry = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\PetCursor", RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run", RunName = "PetCursor";
        static string In(Environment.SpecialFolder f, string name) { return Path.Combine(Environment.GetFolderPath(f), name); }
        public static string Folder { get { return Path.Combine(In(Environment.SpecialFolder.LocalApplicationData, "Programs"), Name); } }
        public static string Exe { get { return Path.Combine(Folder, "PetCursor.exe"); } }
        static string InMenu { get { return In(Environment.SpecialFolder.Programs, Name + ".lnk"); } }
        static string OnDesk { get { return In(Environment.SpecialFolder.DesktopDirectory, Name + ".lnk"); } }
        public static bool Here { get { return File.Exists(Exe); } }
        public static bool HasIcon { get { return File.Exists(OnDesk); } }
        public static string Version { get { Version v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor; } }

        // ------------------------------------------------------------------ start with Windows

        public static bool Starts(string exe) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && string.Equals(k.GetValue(RunName) as string, Command(exe), StringComparison.OrdinalIgnoreCase); }
        public static void Start(string exe, bool on) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) { if (on) k.SetValue(RunName, Command(exe)); else k.DeleteValue(RunName, false); } }
        static string Command(string exe) { return "\"" + exe + "\" --quiet"; }

        // ------------------------------------------------------------------ in

        /// <summary>Installs or updates. Tells what it is doing and how far it is.</summary>
        public static void Put(Stream program, bool icon, bool start, Action<string, double> tell)
        {
            tell("Making room", 0.1); if (!StopRunning(8)) throw new IOException("Pet Cursor is still running. Right-click its face next to the clock, choose Quit and try again.");
            tell("Copying Pet Cursor", 0.25); Directory.CreateDirectory(Folder); string fresh = Exe + ".new"; using (FileStream f = File.Create(fresh)) program.CopyTo(f);
            Patiently(delegate { if (File.Exists(Exe)) File.Delete(Exe); File.Move(fresh, Exe); });
            tell("Adding it to the Start menu", 0.6); Link(InMenu); if (icon) Link(OnDesk); else Delete(OnDesk); Start(Exe, start);
            tell("Finishing", 0.85); using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Entry))
            {
                // this is what makes it show up under Settings > Apps, with a working Uninstall button
                k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", Name); k.SetValue("DisplayIcon", Exe); k.SetValue("InstallLocation", Folder); k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture));
                k.SetValue("UninstallString", "\"" + Exe + "\" --uninstall"); k.SetValue("QuietUninstallString", "\"" + Exe + "\" --uninstall --quiet"); k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            tell("Done", 1);
        }

        // ------------------------------------------------------------------ out

        /// <summary>Removes only what was put there: never a whole folder that might hold something of yours.</summary>
        public static void Remove(bool settings)
        {
            if (!StopRunning(8)) throw new IOException("Pet Cursor is still running. Right-click its face next to the clock, choose Quit and try again.");
            Delete(InMenu); Delete(OnDesk); using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.DeleteValue(RunName, false);
            if (settings) { foreach (string f in new string[] { "settings.txt", "settings.txt.new", "log.txt" }) Delete(Path.Combine(Settings.Folder, f)); Empty(Settings.Folder); }
            Delete(Exe + ".new"); if (File.Exists(Exe)) Patiently(delegate
            {
                // a running program cannot delete itself, but it may step aside. Windows empties the temp folder by itself.
                try { File.Delete(Exe); } catch (UnauthorizedAccessException) { string away = Path.Combine(Path.GetTempPath(), "PetCursor-removed.exe"); for (int i = 2; File.Exists(away); i++) { try { File.Delete(away); } catch (UnauthorizedAccessException) { away = Path.Combine(Path.GetTempPath(), "PetCursor-removed" + i + ".exe"); } } File.Move(Exe, away); }
            });
            Empty(Folder); Registry.CurrentUser.DeleteSubKey(Entry, false);
        }

        // ------------------------------------------------------------------ helpers

        static void Delete(string f) { if (File.Exists(f)) Patiently(delegate { File.Delete(f); }); }
        static void Empty(string folder) { try { if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        /// <summary>A virus scanner or a pet on its way out may hold a file for a moment, so try for a while before giving up.</summary>
        static void Patiently(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (Exception e) { if (i > 24 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(120); } }

        /// <summary>Asks a running pet to go home, and waits until it has.</summary>
        static bool StopRunning(double seconds)
        {
            Stopwatch w = Stopwatch.StartNew(); for (;;)
            {
                try { Mutex m; if (!Mutex.TryOpenExisting("Local\\PetCursor.One", out m)) return true; m.Dispose(); EventWaitHandle e; if (EventWaitHandle.TryOpenExisting("Local\\PetCursor.Quit", out e)) using (e) e.Set(); }
                catch (UnauthorizedAccessException) { }          // somebody started it as administrator
                if (w.Elapsed.TotalSeconds > seconds) return false; Thread.Sleep(100);
            }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLink
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, IntPtr data, int flags); void GetIDList(out IntPtr p); void SetIDList(IntPtr p);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int s); void SetShowCmd(int s);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r); void Resolve(IntPtr h, int flags); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
        static void Link(string file)
        {
            IShellLink l = (IShellLink)new ShellLink(); l.SetPath(Exe); l.SetWorkingDirectory(Folder); l.SetDescription("A cute pet that is your mouse pointer"); l.SetIconLocation(Exe, 0);
            Directory.CreateDirectory(Path.GetDirectoryName(file)); ((IPersistFile)l).Save(file, true); Marshal.ReleaseComObject(l);
        }
    }

    /// <summary>What opens when you choose Uninstall in the Windows settings.</summary>
    sealed class LeaveWindow : PetWindow
    {
        readonly PetView pet; readonly TextBlock title, text; readonly CheckBox forget; readonly StackPanel buttons;
        public bool Failed;

        /// <summary>Returns 0 when it is gone, 1 when something went wrong and 2 when you changed your mind.</summary>
        public static int Go(bool quiet)
        {
            Settings.Load(); if (quiet) try { Install.Remove(true); return 0; } catch (Exception) { return 1; }
            App.Prepare(); LeaveWindow w = new LeaveWindow(); w.ShowDialog(); return w.Failed ? 1 : w.forget.IsEnabled ? 2 : 0;
        }

        LeaveWindow() : base("Pet Cursor", 640, 388)
        {
            Species s = Settings.Now.Species; string name = Settings.Now.NameOf(s); HomeView home = new HomeView(); home.Middle = true; home.Set(s); pet = new PetView(s, 236, 262, 1.62); pet.FootY = 0.86; pet.Act = Clips.Sit; pet.Wear = Settings.Now.WearOf(s); pet.VerticalAlignment = VerticalAlignment.Bottom; Moving += delegate(double dt) { home.Step(dt); pet.Step(dt); };
            Grid hero = new Grid(); hero.Width = 236; hero.Children.Add(home); hero.Children.Add(pet); title = Skin.Title("Remove Pet Cursor?"); text = Skin.Text(name + " will miss you. Your normal mouse pointer comes back, and nothing else on your PC changes.", 13.5, false, Skin.Soft);
            forget = Skin.Switch("Forget everything", "Names, outfits and settings.", true, delegate { }); Button yes = Skin.Button("Remove", "Main", Gone), no = Skin.Button("Keep " + (name.Length > 12 ? "it" : name), "Pill", Close); yes.MinWidth = 112; no.IsCancel = true; buttons = Skin.Stack(false, yes, Skin.With(no, 8, 0, 0, 0));
            DockPanel side = new DockPanel(); side.Margin = new Thickness(26, 6, 6, 6); DockPanel.SetDock(buttons, Dock.Bottom); side.Children.Add(buttons); side.Children.Add(Skin.Stack(true, title, Skin.With(text, 0, 8, 0, 22), forget)); DockPanel all = new DockPanel(); all.Children.Add(hero); all.Children.Add(side); Fill(all, null);
        }
        void Gone()
        {
            try { Install.Remove(forget.IsChecked == true); } catch (Exception e) { Failed = true; title.Text = "That didn't work"; text.Text = e.Message; return; }
            Failed = false; forget.IsEnabled = false; forget.Visibility = Visibility.Collapsed; title.Text = "All gone"; text.Text = "Pet Cursor is removed. Thanks for having us!"; pet.Says = "Bye bye!"; pet.Play(Clips.Wave, true); pet.Ended = delegate { pet.Act = Clips.Idle; }; buttons.Children.Clear(); Button ok = Skin.Button("Close", "Main", Close); ok.MinWidth = 112; ok.IsDefault = ok.IsCancel = true; buttons.Children.Add(ok);
        }
    }
}
