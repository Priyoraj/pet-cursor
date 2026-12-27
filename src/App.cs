using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace PetCursor
{
    /// <summary>Starts everything, owns the tray icon and carries out what you choose in the window, the menu or with a shortcut.</summary>
    static class App
    {
        public static Live Live; public static Shell Window; public static event Action Changed;
        static Application app; static Forms.NotifyIcon tray; static DispatcherTimer saver; static bool quitting; static string face = ""; static ContextMenu open;

        [STAThread]
        static int Main(string[] args)
        {
            bool quiet = Array.IndexOf(args, "--quiet") >= 0, first; int d = Array.IndexOf(args, "--data"); string tag = "";
            if (Array.IndexOf(args, "--uninstall") >= 0) return LeaveWindow.Go(quiet);
            if (d >= 0 && d + 1 < args.Length) { Settings.Folder = Path.GetFullPath(args[d + 1]); tag = "." + (uint)Settings.Folder.ToLowerInvariant().GetHashCode(); }
            // only one pet per person: a second start brings the first one's window to the front
            using (Mutex one = new Mutex(true, "Local\\PetCursor.One" + tag, out first))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\PetCursor.Show" + tag), leave = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\PetCursor.Quit" + tag))
            {
                if (Array.IndexOf(args, "--quit") >= 0) { if (!first) leave.Set(); return 0; }
                if (!first) { N.AllowSetForegroundWindow(-1); show.Set(); return 0; }
                try { Run(quiet, show, leave); return 0; }
                catch (Exception e) { Log.Write(e); N.MagInitialize(); N.MagShowSystemCursor(true); MessageBox.Show("Pet Cursor could not start.\n\n" + e.Message, "Pet Cursor", MessageBoxButton.OK, MessageBoxImage.Warning); return 1; }
                finally { if (Live != null) Live.Stop(); GC.KeepAlive(one); }
            }
        }

        static void Run(bool quiet, WaitHandle show, WaitHandle leave)
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { N.MagShowSystemCursor(true); Log.Write(e.ExceptionObject.ToString()); }; AppDomain.CurrentDomain.ProcessExit += delegate { N.MagShowSystemCursor(true); };
            Settings.Load(); Prepare(); app.DispatcherUnhandledException += delegate(object o, DispatcherUnhandledExceptionEventArgs e) { Log.Write(e.Exception); e.Handled = true; }; app.SessionEnding += delegate { Settings.Now.Save(); if (Live != null) Live.Stop(); };
            Live = new Live(); Dispatcher ui = app.Dispatcher;
            Live.Hotkey = delegate(int k) { ui.BeginInvoke(new Action(delegate { if (k == 1) Toggle(); else if (k == 2) Next(1); else ToyOut(!Settings.Now.ToyOut); })); };
            Live.ToyMenu = delegate { ui.BeginInvoke(new Action(ShowToyMenu)); }; Live.Notice = delegate(string t) { ui.BeginInvoke(new Action(delegate { Tell(Settings.Now.NameOf(Settings.Now.Species), t); if (Changed != null) Changed(); })); };
            Live.Start(true); MakeTray();
            RegisteredWaitHandle a = ThreadPool.RegisterWaitForSingleObject(show, delegate { ui.BeginInvoke(new Action(ShowWindow)); }, null, -1, false), b = ThreadPool.RegisterWaitForSingleObject(leave, delegate { ui.BeginInvoke(new Action(Quit)); }, null, -1, true);
            if (!quiet) ShowWindow(); app.Run(); a.Unregister(null); b.Unregister(null); if (tray != null) { tray.Visible = false; tray.Dispose(); }
        }
        /// <summary>The parts the window needs, also used by the tests.</summary>
        public static void Prepare()
        {
            // fingers simply count as a mouse. The separate pen and touch support would only cost memory, and it can hang when the program quits with a menu open
            AppContext.SetSwitch("Switch.System.Windows.Input.Stylus.DisableStylusAndTouchSupport", true); app = new Application(); app.ShutdownMode = ShutdownMode.OnExplicitShutdown; app.Resources.MergedDictionaries.Add(Skin.Load()); Skin.Accent(Settings.Now.Species.Accent);
            saver = new DispatcherTimer(); saver.Interval = TimeSpan.FromSeconds(0.6); saver.Tick += delegate { saver.Stop(); Settings.Now.Save(); };
        }

        // ------------------------------------------------------------------ things you can do

        /// <summary>Call this after changing a setting: it is saved a moment later and every page shows the new state.</summary>
        public static void Touch() { Skin.Accent(Settings.Now.Species.Accent); saver.Stop(); saver.Start(); RefreshTray(); if (Changed != null) Changed(); }
        public static void Pick(Species s) { if (Settings.Now.Pet == s.Id) return; Settings.Now.Pet = s.Id; if (Settings.Now.Friend == s.Id) Settings.Now.Friend = ""; Touch(); }
        public static void Next(int by) { int n = Species.All.Count; Pick(Species.All[(Species.All.IndexOf(Settings.Now.Species) + by + n) % n]); }
        public static void Toggle() { Settings.Now.On = !Settings.Now.On; Touch(); }
        public static void ToyOut(bool on) { Settings.Now.ToyOut = on; Touch(); }
        /// <summary>Let the pet on the desktop perform something.</summary>
        public static void Perform(Clip c) { if (Live != null) Live.Do(delegate { Live.Perform(c); }); }
        public static void Focus(bool on) { if (Live == null) return; int m = Settings.Now.Focus; Live.Do(delegate { if (on) Live.StartFocus(m); else Live.StopFocus(); }); }

        public static void ShowWindow()
        {
            if (Window == null)
            {
                Window = new Shell(); Window.Closed += delegate
                {
                    // the pet needs very little memory, so give back what the window used
                    Window = null; if (quitting) return; DispatcherTimer t = new DispatcherTimer(DispatcherPriority.ApplicationIdle); t.Interval = TimeSpan.FromSeconds(2); t.Tick += delegate { t.Stop(); if (Window != null) return; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }; t.Start();
                    if (!Settings.Now.Seen) { Settings.Now.Seen = true; Settings.Now.Save(); Tell("Still here!", "Your pet keeps running. Click this icon to open the window again, or right-click it to quit."); }
                };
            }
            Window.Show(); if (Window.WindowState == WindowState.Minimized) Window.WindowState = WindowState.Normal; Window.Activate(); N.SetForegroundWindow(new WindowInteropHelper(Window).Handle);
        }
        public static void Quit() { if (quitting) return; quitting = true; if (open != null) open.IsOpen = false; if (Live != null) Live.Stop(); saver.Stop(); Settings.Now.Save(); if (tray != null) tray.Visible = false; app.Shutdown(); }

        // ------------------------------------------------------------------ start with Windows

        static string Me { get { return Assembly.GetExecutingAssembly().Location; } }
        public static bool AutoStart { get { return Install.Starts(Me); } set { Install.Start(Me, value); } }

        // ------------------------------------------------------------------ tray icon and menus

        static void MakeTray()
        {
            tray = new Forms.NotifyIcon(); RefreshTray(); tray.Visible = true; tray.BalloonTipClicked += delegate { ShowWindow(); };
            tray.MouseUp += delegate(object o, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) ShowWindow(); else if (e.Button == Forms.MouseButtons.Right) ShowMenu(); };
        }
        /// <summary>The tray icon is the face of your pet.</summary>
        static void RefreshTray()
        {
            if (tray == null) return; Settings g = Settings.Now; string want = g.Pet + g.WearOf(g.Species) + g.On; if (want == face) return; face = want; string name = g.NameOf(g.Species); tray.Text = name + (g.On ? " is awake" : " is off") + " - Pet Cursor";
            int px = Math.Max(16, Forms.SystemInformation.SmallIconSize.Width); PetView v = new PetView(g.Species, px, px, px * 0.0205); v.Face = true; v.FootY = 0.56; v.Wear = g.WearOf(g.Species); v.Opacity = g.On ? 1 : 0.45; System.Drawing.Icon old = tray.Icon; IntPtr h;
            using (MemoryStream m = new MemoryStream()) { Png(Picture(v, px, px), m); using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(m)) h = b.GetHicon(); }
            using (System.Drawing.Icon t = System.Drawing.Icon.FromHandle(h)) tray.Icon = (System.Drawing.Icon)t.Clone(); N.DestroyIcon(h); if (old != null) old.Dispose();
        }
        public static BitmapSource Picture(FrameworkElement e, int w, int h) { e.Measure(new Size(w, h)); e.Arrange(new Rect(0, 0, w, h)); RenderTargetBitmap b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(e); b.Freeze(); return b; }
        public static void Png(BitmapSource b, Stream s) { PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b)); p.Save(s); }
        /// <summary>A message in the corner of the screen, for when no pet is there to say it.</summary>
        static void Tell(string title, string text) { if (tray != null) tray.ShowBalloonTip(6000, title, text, Forms.ToolTipIcon.None); }

        public static MenuItem Item(object header, Action click) { MenuItem m = new MenuItem(); m.Header = header; if (click != null) m.Click += delegate(object o, RoutedEventArgs e) { if (e.OriginalSource == m) click(); }; return m; }
        /// <summary>Something that also has a keyboard shortcut, shown at the end of the line.</summary>
        static MenuItem Item(string text, Action click, int hotkey) { MenuItem m = Item(text, click); m.InputGestureText = Live.Shortcut(hotkey); System.Windows.Automation.AutomationProperties.SetAcceleratorKey(m, m.InputGestureText); return m; }
        static void Open(ContextMenu m)
        {
            if (open != null) open.IsOpen = false; open = m; m.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint; m.IsOpen = true;
            HwndSource s = (HwndSource)PresentationSource.FromVisual(m); if (s != null) N.SetForegroundWindow(s.Handle);     // so that a click anywhere else closes it
        }
        static void ShowMenu()
        {
            ContextMenu m = new ContextMenu(); Settings g = Settings.Now; Peek p = Live.Now; string name = g.NameOf(g.Species); MenuItem pets = Item("Change pet", null);
            foreach (Species x in Species.All) { Species s = x; PetView v = new PetView(s, 24, 24, 0.48); v.Face = true; v.FootY = 0.56; TextBlock t = Skin.Text(g.NameOf(s), 13, s.Id == g.Pet, Skin.Ink); t.VerticalAlignment = VerticalAlignment.Center; pets.Items.Add(Item(Skin.Stack(false, v, Skin.With(t, 8, 0, 10, 0)), delegate { Pick(s); })); }
            m.Items.Add(Item("Open Pet Cursor", ShowWindow)); m.Items.Add(new Separator()); m.Items.Add(Item(g.On ? "Give " + name + " a break" : "Wake " + name + " up", Toggle, 1)); m.Items.Add(Item("Next pet", delegate { Next(1); }, 2)); m.Items.Add(pets);
            m.Items.Add(Item(g.ToyOut ? "Put the toy away" : "Put a toy on the desktop", delegate { ToyOut(!Settings.Now.ToyOut); }, 3)); m.Items.Add(Item(p.FocusStage == 0 ? "Start " + g.Focus + " minutes of focus" : "Stop the focus timer (" + Clock(p.FocusLeft) + ")", delegate { Focus(p.FocusStage == 0); }));
            m.Items.Add(new Separator()); m.Items.Add(Item("Quit", Quit)); Open(m);
        }
        static void ShowToyMenu()
        {
            ContextMenu m = new ContextMenu(); MenuItem all = Item("Swap it for", null); all.Items.Add(Item("My pet's favourite", delegate { Settings.Now.Toy = "auto"; Touch(); })); all.Items.Add(new Separator());
            foreach (ToyKind x in Enum.GetValues(typeof(ToyKind))) { ToyKind k = x; TextBlock t = Skin.Text(Toys.Name(k), 13, k == Settings.Now.ToyKind, Skin.Ink); t.VerticalAlignment = VerticalAlignment.Center; all.Items.Add(Item(Skin.Stack(false, new ToyView(k, 22, 0.78), Skin.With(t, 8, 0, 10, 0)), delegate { Settings.Now.Toy = k.ToString(); Touch(); })); }
            m.Items.Add(Item("Put it away", delegate { ToyOut(false); })); m.Items.Add(all); Open(m);
        }
        public static string Clock(TimeSpan t) { return (int)t.TotalMinutes + ":" + t.Seconds.ToString("00"); }
    }
}
