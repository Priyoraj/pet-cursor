using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>One pet on the desktop: a brain, a picture and the little window that shows it. X,Y is its front paw in real pixels.</summary>
    sealed class Actor : IDisposable
    {
        public readonly Brain B; public readonly Layer L; readonly Painter painter = new Painter(); readonly DrawOpts o = new DrawOpts();
        public double X, Y, K = 1, Zoom = 1, Seen; public Wear Wear; public string Badge;
        public int Click; public double ClickX, ClickY;            // which mouse button to show, and where the pointer is compared with the paw
        int dx, dy;

        public Actor(string name, Species s) { B = new Brain(s); L = new Layer(name, true); }

        /// <summary>Pixels per drawing unit for a pet that is `size` tall at 100% scaling.</summary>
        public double Unit(double size) { return size / 90 * K * Zoom; }

        public void Draw(double size, double now)
        {
            double u = Unit(size), dip = u / K, readable = Math.Max(1, 12 / (8.6 * dip)), z = B.BubbleScale * readable, half = 115, up = 195, down = 48;
            if (B.Pose.Bubble > 0.02 && !string.IsNullOrEmpty(B.Bubble)) { half = Math.Max(half, 48 + 72 * z); up = Math.Max(up, 114 + 64 * z); }
            double fx = Math.Max(1, 0.8 / dip), bs = Math.Max(1, 12.5 / (9.5 * dip)); if (Badge != null) down = Math.Max(down, 10 + 19 * bs); if (Click > 0) { half = Math.Max(half, Math.Abs(ClickX) / u + 60); up = Math.Max(up, Math.Abs(ClickY) / u + 40); }
            half = Math.Min(half, 420); up = Math.Min(up, 420); int w = (int)Math.Ceiling(2 * half * u), h = (int)Math.Ceiling((up + down) * u); dx = w / 2; dy = (int)Math.Ceiling(up * u);
            o.Heading = B.Heading; o.Clock = now; o.Soft = u > 1.7 ? 5 : 4; o.Bubble = B.Bubble; o.BubbleScale = z; o.FxScale = fx; o.BadgeScale = bs; o.Wear = Wear; o.Badge = Badge;
            using (DrawingContext dc = L.Open())
            {
                dc.PushTransform(new TranslateTransform(dx, dy)); dc.PushTransform(new ScaleTransform(u, u)); painter.Draw(dc, B.S, B.Pose, o); dc.Pop();
                if (Click > 0) { double s = 0.95 * K, side = Math.Cos(B.Heading) >= 0 ? 1 : -1; dc.PushTransform(new TranslateTransform(ClickX + side * 30 * K, ClickY + 16 * K)); dc.PushTransform(new ScaleTransform(s, s)); Toys.MouseBadge(dc, Click); dc.Pop(); dc.Pop(); }
                dc.Pop();
            }
            L.Present((int)Math.Round(X) - dx, (int)Math.Round(Y) - dy, w, h);
        }
        /// <summary>Follow the pointer without drawing again.</summary>
        public void Place() { L.Move((int)Math.Round(X) - dx, (int)Math.Round(Y) - dy); }

        /// <summary>Fade in or out. Returns true while there is something to see.</summary>
        public bool Show(bool on, double dt)
        {
            Seen = U.Approach(Seen, on ? 1 : 0, 16, dt); if (on && Seen > 0.97) Seen = 1; if (!on && Seen < 0.04) Seen = 0;
            byte a = (byte)Math.Round(255 * Seen); if (L.Visible) L.Fade(a); else L.Alpha = a; return Seen > 0;
        }
        public void Dispose() { L.Dispose(); }
    }

    /// <summary>A pet that moves on its own feet: it keeps you company, chases what you throw and brings it back.</summary>
    sealed class Rover
    {
        enum Job { Stay, Fetch, Bring, Tree }
        public readonly Actor A; public readonly Walker W = new Walker(); readonly double gap, drop; double side = 1, since; Job job; bool placed, going;
        public Rover(Actor a, double gap, double drop) { A = a; this.gap = gap; this.drop = drop; }
        public bool Moving { get { return Math.Abs(W.VX) + Math.Abs(W.VY) > 1; } }
        public bool Working { get { return job == Job.Fetch || job == Job.Bring; } }
        public void Put(double x, double y) { W.X = x; W.Y = y; W.VX = W.VY = 0; placed = true; }

        /// <summary>k = display scaling, size = pet height, still = seconds since the pointer last moved.</summary>
        public void Step(double dt, double now, N.PT ptr, double k, double size, double still, ToyBox toy, bool mayFetch)
        {
            if (!placed) Put(ptr.X + side * gap * k, ptr.Y + drop * k);
            Brain b = A.B; double top = 760 * b.S.Pep, dx = W.X - ptr.X; if (Math.Abs(dx) > 24 * k) side = Math.Sign(dx);
            ToyBody t = toy != null && toy.Out ? toy.T : null;
            if (t == null || t.Held) { if (job != Job.Stay) { if (t != null) t.Carried = false; job = Job.Stay; } }
            else if (mayFetch && job == Job.Stay && toy.Thrown > since && now - toy.Thrown < 12) { since = now; job = Toys.Stands(t.Kind) ? Job.Tree : Job.Fetch; }

            double tx, ty, stop = 3; double speed = top;
            switch (job)
            {
                case Job.Fetch:
                    tx = t.X; ty = t.Y + 4 * k; stop = 8; speed = top * 1.25;
                    if (Far(tx, ty) < 24 * k && t.Z < 12 && Math.Abs(t.VX) + Math.Abs(t.VY) < 700 * k) { t.Carried = true; t.VX = t.VY = 0; job = Job.Bring; since = now; }
                    else if (now - since > 14) job = Job.Stay;
                    break;
                case Job.Bring:
                    Beside(ptr, k, size, out tx, out ty); speed = top * 0.9; InMouth(toy, k, size);
                    if (Far(tx, ty) < 9 * k || now - since > 12) { t.Carried = false; t.Z = 0.2 * size; t.VZ = 30; toy.Lift = 0; toy.Settled(); job = Job.Stay; since = now; b.Play(b.S.Dog ? Clips.Trick : Clips.Purr); }
                    break;
                case Job.Tree:
                    // sit down next to it and have a munch
                    tx = t.X + (W.X < t.X ? -1 : 1) * 0.42 * size * k; ty = t.Y + 5 * k; if (now - since > 16) job = Job.Stay; break;
                default:
                    Beside(ptr, k, size, out tx, out ty); double d = Far(tx, ty); if (d > 150 * k || still > 0.4) going = true; if (going && d < 6 * k) going = false; if (!going) { tx = W.X; ty = W.Y; } break;
            }
            W.Step(tx, ty, stop, speed, dt, k); b.Motion(W.VX / k, W.VY / k); A.X = W.X; A.Y = W.Y;
        }
        /// <summary>Hold the toy where the mouth is, whichever way the pet is facing.</summary>
        void InMouth(ToyBox toy, double k, double size)
        {
            Species s = A.B.S; double u = size / 90 * s.Scale, x = s.HeadX + (s.MuzRx > 0 ? s.MuzX + s.MuzRx * 0.7 : s.HeadRx * 0.9) - s.Hot, z = s.HeadZ - s.HeadLow - s.HeadRz * 0.95, c = Math.Cos(A.B.Heading), n = Math.Sin(A.B.Heading);
            toy.T.X = W.X + c * x * u * k; toy.T.Y = W.Y + n * x * u * k * Cam.Sin; toy.Lift = z * u * Cam.Cos; toy.Rank = W.Y + (n < -0.3 ? -1 : 1);
        }
        double Far(double x, double y) { double dx = x - W.X, dy = y - W.Y; return Math.Sqrt(dx * dx + dy * dy); }
        /// <summary>A place next to the pointer that is on the screen.</summary>
        void Beside(N.PT ptr, double k, double size, out double x, out double y)
        {
            N.RC r = N.MonitorAt(ptr).Work; x = ptr.X + side * gap * k; if (x < r.L + 34 * k || x > r.R - 34 * k) x = ptr.X - side * gap * k;
            x = U.Clamp(x, r.L + 34 * k, Math.Max(r.L + 34 * k, r.R - 34 * k)); y = U.Clamp(ptr.Y + drop * k, r.T + size * 1.05 * k, Math.Max(r.T + size * 1.05 * k, r.B - 8 * k));
        }
    }

    /// <summary>The toy on the desktop. Drag it, throw it, or right-click it for a menu.</summary>
    sealed class ToyBox : IDisposable
    {
        public readonly ToyBody T = new ToyBody(); public readonly Layer L; public bool Out; public double Lift, Thrown = -99, K = 1, Rank; public Action Menu; public Func<double> Clock;
        double u = 1, gx, gy, drawnSpin = -1e9, drawnZ, drawnAt; int dx, dy; bool dirty = true; readonly List<double[]> path = new List<double[]>();

        public ToyBox() { L = new Layer("Pet Cursor toy", false); L.OnMessage = Message; }

        bool Message(int m, IntPtr w, IntPtr l, out IntPtr r)
        {
            r = IntPtr.Zero; N.PT p;
            switch (m)
            {
                case 0x20: N.SetCursor(N.LoadCursor(IntPtr.Zero, new IntPtr(32512))); r = new IntPtr(1); return true;
                case 0x201: case 0x203: N.GetCursorPos(out p); Grab(p.X, p.Y); N.SetCapture(L.Hwnd); return true;
                case 0x200: if (T.Held) { N.GetCursorPos(out p); Drag(p.X, p.Y); } return true;
                case 0x202: if (T.Held) { N.ReleaseCapture(); LetGo(); } return true;
                case 0x215: if (T.Held) LetGo(); return false;
                case 0x205: if (Menu != null) Menu(); return true;
            }
            return false;
        }
        public void Grab(double x, double y) { gx = T.X - x; gy = T.Y - y; T.Held = true; T.Carried = false; T.VX = T.VY = 0; Lift = 0; path.Clear(); Drag(x, y); }
        public void Drag(double x, double y)
        {
            T.X = x + gx; T.Y = y + gy; double now = Clock(); path.Add(new double[] { now, x, y }); while (path.Count > 1 && now - path[0][0] > 0.09) path.RemoveAt(0); Place();
        }
        public void LetGo()
        {
            double now = Clock(), vx = 0, vy = 0; while (path.Count > 0 && now - path[0][0] > 0.12) path.RemoveAt(0);
            if (path.Count > 1) { double[] a = path[0], b = path[path.Count - 1]; double t = Math.Max(0.008, b[0] - a[0]); vx = (b[1] - a[1]) / t; vy = (b[2] - a[2]) / t; }
            T.Throw(vx, vy, K); if (Math.Sqrt(vx * vx + vy * vy) > 260 * K || Toys.Stands(T.Kind)) Thrown = now;
        }
        /// <summary>The pet has just put it down, so do not fetch it again.</summary>
        public void Settled() { Thrown = -99; }

        /// <summary>Drop a toy onto the desktop from a little height.</summary>
        public void Drop(ToyKind kind, double x, double y) { T.Kind = kind; T.X = x; T.Y = y; T.Z = 110; T.VZ = 0; T.VX = T.VY = 0; T.Spin = T.SpinV = 0; T.Held = T.Carried = false; Thrown = -99; Lift = 0; Out = dirty = true; }

        static bool OnScreen(double x, double y) { N.PT p = new N.PT((int)x, (int)y); return N.MonitorFromPoint(p, 0) != IntPtr.Zero && N.MonitorAt(p).Work.Has(p.X, p.Y); }

        public void Step(double dt, double size)
        {
            K = N.ScaleAt(new N.PT((int)T.X, (int)T.Y)); double nu = size / 90 * 1.1 * K; if (Math.Abs(nu - u) > 1e-6) { u = nu; dirty = true; }
            T.Step(dt, K, Toys.Reach(T.Kind) * u, OnScreen);
            if (!T.Carried) Rank = T.Y + (Toys.Stands(T.Kind) ? 0 : 9 * K);
            // screens can be unplugged while a toy lies on them
            if (!T.Held && !T.Carried && T.Resting && N.MonitorFromPoint(new N.PT((int)T.X, (int)T.Y), 0) == IntPtr.Zero) { N.PT p; N.GetCursorPos(out p); T.X = p.X + 60 * K; T.Y = p.Y + 30 * K; }
        }
        /// <summary>Only drawn again when it has turned, bounced or swayed.</summary>
        public void Draw(double now)
        {
            bool tree = Toys.Stands(T.Kind); double z = T.Z + Lift, uz = z / (u / K); bool sway = tree && now - drawnAt > (Math.Abs(T.SpinV) > 3 || T.Held ? 0.012 : 0.06);
            if (!dirty && !sway && Math.Abs(T.Spin - drawnSpin) < 0.4 && Math.Abs(uz - drawnZ) < 0.3) { Place(); return; }
            dirty = false; drawnSpin = T.Spin; drawnZ = uz; drawnAt = now; double half = tree ? 104 : 27, up = (tree ? 168 : 24) + uz, down = tree ? 18 : 25; if (up > 300) up = 300;
            int w = (int)Math.Ceiling(2 * half * u), h = (int)Math.Ceiling((up + down) * u); dx = w / 2; dy = (int)Math.Ceiling(up * u);
            using (DrawingContext dc = L.Open()) { dc.PushTransform(new TranslateTransform(dx, dy)); dc.PushTransform(new ScaleTransform(u, u)); Toys.Draw(dc, T.Kind, T.Spin, uz, true, now); dc.Pop(); dc.Pop(); }
            L.Present((int)Math.Round(T.X) - dx, (int)Math.Round(T.Y) - dy, w, h);
        }
        void Place() { L.Move((int)Math.Round(T.X) - dx, (int)Math.Round(T.Y) - dy); }
        public void Dispose() { L.Dispose(); }
    }

    /// <summary>Paw prints that stay behind for two seconds.</summary>
    sealed class Trail : IDisposable
    {
        const int Count = 14; const double Life = 2.2; readonly Layer[] pool = new Layer[Count]; readonly double[] born = new double[Count]; int next; bool left;
        public bool Alive { get; private set; }

        public void Print(double x, double y, double heading, double u, Color c, double now)
        {
            Layer l = pool[next]; if (l == null) l = pool[next] = new Layer("Pet Cursor print", true); born[next] = now; next = (next + 1) % Count; left = !left; double s = left ? -5 : 5; x += -Math.Sin(heading) * s * u; y += Math.Cos(heading) * s * u * 0.6;
            int w = (int)Math.Ceiling(17 * u); l.Alpha = 0;
            using (DrawingContext dc = l.Open()) { dc.PushTransform(new TranslateTransform(w / 2.0, w / 2.0)); dc.PushTransform(new ScaleTransform(u * 0.78, u * 0.60)); dc.PushTransform(new RotateTransform(heading / U.Rad + 90)); Toys.Print(dc, c); dc.Pop(); dc.Pop(); dc.Pop(); }
            l.Present((int)Math.Round(x) - w / 2, (int)Math.Round(y) - w / 2, w, w); l.Show(true); Alive = true;
        }
        public void Step(double now, bool visible)
        {
            if (!Alive) return; Alive = false;
            for (int i = 0; i < Count; i++)
            {
                Layer l = pool[i]; if (l == null || !l.Visible) continue; double age = (now - born[i]) / Life; if (age >= 1 || !visible) { l.Show(false); continue; }
                Alive = true; l.Fade((byte)(225 * Math.Min(1, Math.Min(age * 12, (1 - age) * 2.2))));
            }
        }
        public void PutBelow(Layer top) { foreach (Layer l in pool) if (l != null && l.Visible) l.PutBelow(top); }
        public void Dispose() { foreach (Layer l in pool) if (l != null) l.Dispose(); }
    }
}
