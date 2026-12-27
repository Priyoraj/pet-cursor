using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace PetCursor
{
    /// <summary>What kind of pointer Windows is showing.</summary>
    enum Cur { None, Arrow, Hand, Busy, Other, Touch, Lost }

    /// <summary>What is under the pointer, looked up on a background thread so the pet never stutters.</summary>
    sealed class Scene { public bool Small, High, Full, Away; }

    /// <summary>A snapshot of the live pet for the control window.</summary>
    sealed class Peek
    {
        public Doing Doing; public string Clip = "idle"; public bool Showing, InPlace, Asleep, Hidden; public int FocusStage; public TimeSpan FocusLeft; public double Volume = -1; public bool Muted; public double Rest;
    }

    /// <summary>Only used by the tests: a pretend pointer, so they never have to move or hide the real one.</summary>
    struct Probe { public int X, Y; public Cur Cur; }

    /// <summary>The pet on the desktop. Everything here runs on its own thread, away from the control window.
    ///
    /// The real pointer is only ever hidden while the pet is standing in for it, and it comes back in every other case:
    /// text and resize pointers, Start and notifications, password prompts, the lock screen, a pause, an error, or the app closing.</summary>
    sealed class Live
    {
        const int TICK = 0x8001, INPUT = 0xFF, HOTKEY = 0x312;
        public Action<int> Hotkey;                              // 1 on/off, 2 next pet, 3 toy. Raised on this thread.
        public Action ToyMenu; public Action<string> Notice;    // Notice: something to say while no pet is on screen
        public volatile Peek Now = new Peek(); public volatile bool Arena;      // Arena: the Playground is open, so always show the mouse badge
        public Func<double, Probe> Script; public Action<double> AfterFrame;

        readonly Stopwatch watch = Stopwatch.StartNew(); readonly ManualResetEvent ready = new ManualResetEvent(false), wake = new ManualResetEvent(false);
        Thread stage; Dispatcher desk; volatile bool quit; volatile Scene scene = new Scene(); volatile int pace = 1; int pending; volatile int beats; double hz = 60;
        Layer hub; public Actor Main { get; private set; } public Rover Self { get; private set; } public Rover Friend { get; private set; } public ToyBox Toy { get; private set; } Trail trail; Sound sound;

        public double Clock { get { return watch.Elapsed.TotalSeconds; } }
        public Sound Sound { get { return sound; } }

        public void Start(bool withSound)
        {
            stage = new Thread(Run); stage.IsBackground = true; stage.Name = "Pet"; stage.SetApartmentState(ApartmentState.STA); stage.Start(); ready.WaitOne();
            Thread m = new Thread(Metronome); m.IsBackground = true; m.Name = "Metronome"; m.Priority = ThreadPriority.AboveNormal; m.Start();
            Thread s = new Thread(Scout); s.IsBackground = true; s.Name = "Scout"; s.Start(); Thread w = new Thread(Watchdog); w.IsBackground = true; w.Name = "Watchdog"; w.Start();
            if (withSound) { sound = new Sound(); sound.Changed = delegate(double v, bool mute) { Do(delegate { if (!Hidden) Main.B.Volume(v, mute); }); }; }
        }
        /// <summary>Run something on the pet's thread.</summary>
        public void Do(Action a) { if (!quit && desk != null) { desk.BeginInvoke(DispatcherPriority.Normal, a); Hurry(); } }
        void Hurry() { pace = 1; wake.Set(); }

        public void Stop()
        {
            if (quit) return; quit = true; wake.Set(); if (sound != null) sound.Dispose(); PointerBack(); if (desk != null) desk.BeginInvokeShutdown(DispatcherPriority.Send); if (stage != null && Thread.CurrentThread != stage) stage.Join(1500); PointerBack();
        }

        void Run()
        {
            try
            {
                desk = Dispatcher.CurrentDispatcher; N.MagInitialize(); hub = new Layer("Pet Cursor hub", true); hub.OnMessage = Message; Main = new Actor("Pet Cursor", Settings.Now.Species); Self = new Rover(Main, 52, 34); Toy = new ToyBox(); Toy.Clock = delegate { return Clock; }; Toy.Menu = delegate { if (ToyMenu != null) ToyMenu(); }; trail = new Trail();
                if (Script == null)
                {
                    N.RAWDEVICE[] d = new N.RAWDEVICE[1]; d[0].Page = 1; d[0].Usage = 2; d[0].Flags = 0x100; d[0].Target = hub.Hwnd; if (!N.RegisterRawInputDevices(d, 1, Marshal.SizeOf(typeof(N.RAWDEVICE)))) Log.Write("Raw input is not available: " + Marshal.GetLastWin32Error());
                    onDesk = OnDesktopSwitch; hook = N.SetWinEventHook(0x20, 0x20, IntPtr.Zero, onDesk, 0, 0, 0); N.GetCursorPos(out at);
                }
                Keys(); ready.Set(); Main.B.Play(Clips.Wave); Dispatcher.Run();
            }
            catch (Exception e) { Log.Write(e); }
            finally
            {
                ready.Set(); PointerBack(); if (hook != IntPtr.Zero) N.UnhookWinEvent(hook); if (hub != null) { for (int i = 1; i <= 3; i++) N.UnregisterHotKey(hub.Hwnd, i); hub.Dispose(); }
                if (Main != null) Main.Dispose(); if (Friend != null) Friend.A.Dispose(); if (Toy != null) Toy.Dispose(); if (trail != null) trail.Dispose(); N.MagUninitialize();
            }
        }

        /// <summary>Ctrl+Alt+P on/off, Ctrl+Alt+N next pet, Ctrl+Alt+T toy.</summary>
        public void Keys()
        {
            const string k = "PNT"; bool on = Settings.Now.Keys && Script == null; for (int i = 0; i < 3; i++) { N.UnregisterHotKey(hub.Hwnd, i + 1); works[i] = on && N.RegisterHotKey(hub.Hwnd, i + 1, 0x4003, k[i]); }
        }
        readonly bool[] works = new bool[3];
        /// <summary>The shortcut to show in a menu, or nothing when it is switched off or another program was faster.</summary>
        public string Shortcut(int hotkey) { return works[hotkey - 1] ? "Ctrl+Alt+" + "PNT"[hotkey - 1] : ""; }

        // ------------------------------------------------------------------ helpers on other threads

        /// <summary>Asks for a new frame in step with the screen, less often when the pet is calm, and hardly ever when it is hidden.</summary>
        void Metronome()
        {
            long was = watch.ElapsedTicks;
            while (!quit)
            {
                int n = pace;
                if (n <= 0) { wake.WaitOne(180); wake.Reset(); }
                else for (int i = 0; i < Math.Min(n, pace <= 0 ? n : pace) && !quit; i++)
                    {
                        if (N.DwmFlush() != 0) Thread.Sleep(14); long now = watch.ElapsedTicks; double ms = (now - was) * 1000.0 / Stopwatch.Frequency; was = now;
                        if (ms < 1.5) Thread.Sleep(8); else if (ms < 40) hz += (1000 / ms - hz) * 0.03;          // the screen is off or remote: do not spin
                    }
                if (Interlocked.Exchange(ref pending, 1) == 0) N.PostMessage(hub.Hwnd, TICK, IntPtr.Zero, IntPtr.Zero);
            }
        }

        /// <summary>If the pet's thread ever hangs, give the pointer back. After ten seconds give up altogether (Windows then restores it by itself).</summary>
        void Watchdog()
        {
            int seen = beats, missed = 0;
            while (!quit)
            {
                Thread.Sleep(250); if (beats != seen) { seen = beats; missed = 0; continue; }
                missed++; if (missed == 5 && hidden) { N.MagShowSystemCursor(true); Log.Write("The pet stopped responding for a moment, so the pointer was brought back."); }
                if (missed > 40 && hidden && !Debugger.IsAttached) { Log.Write("The pet did not recover. Closing."); Process.GetCurrentProcess().Kill(); }
            }
        }

        static readonly HashSet<string> tight = new HashSet<string>(new string[] { "#32768", "Button", "ToolbarWindow32", "ComboLBox", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "TrayNotifyWnd", "MSTaskListWClass", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "msctls_trackbar32", "SysTabControl32" });
        static readonly HashSet<string> shell = new HashSet<string>(new string[] { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "ForegroundStaging", "Windows.UI.Core.CoreWindow" });

        /// <summary>Looks around: is there a button or menu under the pointer, a full-screen film, a password prompt?</summary>
        void Scout()
        {
            int me = Process.GetCurrentProcess().Id, turn = 0; bool away = false;
            while (!quit)
            {
                Scene s = new Scene();
                try
                {
                    N.PT p; bool got = N.GetCursorPos(out p); if (turn++ % 3 == 0 || !got) away = !N.OnNormalDesktop(); s.Away = away || !got;
                    if (Script != null) { Probe q = Script(Clock); p = new N.PT(q.X, q.Y); s.Away = false; }
                    else if (got && !away)
                    {
                        IntPtr h = N.WindowFromPoint(p), root = N.GetAncestor(h, 2); if (root == IntPtr.Zero) root = h; string rc = N.ClassOf(root); s.High = N.Band(root) > 1; s.Small = tight.Contains(rc) || h != root && tight.Contains(N.ClassOf(h));
                        N.RC r; if (!s.Small && N.GetWindowRect(root, out r) && p.Y < r.T + 60 * N.ScaleAt(p))
                        {
                            // minimise, maximise, close, menu bar
                            IntPtr hit; if (N.SendMessageTimeout(root, 0x84, IntPtr.Zero, new IntPtr((p.Y << 16) | (p.X & 0xFFFF)), 3, 40, out hit) != IntPtr.Zero) { int c = hit.ToInt32(); s.Small = c == 8 || c == 9 || c == 20 || c == 5 || c == 3; }
                        }
                        s.Full = FullScreen(p, me);
                    }
                }
                catch (Exception e) { Log.Write(e); Thread.Sleep(500); }
                bool more = s.Full != scene.Full || s.Away != scene.Away; scene = s; if (more) Hurry(); Thread.Sleep(pace <= 0 ? 250 : 70);
            }
        }
        /// <summary>A film, game or presentation fills the screen the pointer is on.</summary>
        static bool FullScreen(N.PT p, int me)
        {
            IntPtr f = N.GetForegroundWindow(); if (f == IntPtr.Zero || shell.Contains(N.ClassOf(f))) return false; int pid; N.GetWindowThreadProcessId(f, out pid); if (pid == me) return false;
            N.RC r; if (!N.GetWindowRect(f, out r)) return false; N.RC m = N.MonitorAt(p).Monitor; if (r.L > m.L || r.T > m.T || r.R < m.R || r.B < m.B) return false;
            return (N.GetWindowLong(f, -16) & 0xC00000) != 0xC00000;
        }

        // ------------------------------------------------------------------ messages

        IntPtr hook, raw = Marshal.AllocHGlobal(256); N.WinEvent onDesk; static readonly int header = 8 + 2 * IntPtr.Size;
        bool Message(int m, IntPtr w, IntPtr l, out IntPtr r)
        {
            r = IntPtr.Zero;
            if (m == TICK) { Interlocked.Exchange(ref pending, 0); Tick(); return true; }
            if (m == INPUT) { Input(l); return false; }
            if (m == HOTKEY) { if (Hotkey != null) Hotkey(w.ToInt32()); return true; }
            return false;
        }
        /// <summary>A password prompt or the lock screen is coming up: we cannot draw there, so hand the pointer back at once.</summary>
        void OnDesktopSwitch(IntPtr h, int ev, IntPtr hwnd, int obj, int child, int thread, int time) { PointerBack(); scene = new Scene { Away = !N.OnNormalDesktop() }; }

        N.PT at; double ax, ay, fx, fy, vx, vy, k = 1, movedAt = -9, placedAt; int mouseTick, button; double pressX, pressY, offX, offY; bool inPlace, heldInPlace, hidden, sure;
        double last, assertAt, showAt = -9; int fails, shown; bool gone = true;

        void Input(IntPtr h)
        {
            int size = 256; if (N.GetRawInputData(h, 0x10000003, raw, ref size, header) <= 0 || Marshal.ReadInt32(raw) != 0) return;
            mouseTick = Environment.TickCount; int f = (ushort)Marshal.ReadInt16(raw, header + 4); double notches = (f & 0x400) != 0 ? Marshal.ReadInt16(raw, header + 6) / 120.0 : 0;
            N.PT p; if (N.GetCursorPos(out p) && (p.X != at.X || p.Y != at.Y))
            {
                Moved(p);
                // stick to the pointer right away instead of waiting for the next picture
                if (Settings.Now.Mode != Mode.Follow && Main.L.Visible) { Main.X = at.X + offX; Main.Y = at.Y + offY; double now = Clock; if (now - placedAt > 0.0015) { placedAt = now; Main.Place(); } }
                if (pace != 1) Hurry();
            }
            if ((f & 0x33F) != 0)
            {
                bool swap = N.GetSystemMetrics(23) != 0;
                if ((f & 1) != 0) Down(swap ? 2 : 1); if ((f & 2) != 0) Up(swap ? 2 : 1); if ((f & 4) != 0) Down(swap ? 1 : 2); if ((f & 8) != 0) Up(swap ? 1 : 2); if ((f & 0x10) != 0) Down(3); if ((f & 0x20) != 0) Up(3);
            }
            if (notches != 0) Wheel(notches);
        }
        void Moved(N.PT p)
        {
            if (p.X == at.X && p.Y == at.Y) return; k = N.ScaleAt(p); ax += (p.X - at.X) / k; ay += (p.Y - at.Y) / k; at = p; movedAt = Clock; mouseTick = Environment.TickCount; if (gone) return;
            if (Settings.Now.Mode != Mode.Follow || Near(60)) Main.B.Track(ax, ay); else Main.B.Track(0, 0);
            if (button != 0) Main.B.Pull(Math.Sqrt((ax - pressX) * (ax - pressX) + (ay - pressY) * (ay - pressY)));
        }
        /// <summary>In "follow me" mode the pet only cares about clicks close to it.</summary>
        bool Near(double d) { double dx = at.X - Main.X, dy = at.Y - (Main.Y - 30 * k); return Settings.Now.Mode != Mode.Follow || dx * dx + dy * dy < d * d * k * k; }
        public void Down(int b) { button = b; pressX = ax; pressY = ay; heldInPlace = inPlace; shown = b; showAt = Clock; Hurry(); if (!gone && Near(220) && !(Settings.Now.Mode == Mode.Follow && Self.Moving)) Main.B.Press(b); }
        public void Up(int b) { if (b != button) return; button = 0; heldInPlace = false; showAt = Clock; Hurry(); Main.B.Release(b); }
        public void Wheel(double notches) { shown = notches > 0 ? 4 : 5; showAt = Clock; Hurry(); if (!gone && Near(220)) Main.B.Wheel(U.Clamp(notches, -4, 4)); }

        static readonly IntPtr arrow = N.LoadCursor(IntPtr.Zero, new IntPtr(32512)), hand = N.LoadCursor(IntPtr.Zero, new IntPtr(32649)), wait = N.LoadCursor(IntPtr.Zero, new IntPtr(32514)), start = N.LoadCursor(IntPtr.Zero, new IntPtr(32650));
        static readonly int infoSize = Marshal.SizeOf(typeof(N.CURSORINFO));
        Cur Look(out N.PT p)
        {
            if (Script != null) { Probe q = Script(Clock); p = new N.PT(q.X, q.Y); return q.Cur; }
            N.CURSORINFO c = new N.CURSORINFO(); c.Size = infoSize; if (!N.GetCursorInfo(ref c)) { p = at; return Cur.Lost; }
            p = c.Pos; if (c.Flags == 2) return Cur.Touch; if (c.Flags == 0 || c.Cursor == IntPtr.Zero) return Cur.None;
            return c.Cursor == arrow ? Cur.Arrow : c.Cursor == hand ? Cur.Hand : c.Cursor == wait || c.Cursor == start ? Cur.Busy : Cur.Other;
        }

        // ------------------------------------------------------------------ the real pointer

        void Pointer(bool show, double now)
        {
            if (Script != null) { hidden = !show; return; }
            if (show == !hidden && sure && now - assertAt < 1) return; assertAt = now; sure = true; if (show && !hidden) return;      // say it again every second, in case Windows forgot
            if (N.MagShowSystemCursor(show)) hidden = !show;
        }
        void PointerBack() { if (Script == null) N.MagShowSystemCursor(true); hidden = false; sure = false; }
        public bool Hidden { get { return gone; } }

        // ------------------------------------------------------------------ typing: only the time of the last input is looked at, never the keys

        uint inputTick, suspect; double suspectAt; readonly Queue<double> keys = new Queue<double>(); double typedAt = -99; bool typing;
        void WatchTyping(double now)
        {
            if (Script != null) return; N.LASTINPUT li = new N.LASTINPUT(); li.Size = 8; if (!N.GetLastInputInfo(ref li)) return;
            if (suspect != 0 && now - suspectAt > 0.012) { if (unchecked((int)(suspect - (uint)mouseTick)) > 20) { keys.Enqueue(now); typedAt = now; } suspect = 0; }
            if (li.Time != inputTick) { inputTick = li.Time; suspect = li.Time; suspectAt = now; }
            while (keys.Count > 0 && now - keys.Peek() > 2.2) keys.Dequeue(); typing = keys.Count >= (typing ? 1 : 4);
        }

        // ------------------------------------------------------------------ one frame

        void Tick()
        {
            beats++; double now = Clock, dt = now - last; if (dt < 0.002) return; last = now;
            try { Frame(now, Math.Min(dt, 0.1)); fails = 0; }
            catch (Exception e)
            {
                Log.Write(e); PointerBack(); if (++fails > 20) { Settings.Now.On = false; gone = true; Main.L.Show(false); if (Notice != null) Notice("Your pet ran into a problem and is taking a break. You can switch it on again from the tray."); }
            }
            if (AfterFrame != null) AfterFrame(now);
        }

        bool OnScreen(double x, double y) { return N.MonitorFromPoint(new N.PT((int)x, (int)y), 0) != IntPtr.Zero; }

        void Frame(double now, double dt)
        {
            Settings g = Settings.Now; Scene sc = scene; N.PT p; Cur cur = Look(out p); if (cur != Cur.Lost) Moved(p); if (k <= 0) k = 1; WatchTyping(now);
            vx = U.Approach(vx, (ax - fx) / dt, 26, dt); vy = U.Approach(vy, (ay - fy) / dt, 26, dt); fx = ax; fy = ay; double still = now - movedAt; if (still > 0.12) vx = vy = 0;

            Species s = g.Species; Brain b = Main.B; if (b.S != s) { b.Become(s); b.Play(Clips.Wave); }
            bool follow = g.Mode == Mode.Follow, away = !g.On || sc.Away || cur == Cur.Lost || g.HideFull && sc.Full, plain = cur == Cur.Arrow || cur == Cur.Hand || cur == Cur.Busy;
            gone = away || !follow && (cur == Cur.Touch || cur == Cur.None && now - typedAt > 4);

            // stand in for the pointer, or keep out of its way?
            bool small = cur == Cur.Hand || sc.Small; double tall = 92 * g.Size / 90 * k * (small ? 0.58 : 1);
            if (cur != Cur.None) inPlace = !gone && g.Mode == Mode.Pointer && (heldInPlace && button != 0 || plain && !sc.High && OnScreen(at.X, at.Y - tall * (inPlace ? 0.55 : 0.85)));
            double zoom = follow ? 1 : inPlace ? (small && button == 0 ? 0.58 : 1) : 0.62; Main.Zoom = Math.Abs(Main.Zoom - zoom) < 0.004 ? zoom : U.Approach(Main.Zoom, zoom, 15, dt); Main.K = k;
            double ox = 0, oy = 0; if (!inPlace && !follow) Aside(g.Size, out ox, out oy);
            offX = Math.Abs(offX - ox) < 0.4 ? ox : U.Approach(offX, ox, 17, dt); offY = Math.Abs(offY - oy) < 0.4 ? oy : U.Approach(offY, oy, 17, dt);

            b.NapAfter = g.Nap; b.Chatty = g.Chatty; b.Playful = g.Playful; b.Quiet = stageNow == 1; b.Typing = g.Typing && typing && stageNow != 1; b.Busy = cur == Cur.Busy && !follow; if (sound != null) { sound.WatchMusic = g.Dance; b.Music = g.Dance && sound.Playing; }
            Main.Wear = Dressed(s, b.Music); Main.Badge = badge; bool see = Main.Show(!gone, dt);
            Company(g, now, dt, still, away);
            if (follow) { Self.Step(dt, now, at, k, g.Size, still, Toy, true); Main.K = N.ScaleAt(new N.PT((int)Main.X, (int)Main.Y)); } else { b.Motion(vx, vy); Main.X = at.X + offX; Main.Y = at.Y + offY; Self.Put(Main.X, Main.Y); }
            b.Step(dt); Prints(g, now, see, follow);

            bool badgeOn = (g.Clicks || Arena) && (button != 0 || now - showAt < 0.5) && !follow; Main.Click = badgeOn ? (button != 0 ? button : shown) : 0; Main.ClickX = -offX; Main.ClickY = -offY;
            if (see) { if (!follow) { N.PT q; if (Script == null && N.GetCursorPos(out q)) Moved(q); Main.X = at.X + offX; Main.Y = at.Y + offY; } Main.Draw(g.Size, now); placedAt = Clock; }
            Main.L.Show(see); Pointer(!(inPlace && plain && !sc.High && !gone && Main.Seen > 0.6 && Math.Abs(offX) + Math.Abs(offY) < 5 * k), now);

            Order(now, follow); if (now - coachAt > 1) { coachAt = now; Coach(g); }
            Peek n = new Peek(); n.Doing = b.Doing; n.Clip = b.Clip.Id; n.Showing = see; n.InPlace = inPlace; n.Asleep = b.Asleep; n.Hidden = hidden; n.FocusStage = stageNow; n.FocusLeft = Left; n.Rest = b.Rest; if (sound != null) { n.Volume = sound.Level; n.Muted = sound.Muted; } Now = n;
            Pace(now, dt, see, follow, zoom, ox, oy);
        }

        /// <summary>Where the pet stands when the real pointer is needed: below and to the right, or wherever there is room.</summary>
        void Aside(double size, out double x, out double y)
        {
            N.RC r = N.MonitorAt(at).Monitor; double h = size * 0.62 * 1.04 * k, w = size * 0.40 * k; x = 17 * k; y = h + 7 * k;
            if (at.Y + y > r.B - 3 * k) { y = -4 * k; x = 22 * k; }
            if (at.X + x + w > r.R) x = -x - w * 0.5;
        }

        void Pace(double now, double dt, bool see, bool follow, double zoom, double ox, double oy)
        {
            bool friend = Friend != null && Friend.A.L.Visible, toy = Toy.L.Visible, calm = Main.B.Calm && Main.Seen >= 1 && Main.Zoom == zoom && offX == ox && offY == oy && button == 0 && now - movedAt > 0.15 && !Main.B.Talking && (!follow || !Self.Moving);
            if (friend) calm &= Friend.A.B.Calm && !Friend.Moving && !Friend.A.B.Talking; if (toy) calm &= Toy.T.Resting && Math.Abs(Toy.T.SpinV) < 2; if (trail.Alive) calm = false;
            if (!see && !friend && !toy && !trail.Alive) pace = 0;
            else if (!calm) pace = Math.Max(1, (int)Math.Round(hz / 62));
            else
            {
                // breathing and blinking need few pictures, sleeping even fewer, and nobody watches closely after a while
                bool night = Main.B.Asleep && (!friend || Friend.A.B.Asleep) && !(toy && Toys.Stands(Toy.T.Kind)); pace = Math.Max(1, (int)Math.Round(hz / (night ? 10 : now - movedAt > 12 ? 16 : 21)));
            }
        }

        Wear Dressed(Species s, bool music)
        {
            Wear w = Settings.Now.WearOf(s); if (w != Wear.None) return w; if (music) return Wear.Headphones;
            int h = DateTime.Now.Hour; return Settings.Now.Nightcap && (h >= 22 || h < 6) ? Wear.Nightcap : Wear.None;
        }

        // ------------------------------------------------------------------ friend, toy and paw prints

        void Company(Settings g, double now, double dt, double still, bool away)
        {
            Species f = g.FriendSpecies; bool want = f != null && !away;
            if (want && Friend == null) { Friend = new Rover(new Actor("Pet Cursor friend", f), 92, 26); Friend.A.B.Play(Clips.Wave); }
            if (Friend != null)
            {
                Actor a = Friend.A; if (f != null && a.B.S != f) { a.B.Become(f); a.B.Play(Clips.Wave); }
                bool see = a.Show(want, dt); a.K = N.ScaleAt(new N.PT((int)a.X, (int)a.Y)); a.B.NapAfter = g.Nap * 1.2; a.B.Chatty = g.Chatty; a.B.Playful = g.Playful; a.B.Quiet = stageNow == 1; a.B.Music = Main.B.Music; a.Wear = Dressed(a.B.S, a.B.Music);
                Friend.Step(dt, now, at, k, g.Size, still, Toy, !Self.Working); a.B.Step(dt); if (see) a.Draw(g.Size, now); a.L.Show(see); if (!see && f == null) { a.Dispose(); Friend = null; }
            }
            bool toy = g.ToyOut && !away; if (g.ToyOut && !Toy.Out) Toy.Drop(g.ToyKind, at.X + 88 * k, at.Y + 24 * k); if (!g.ToyOut) Toy.Out = false;
            if (toy) { if (Toy.T.Kind != g.ToyKind && !Toy.T.Held) Toy.Drop(g.ToyKind, Toy.T.X, Toy.T.Y); Toy.Step(dt, g.Size); Toy.Draw(now); } Toy.L.Show(toy);
        }
        /// <summary>Bring the toy to the pointer.</summary>
        public void Fetch() { if (Toy.Out) Toy.Drop(Settings.Now.ToyKind, at.X + 70 * k, at.Y + 24 * k); }
        /// <summary>Greetings, tricks and naps on request.</summary>
        public void Perform(Clip c) { if (c == Clips.Sleep || c == Clips.LieDown) Main.B.Nap(); else Main.B.Play(c); Hurry(); }

        int steps; double printX, printY;
        void Prints(Settings g, double now, bool see, bool follow)
        {
            Brain b = Main.B; if (g.Prints && see && b.Steps != steps && !b.Rolling && (inPlace || follow))
            {
                double dx = Main.X - printX, dy = Main.Y - printY, u = g.Size / 90 * Main.K; if (dx * dx + dy * dy > 15 * u * 15 * u) { trail.Print(Main.X, Main.Y, b.Heading, u, Species.Mix(b.S.Accent, System.Windows.Media.Colors.Black, 0.28), now); trail.PutBelow(Main.L); printX = Main.X; printY = Main.Y; }
            }
            steps = b.Steps; trail.Step(now, see);
        }

        double orderAt; string orderWas = "";
        /// <summary>Stay above other windows, with whoever is nearest to you in front.</summary>
        void Order(double now, bool follow)
        {
            if (now - orderAt < 0.1) return; orderAt = now; List<KeyValuePair<double, Layer>> l = new List<KeyValuePair<double, Layer>>();
            if (Toy.L.Visible) l.Add(new KeyValuePair<double, Layer>(Toy.Rank, Toy.L)); if (Friend != null && Friend.A.L.Visible) l.Add(new KeyValuePair<double, Layer>(Friend.A.Y, Friend.A.L)); if (Main.L.Visible) l.Add(new KeyValuePair<double, Layer>(follow ? Main.Y + 0.5 : 1e9, Main.L)); if (l.Count == 0) return;
            l.Sort(delegate(KeyValuePair<double, Layer> a, KeyValuePair<double, Layer> b) { return a.Key.CompareTo(b.Key); }); string o = ""; foreach (KeyValuePair<double, Layer> x in l) o += x.Value.Hwnd + " ";
            if (o == orderWas && !Covered(l[l.Count - 1].Value)) return; orderWas = o; foreach (KeyValuePair<double, Layer> x in l) x.Value.Raise();
        }
        /// <summary>Is another program's window lying over the pet?</summary>
        static bool Covered(Layer top)
        {
            IntPtr h = top.Hwnd; N.RC r; for (int i = 0; i < 60; i++) { h = N.GetWindow(h, 3); if (h == IntPtr.Zero) return false; if (N.IsWindowVisible(h) && N.GetWindowRect(h, out r) && r.W > 0 && r.H > 0 && r.L < top.X + top.W && r.R > top.X && r.T < top.Y + top.H && r.B > top.Y && N.ClassOf(h) != "PetCursorLayer" && N.Band(h) <= 1) return true; }
            return false;
        }

        // ------------------------------------------------------------------ the little coach: focus timer and reminders, once a second

        double coachAt; int stageNow; DateTime until; string badge; readonly double[] active = new double[4]; int batteryTold = 101, batteryIn; string queued; DateTime queuedAt;
        TimeSpan Left { get { TimeSpan t = stageNow == 0 ? TimeSpan.Zero : until - DateTime.UtcNow; return t < TimeSpan.Zero ? TimeSpan.Zero : t; } }

        public void StartFocus(int minutes) { stageNow = 1; until = DateTime.UtcNow.AddMinutes(minutes); Speak(Main.B.S.Say(Line.FocusStart), 3.5); Badge(); }
        public void StopFocus() { stageNow = 0; badge = null; Hurry(); }
        void Badge() { TimeSpan t = Left; badge = stageNow == 0 ? null : (stageNow == 2 ? "Break " : "") + (t.TotalHours >= 1 ? ((int)t.TotalHours) + ":" + t.Minutes.ToString("00") + ":" : t.Minutes + ":") + t.Seconds.ToString("00"); }

        void Coach(Settings g)
        {
            if (stageNow != 0 && Left <= TimeSpan.Zero)
            {
                if (stageNow == 1) { stageNow = 2; until = DateTime.UtcNow.AddMinutes(g.Break); string t = Main.B.S.Say(Line.FocusEnd); Speak(t, 6); if (gone && Notice != null) Notice(t); Main.B.Play(Clips.Trick); }
                else { stageNow = 0; Speak("Break's over. Ready when you are!", 5); }
            }
            Badge(); if (queued != null && !gone) { string q = queued; queued = null; if ((DateTime.UtcNow - queuedAt).TotalMinutes < 10) Speak(q, 6); }

            // reminders count only the time you are actually at the computer, and wait until a focus round is over
            uint idle = 0; N.LASTINPUT li = new N.LASTINPUT(); li.Size = 8; if (N.GetLastInputInfo(ref li)) idle = unchecked((uint)Environment.TickCount - li.Time); bool here = idle < 120000; int[] every = { g.Water, g.Stretch, g.Eyes, g.Note.Trim() == "" ? 0 : g.NoteEvery };
            for (int i = 0; i < 4; i++)
            {
                if (every[i] <= 0) { active[i] = 0; continue; }
                if (here) active[i]++; else if (idle > 600000) active[i] = 0;
                if (active[i] < every[i] * 60 || stageNow == 1 || Main.B.Talking) continue;
                active[i] = 0; Speak(i == 3 ? g.Note.Trim() : Main.B.S.Say(i == 0 ? Line.Water : i == 1 ? Line.Stretch : Line.Eyes), 7); if (i == 1) Main.B.Play(Clips.Stretch); break;
            }
            if (g.Battery && --batteryIn <= 0)
            {
                batteryIn = 45; N.POWER w; if (N.GetSystemPowerStatus(out w) && w.Percent <= 100)
                {
                    if (w.Ac == 1) batteryTold = 101;
                    else foreach (int mark in new int[] { 5, 10, 20 }) if (w.Percent <= mark && batteryTold > mark) { batteryTold = mark; Speak(string.Format(Main.B.S.Say(Line.Battery), w.Percent), 7); break; }
                }
            }
        }

        /// <summary>Say something out loud (in a bubble). A sleeping pet wakes up for it; a hidden one saves it for later.</summary>
        public void Speak(string text, double seconds)
        {
            if (gone && Settings.Now.On) { queued = text; queuedAt = DateTime.UtcNow; return; }
            if (Main.B.Asleep) Main.B.Play(Clips.Wave); Main.B.Say(text, Math.Max(seconds, 1.6 + text.Length * 0.07)); Hurry();
        }
    }
}
