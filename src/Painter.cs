using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    enum Wear { None, Santa, Party, Crown, Ribbon, Scarf, Shades, Flower, Headphones, Nightcap }

    sealed class DrawOpts
    {
        public double Heading = 130 * U.Rad;
        public bool Bones, Shadow = true, Outline = true;
        public bool Centre;                      // spin around the middle instead of the front paws
        public int Soft = 5;                     // shadow layers: more = smoother, for big pictures
        public double OutlineW = 3.0;
        public double Clock;                     // seconds, drives the floating effects
        public string Bubble; public double BubbleScale = 1, FxScale = 1, BadgeScale = 1;
        public Wear Wear = Wear.None;
        public double Alpha = 1;
        public string Badge;                     // small label under the pet (focus timer)
    }

    /// <summary>Colour helpers and cached, frozen brushes. The window and the live pet draw on different threads, hence the locks.</summary>
    static class Ink
    {
        static readonly Dictionary<Color, Brush> solid = new Dictionary<Color, Brush>(), body = new Dictionary<Color, Brush>(), round = new Dictionary<Color, Brush>();
        static readonly Dictionary<long, Pen> pens = new Dictionary<long, Pen>();

        public static Color Light(Color c, double t) { return Species.Mix(c, Color.FromArgb(c.A, 255, 255, 255), t); }
        public static Color Dark(Color c, double t) { return Species.Mix(c, Color.FromArgb(c.A, 40, 18, 30), t); }
        public static Color A(Color c, double a) { return Color.FromArgb((byte)(255 * U.Clamp01(a)), c.R, c.G, c.B); }

        public static Brush Solid(Color c)
        {
            Brush b; lock (solid)
            {
                if (solid.TryGetValue(c, out b)) return b;
                if (solid.Count > 4000) solid.Clear();
                b = new SolidColorBrush(c); b.Freeze(); solid[c] = b; return b;
            }
        }
        /// <summary>Gentle top-to-bottom shading shared by all body parts, so parts of one colour melt together.</summary>
        public static Brush Body(Color c)
        {
            Brush b; lock (body) if (body.TryGetValue(c, out b)) return b;
            LinearGradientBrush g = new LinearGradientBrush(); g.MappingMode = BrushMappingMode.Absolute; g.StartPoint = new Point(0, -62); g.EndPoint = new Point(0, 6);
            g.GradientStops.Add(new GradientStop(Light(c, 0.13), 0)); g.GradientStops.Add(new GradientStop(c, 0.5)); g.GradientStops.Add(new GradientStop(Dark(c, 0.15), 1));
            g.Freeze(); lock (body) body[c] = g; return g;
        }
        /// <summary>Soft ball shading for heads.</summary>
        public static Brush Round(Color c)
        {
            Brush b; lock (round) if (round.TryGetValue(c, out b)) return b;
            RadialGradientBrush g = new RadialGradientBrush(); g.Center = new Point(0.44, 0.38); g.GradientOrigin = new Point(0.38, 0.24); g.RadiusX = 0.74; g.RadiusY = 0.78;
            g.GradientStops.Add(new GradientStop(Light(c, 0.20), 0)); g.GradientStops.Add(new GradientStop(c, 0.55)); g.GradientStops.Add(new GradientStop(Dark(c, 0.13), 1));
            g.Freeze(); lock (round) round[c] = g; return g;
        }
        public static Pen Line(Color c, double w)
        {
            long key = ((long)c.A << 24 | (long)c.R << 16 | (long)c.G << 8 | c.B) << 20 | (long)Math.Min(1000000, Math.Max(0, w * 100));
            Pen p; lock (pens) if (pens.TryGetValue(key, out p)) return p;
            p = new Pen(Solid(c), w); p.StartLineCap = p.EndLineCap = PenLineCap.Round; p.LineJoin = PenLineJoin.Round; p.Freeze();
            lock (pens) { if (pens.Count > 3000) pens.Clear(); pens[key] = p; } return p;
        }
    }

    /// <summary>A building block of a silhouette: a tapered capsule between two spheres, an ellipsoid, or a triangle filler.</summary>
    struct Prim
    {
        public int K; public V3 A, B, C; public double Ra, Rb;
        public static Prim Cap(V3 a, double ra, V3 b, double rb) { Prim p = new Prim(); p.K = 0; p.A = a; p.Ra = ra; p.B = b; p.Rb = rb; return p; }
        public static Prim Dot(V3 a, double r) { return Cap(a, r, a, r); }
        /// <summary>Ellipsoid: centre plus its three world-space semi-axes packed as a Ball3.</summary>
        public Ball3 E;
        public static Prim Egg(Ball3 e) { Prim p = new Prim(); p.K = 1; p.E = e; p.A = e.C; return p; }
        public static Prim Tri(V3 a, V3 b, V3 c) { Prim p = new Prim(); p.K = 2; p.A = a; p.B = b; p.C = c; return p; }
    }

    delegate void Deco(DrawingContext dc, Geometry g);

    sealed class Part
    {
        public readonly List<Prim> P = new List<Prim>(8);
        public Brush Fill; public double Depth; public int Seq; public Deco After;
        public int CreaseFrom = -1;              // first prim that gets a thin contour line against what is behind it
        public Color CreaseC; public double CreaseW = 0.7;
        public bool NoShadow;
    }

    static class Shapes
    {
        public static StreamGeometry Build(List<Prim> ps, double grow, int from)
        {
            StreamGeometry g = new StreamGeometry(); g.FillRule = FillRule.Nonzero;
            using (StreamGeometryContext x = g.Open()) for (int i = from; i < ps.Count; i++) Emit(x, ps[i], grow);
            g.Freeze(); return g;
        }
        public static StreamGeometry BuildAll(List<Part> parts, double grow)
        {
            StreamGeometry g = new StreamGeometry(); g.FillRule = FillRule.Nonzero;
            using (StreamGeometryContext x = g.Open()) foreach (Part p in parts) for (int i = 0; i < p.P.Count; i++) Emit(x, p.P[i], grow);
            g.Freeze(); return g;
        }
        /// <summary>The union of everything squashed onto the floor along the light direction.</summary>
        public static StreamGeometry BuildShadow(List<Part> parts, double grow)
        {
            StreamGeometry g = new StreamGeometry(); g.FillRule = FillRule.Nonzero;
            using (StreamGeometryContext x = g.Open())
                foreach (Part p in parts)
                {
                    if (p.NoShadow) continue;
                    foreach (Prim q in p.P)
                    {
                        if (q.K == 0) Hull(x, Floor(q.A), q.Ra + grow, Floor(q.B), q.Rb + grow);
                        else if (q.K == 1) Circle(x, Floor(q.A), (q.E.R.X + q.E.R.Y) * 0.5 + grow);
                    }
                }
            g.Freeze(); return g;
        }
        static Point Floor(V3 w) { return new Point(w.X + w.Z * 0.20, w.Y - w.Z * 0.10); }

        static void Emit(StreamGeometryContext x, Prim p, double grow)
        {
            if (p.K == 0) Hull(x, Cam.P(p.A), p.Ra + grow, Cam.P(p.B), p.Rb + grow);
            else if (p.K == 1) Egg(x, p.E, grow);
            else
            {
                Point a = Cam.P(p.A), b = Cam.P(p.B), c = Cam.P(p.C);
                double area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                x.BeginFigure(a, true, true); x.LineTo(area < 0 ? b : c, false, false); x.LineTo(area < 0 ? c : b, false, false);
            }
        }

        /// <summary>Outline of two circles and everything between them (always wound the same way so shapes merge).</summary>
        public static void Hull(StreamGeometryContext g, Point a, double ra, Point b, double rb)
        {
            ra = Math.Max(0, ra); rb = Math.Max(0, rb); double dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= Math.Abs(ra - rb) + 1e-4) { if (ra >= rb) Circle(g, a, ra); else Circle(g, b, rb); return; }
            double ux = dx / d, uy = dy / d, c = (ra - rb) / d, s = Math.Sqrt(Math.Max(0, 1 - c * c));
            double px = ux * c - uy * s, py = uy * c + ux * s, qx = ux * c + uy * s, qy = uy * c - ux * s;
            g.BeginFigure(new Point(a.X + px * ra, a.Y + py * ra), true, true);
            g.LineTo(new Point(b.X + px * rb, b.Y + py * rb), true, true);
            g.ArcTo(new Point(b.X + qx * rb, b.Y + qy * rb), new Size(rb, rb), 0, rb > ra, SweepDirection.Counterclockwise, true, true);
            g.LineTo(new Point(a.X + qx * ra, a.Y + qy * ra), true, true);
            g.ArcTo(new Point(a.X + px * ra, a.Y + py * ra), new Size(ra, ra), 0, ra > rb, SweepDirection.Counterclockwise, true, true);
        }
        public static void Circle(StreamGeometryContext g, Point c, double r)
        {
            if (r <= 0) return;
            g.BeginFigure(new Point(c.X + r, c.Y), true, true);
            g.ArcTo(new Point(c.X - r, c.Y), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);
            g.ArcTo(new Point(c.X + r, c.Y), new Size(r, r), 0, false, SweepDirection.Counterclockwise, true, true);
        }

        /// <summary>Exact silhouette ellipse of a rotated ellipsoid.</summary>
        static void Egg(StreamGeometryContext g, Ball3 e, double grow)
        {
            Vector k1 = Cam.D(e.M.Mul(new V3(e.R.X, 0, 0))), k2 = Cam.D(e.M.Mul(new V3(0, e.R.Y, 0))), k3 = Cam.D(e.M.Mul(new V3(0, 0, e.R.Z)));
            double a = k1.X * k1.X + k2.X * k2.X + k3.X * k3.X, d = k1.Y * k1.Y + k2.Y * k2.Y + k3.Y * k3.Y, b = k1.X * k1.Y + k2.X * k2.Y + k3.X * k3.Y;
            double m = (a + d) / 2, q = Math.Sqrt((a - d) * (a - d) / 4 + b * b), r1 = Math.Sqrt(m + q) + grow, r2 = Math.Sqrt(Math.Max(1e-6, m - q)) + grow, ph = 0.5 * Math.Atan2(2 * b, a - d);
            Point c = Cam.P(e.C); double co = Math.Cos(ph), si = Math.Sin(ph), kap = 0.5522847;
            for (int i = 0; i < 4; i++)
            {
                double t0 = -i * Math.PI / 2, t1 = t0 - Math.PI / 2;
                Point p0 = EP(c, co, si, r1, r2, t0), p1 = EP(c, co, si, r1, r2, t1); Vector d0 = ED(co, si, r1, r2, t0), d1 = ED(co, si, r1, r2, t1);
                if (i == 0) g.BeginFigure(p0, true, true);
                g.BezierTo(p0 - d0 * kap, p1 + d1 * kap, p1, true, true);
            }
        }
        static Point EP(Point c, double co, double si, double a, double b, double t) { double x = a * Math.Cos(t), y = b * Math.Sin(t); return new Point(c.X + x * co - y * si, c.Y + x * si + y * co); }
        static Vector ED(double co, double si, double a, double b, double t) { double x = -a * Math.Sin(t), y = b * Math.Cos(t); return new Vector(x * co - y * si, x * si + y * co); }

        public static StreamGeometry Poly(IList<Point> pts, bool closed)
        {
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext x = g.Open()) { x.BeginFigure(pts[0], closed, closed); for (int i = 1; i < pts.Count; i++) x.LineTo(pts[i], true, true); }
            g.Freeze(); return g;
        }
        public static Geometry Path(string s) { Geometry g = Geometry.Parse(s); g.Freeze(); return g; }
    }

    /// <summary>Draws a posed pet. Units: the pet is about 90 units tall; (0,0) is the pointer tip on the floor.</summary>
    sealed class Painter
    {
        readonly List<Part> parts = new List<Part>(24);
        Species s; Pose p; Skel k; DrawOpts o;

        static readonly Brush White = Ink.Solid(Color.FromRgb(255, 255, 253));

        public Skel Draw(DrawingContext dc, Species sp, Pose pose, DrawOpts opts)
        {
            s = sp; p = pose; o = opts; parts.Clear();
            k = Skel.Build(s, p, o.Heading, o.Centre);
            AddTail(); AddLegs(); AddTorso(); AddHead(); Wardrobe.Add(this, s, p, k, o.Wear, parts); Props.Add(s, p, k, o, parts);
            for (int i = 0; i < parts.Count; i++) parts[i].Seq = i;
            parts.Sort(delegate(Part a, Part b) { int c = a.Depth.CompareTo(b.Depth); return c != 0 ? c : a.Seq.CompareTo(b.Seq); });

            bool scaled = Math.Abs(s.Scale - 1) > 1e-3; if (scaled) dc.PushTransform(new ScaleTransform(s.Scale, s.Scale));
            if (o.Alpha < 0.999) dc.PushOpacity(o.Alpha);
            if (o.Shadow)
            {
                dc.PushTransform(FloorTx);
                int n = Math.Max(3, o.Soft); Brush sh = Ink.Solid(Color.FromArgb((byte)Math.Max(2, Math.Round(255 * (1 - Math.Pow(0.785, 1.0 / n)))), 20, 18, 34));
                for (int i = 0; i < n; i++) dc.DrawGeometry(sh, null, Shapes.BuildShadow(parts, 5.6 - i * 7.6 / (n - 1)));
                dc.Pop();
            }
            if (o.Outline) dc.DrawGeometry(White, null, Shapes.BuildAll(parts, o.OutlineW / s.Scale));
            if (s.Contour) dc.DrawGeometry(Ink.Solid(s.Ink), null, Shapes.BuildAll(parts, 0.72));
            foreach (Part q in parts)
            {
                if (q.CreaseFrom >= 0) dc.DrawGeometry(Ink.Solid(q.CreaseC), null, Shapes.Build(q.P, q.CreaseW, q.CreaseFrom));
                StreamGeometry g = Shapes.Build(q.P, 0, 0);
                dc.DrawGeometry(q.Fill, null, g);
                if (q.After != null) q.After(dc, g);
            }
            if (o.Bones) DrawBones(dc);
            Fx.Draw(dc, s, p, k, o);
            if (o.Alpha < 0.999) dc.Pop();
            if (scaled) dc.Pop();
            return k;
        }
        static readonly Transform FloorTx = Frozen(new ScaleTransform(1, Cam.Sin));
        static Transform Frozen(Transform t) { t.Freeze(); return t; }

        Part New(Brush fill, double depth) { Part q = new Part(); q.Fill = fill; q.Depth = depth; q.CreaseC = s.Crease; parts.Add(q); return q; }
        static double Key(V3 w) { return w.Y + 0.12 * w.Z; }
        bool Away { get { return k.R.Mul(new V3(1, 0, 0)).Dot(Cam.View) < -0.05; } }
        /// <summary>The chest normally sorts by depth, but tucks under a raised head when we look from behind.</summary>
        double ForeKey { get { double c = Key(k.Chest) - 1.5; return k.Head.C.Z - k.Chest.Z > 14 ? Math.Min(c, Key(k.Head.C) + 1.5) : c; } }

        static void Chain(List<Prim> l, V3[] c, double[] r, int n) { for (int i = 0; i < n - 1; i++) l.Add(Prim.Cap(c[i], r[i], c[i + 1], r[i + 1])); }
        static double L3(double a, double b, double c, double t) { return a * (1 - t) * (1 - 2 * t) + b * 4 * t * (1 - t) + c * t * (2 * t - 1); }
        static V3 L3(V3 a, V3 b, V3 c, double t) { return a * ((1 - t) * (1 - 2 * t)) + b * (4 * t * (1 - t)) + c * (t * (2 * t - 1)); }

        // ---------------------------------------------------------------- tail
        void AddTail()
        {
            bool blob = s.Tail == TailKind.Puff || s.Tail == TailKind.Stub;
            int n = Skel.TailN; V3 a = k.Tail[0], m = k.Tail[n / 2];
            Part q = New(Ink.Body(s.TailC), blob ? k.Hip.Y + (k.Tail[0].Y - k.Hip.Y) * 0.6 : Key(new V3(0, (a.Y + m.Y) * 0.5, a.Z)) - 1.0);
            if (blob) { q.P.Add(Prim.Dot(a, k.TailR[0])); q.CreaseFrom = 0; if (s.Tail == TailKind.Puff) q.CreaseC = Species.Mix(s.TailC, s.Ink, 0.45); return; }
            Chain(q.P, k.Tail, k.TailR, n);
            if (s.Tail == TailKind.Bushy || s.Tail == TailKind.Curl || s.Tail == TailKind.Plume) q.CreaseFrom = 1;
            if (s.Stripes || s.HasTailTip) q.After = delegate(DrawingContext dc, Geometry g)
            {
                dc.PushClip(g);
                if (s.Stripes) for (int i = 3; i < n; i += 2) Band(dc, i, 0.34, s.StripeC);
                if (s.HasTailTip) Tip(dc, s.TailTip);
                dc.Pop();
            };
        }
        void Band(DrawingContext dc, int i, double len, Color c)
        {
            Point a = Cam.P(k.Tail[i - 1]), b = Cam.P(k.Tail[i]); Vector d = b - a; if (d.Length < 0.3) return;
            Point m = a + d * (1 - len), e = a + d * 1.0; Vector nn = new Vector(-d.Y, d.X); nn.Normalize(); nn *= k.TailR[i] * 1.5;
            dc.DrawGeometry(Ink.Body(c), null, Shapes.Poly(new Point[] { m + nn, e + nn, e - nn, m - nn }, true));
        }
        void Tip(DrawingContext dc, Color c)
        {
            int n = Skel.TailN, i0 = s.Tail == TailKind.Bushy ? 6 : 7;
            List<Prim> l = new List<Prim>(); for (int i = i0; i < n - 1; i++) l.Add(Prim.Cap(k.Tail[i], k.TailR[i], k.Tail[i + 1], k.TailR[i + 1]));
            // zig-zag edge, like brushed fur
            Point a = Cam.P(k.Tail[i0 - 1]), b = Cam.P(k.Tail[i0]); Vector d = b - a; double r = k.TailR[i0];
            dc.DrawGeometry(Ink.Body(c), null, Shapes.Build(l, 0.2, 0));
            if (d.Length > 0.5)
            {
                d.Normalize(); Vector nn = new Vector(-d.Y, d.X); Point[] z = new Point[9];
                for (int i = 0; i < 7; i++) z[i] = b + nn * (r * (1 - i / 3.0)) - d * ((i % 2 == 1) ? 3.2 : -0.5);
                z[7] = b - nn * r + d * r; z[8] = b + nn * r + d * r;
                dc.DrawGeometry(Ink.Body(c), null, Shapes.Poly(z, true));
            }
        }

        // ---------------------------------------------------------------- legs
        void AddLegs()
        {
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; V3[] j = k.Leg[i];
                double r0 = front ? s.LegR * 1.22 : s.ThighR, r1 = s.LegR * (front ? 1.02 : 1.1), r2 = s.PawR;
                Part q = New(Ink.Body(s.Leg), 0); q.Depth = Key((j[0] * 0.35 + j[2] * 0.65)); if (front && Away) q.Depth = Math.Min(q.Depth, ForeKey - 0.3);
                if (front && k.Head.C.Z < s.HeadRz * 1.25 && k.R.Mul(new V3(0, 0, 1)).Z > 0.5) q.Depth = Math.Min(q.Depth, Key(k.Head.C) + 1.7);
                if (front && p.Item == PropKind.Laptop && p.Prop > 0.4) q.Depth = Math.Max(ForeKey + 0.2, Math.Min(q.Depth, Key(k.Head.C) + 1.7));          // typing: arms come out from under the chin
                V3[] c = new V3[6]; double[] r = new double[6];
                for (int n = 0; n < 5; n++) { double t = n / 4.0; c[n] = L3(j[0], j[1], j[2], t); r[n] = L3(r0, r1, r2, t); }
                c[5] = j[3]; r[5] = s.PawR * (front ? 0.92 : 0.94);
                Chain(q.P, c, r, 6);
                q.CreaseFrom = front ? 1 : 1; q.CreaseW = 0.62;
                int leg = i; bool sock = s.HasSock && s.Sock != s.Leg, sole = !front && Math.Abs(p.ToeUp) > 0.4;
                if (sock || sole || s.LegSpots) q.After = delegate(DrawingContext dc, Geometry g)
                {
                    if (sock)
                    {
                        List<Prim> l = new List<Prim>(); V3 cut = V3.Lerp(c[3], c[4], 0.15); l.Add(Prim.Cap(cut, r[3] * 1.02, c[4], r[4] + 0.2)); l.Add(Prim.Cap(c[4], r[4] + 0.2, c[5], r[5] + 0.2));
                        dc.PushClip(g); dc.DrawGeometry(Ink.Body(s.Sock), null, Shapes.Build(l, 0, 0)); dc.Pop();
                    }
                    if (s.LegSpots) Spots(dc, g, c, r, leg);
                    if (sole) Sole(dc, j);
                };
            }
        }
        static readonly double[,] spotAt = { { 1, 0.3, 0.2, 1 }, { 2, 0.5, 1, 0.3 }, { 3, 0.4, -0.6, 0.8 }, { 1, 0.8, -1, 0.1 } };      // link, along it, forward, sideways
        void Spots(DrawingContext dc, Geometry g, V3[] c, double[] r, int leg)
        {
            dc.PushClip(g); double sd = leg % 2 == 0 ? -1 : 1;
            for (int n = 0; n < 4; n++)
            {
                int m = (int)spotAt[n, 0]; V3 d = k.R.Mul(new V3(spotAt[n, 2] * (leg < 2 ? 1 : -1), sd * spotAt[n, 3], 0)).Norm; double f = d.Dot(Cam.View);
                if (f > 0.05) dc.DrawEllipse(Ink.Body(s.StripeC), null, Cam.P(V3.Lerp(c[m], c[m + 1], spotAt[n, 1]) + d * (r[m] * 0.85)), 1.9 * Math.Max(0.35, f), 1.9);
            }
            dc.Pop();
        }
        /// <summary>Soft pads under a foot that is turned towards us.</summary>
        void Sole(DrawingContext dc, V3[] j)
        {
            V3 z = (j[3] - j[2]).Norm, n = k.R.Mul(p.ToeUp > 0 ? new V3(1, 0, 0) : new V3(-0.25, 0, 1)); n = (n - z * n.Dot(z)).Norm; double r = s.PawR; Matrix m;
            if (new Ball3(V3.Lerp(j[2], j[3], 0.45), M3.Axes(n, z.Cross(n), z), new V3(r, r, r)).Frame(0, 0, out m) < 0.2) return;
            Brush b = Ink.Solid(s.Pad); dc.PushTransform(new MatrixTransform(m)); dc.DrawEllipse(b, null, new Point(0, r * 0.26), r * 0.50, r * 0.40);
            for (int i = -1; i <= 1; i++) dc.DrawEllipse(b, null, new Point(i * r * 0.50, r * (i == 0 ? -0.62 : -0.40)), r * 0.19, r * 0.21); dc.Pop();
        }

        // ---------------------------------------------------------------- torso
        void AddTorso()
        {
            // two overlapping halves, so legs can tuck in between them correctly
            const int N = 9; V3[] c = new V3[N]; double[] r = new double[N];
            for (int i = 0; i < N; i++) { double t = i / (N - 1.0); c[i] = L3(k.Hip, k.Mid, k.Chest, t); r[i] = L3(k.HipR, k.MidR, k.ChestR, t); }
            Part rear = New(Ink.Body(s.Body), Key(k.Hip) - 1.5); for (int i = 0; i < 5; i++) rear.P.Add(Prim.Cap(c[i], r[i], c[i + 1], r[i + 1]));
            Part fore = New(Ink.Body(s.Body), ForeKey); for (int i = 4; i < N - 1; i++) fore.P.Add(Prim.Cap(c[i], r[i], c[i + 1], r[i + 1]));
            // neck
            V3 nk = V3.Lerp(k.Chest, k.Head.C, 0.62); for (int i = 0; i < 3; i++) { double t0 = i / 3.0, t1 = (i + 1) / 3.0; fore.P.Add(Prim.Cap(V3.Lerp(k.Chest, nk, t0), U.Lerp(k.ChestR * 0.97, s.NeckR, U.Smooth(t0)), V3.Lerp(k.Chest, nk, t1), U.Lerp(k.ChestR * 0.97, s.NeckR, U.Smooth(t1)))); }
            Deco d = delegate(DrawingContext dc, Geometry g) { dc.PushClip(g); TorsoMarks(dc); dc.Pop(); };
            rear.After = d; fore.After = delegate(DrawingContext dc, Geometry g) { d(dc, g); if (s.Collar && o.Wear != Wear.Scarf) DrawCollar(dc, s.CollarC, true); };
            if (s.ChestFur > 0) AddBib();
            if (s.Bow && o.Wear != Wear.Scarf) AddBow();
            if (s.Bandana && o.Wear != Wear.Scarf) AddBandana(s.BandanaC);
        }

        static readonly double[,] bib = { { -60, 28, 3.6 }, { 60, 28, 3.6 }, { -36, 9, 4.2 }, { 36, 9, 4.2 }, { 0, -5, 4.8 }, { -17, 14, 4.8 }, { 17, 14, 4.8 }, { 0, 24, 5.4 } };
        /// <summary>A fluffy chest: tufts fanning down from the throat.</summary>
        void AddBib()
        {
            if (k.R.Mul(new V3(1, 0, 0)).Dot(Cam.View) < -0.2) return;
            double len = 8.5 * s.ChestFur, r = k.ChestR; Ball3 b = new Ball3(k.Chest, k.R, new V3(r, r, r)); V3 down = k.R.Mul(new V3(0.25, 0, -1)).Norm;
            Part q = New(Ink.Body(s.ChestFurC), ForeKey + 4); q.CreaseFrom = 0; q.CreaseW = 0.5; q.CreaseC = Species.Mix(s.ChestFurC, s.Ink, 0.30); q.NoShadow = true;
            for (int i = 0; i < bib.GetLength(0); i++) { V3 v = b.Surface(bib[i, 0], bib[i, 1]), n = (v - b.C).Norm, at = v - n * (bib[i, 2] * 0.72); q.P.Add(Prim.Cap(at, bib[i, 2], at + (n * 0.35 + down).Norm * len, 0.9)); }
        }

        /// <summary>The ring around the neck that collars, scarves and bandanas follow.</summary>
        void Neck(out V3 ct, out V3 ax, out V3 fw, out V3 sd)
        {
            ax = (k.Head.C - k.Chest).Norm; ct = V3.Lerp(k.Chest, k.Head.C, 0.30); fw = k.R.Mul(new V3(1, 0, 0)); fw = (fw - ax * fw.Dot(ax)).Norm; sd = k.R.Mul(new V3(0, 1, 0)); sd = (sd - ax * sd.Dot(ax)).Norm;
        }

        void AddBandana(Color c)
        {
            V3 ct, ax, fw, sd; Neck(out ct, out ax, out fw, out sd); double r = k.ChestR * 1.0, a0 = Math.Atan2(Cam.View.Dot(sd), Cam.View.Dot(fw)), f = fw.Dot(Cam.View);
            Part q = New(Ink.Body(c), ForeKey + 4.4); q.CreaseFrom = 0; q.CreaseC = Ink.Dark(c, 0.5); q.NoShadow = true; V3 prev = new V3();
            for (int i = 0; i <= 10; i++) { double a = a0 + (i / 10.0 - 0.5) * Math.PI * 1.04; V3 v = ct + (fw * Math.Cos(a) + sd * Math.Sin(a)) * r; if (i > 0) q.P.Add(Prim.Cap(prev, 1.9, v, 1.9)); prev = v; }
            if (f < -0.05) return;
            V3 le = ct + (fw * 0.58 - sd * 0.81) * r, ri = ct + (fw * 0.58 + sd * 0.81) * r, mid = ct + fw * (r * 1.16) - ax * 1.5, tip = ct + fw * (r * 1.14) - ax * 15.5;
            q.P.Add(Prim.Tri(le, mid, tip)); q.P.Add(Prim.Tri(ri, mid, tip)); q.P.Add(Prim.Tri(le, ri, mid)); q.P.Add(Prim.Tri(le, ri, tip)); q.P.Add(Prim.Cap(le, 1.5, tip, 1.2)); q.P.Add(Prim.Cap(ri, 1.5, tip, 1.2));
            q.After = delegate(DrawingContext dc, Geometry g)
            {
                dc.PushClip(g); Brush w = Ink.Solid(Color.FromArgb(235, 255, 255, 255)); double[,] at = { { 0, -3 }, { -0.42, -3.6 }, { 0.42, -3.6 }, { -0.2, -7.6 }, { 0.2, -7.6 }, { 0, -11.8 } };
                for (int i = 0; i < 6; i++) dc.DrawEllipse(w, null, Cam.P(ct + fw * (r * 1.16) + sd * (at[i, 0] * r) + ax * at[i, 1]), 1.15, 1.15); dc.Pop();
            };
        }

        void TorsoMarks(DrawingContext dc)
        {
            if (s.HasBelly) TorsoPatch(dc, new Patch(On.Torso, 0.55, 180, 0.62, 62, 0, s.Belly));
            foreach (Patch q in s.Patches) if (q.Where == On.Torso) TorsoPatch(dc, q);
            if (s.Stripes)
            {
                double[] at = { 0.06, 0.27, 0.48, 0.69 };
                foreach (double a in at) for (int sd = -1; sd <= 1; sd += 2) Wedge(dc, a, sd);
            }
            if (s.Stitches) Seam(dc);
            // the rounded ends of the body hide whatever lies behind them
            EndCap(dc, k.Hip, k.HipR, (L3(k.Hip, k.Mid, k.Chest, 0) - L3(k.Hip, k.Mid, k.Chest, 0.05)).Norm);
            EndCap(dc, k.Chest, k.ChestR, (L3(k.Hip, k.Mid, k.Chest, 1) - L3(k.Hip, k.Mid, k.Chest, 0.95)).Norm);
            Ball3 chest = new Ball3(k.Chest, k.R, new V3(k.ChestR + 0.2, k.ChestR + 0.2, k.ChestR + 0.2)), hips = new Ball3(k.Hip, k.R, new V3(k.HipR + 0.2, k.HipR + 0.2, k.HipR + 0.2));
            if (s.HasBelly) CapPatch(dc, chest, 0, -8, 44, 52, 0, s.Belly);
            foreach (Patch q in s.Patches) if (q.Where == On.Chest || q.Where == On.Hips) CapPatch(dc, q.Where == On.Chest ? chest : hips, q.A, q.B, q.Ra, q.Rb, q.Rot, q.C);
            // the head throws a soft shade on the body
            if (s.Contour && k.Head.C.Y > k.Chest.Y - 6)
            {
                Point h = Cam.P(k.Head.C); dc.DrawEllipse(HeadShade, null, new Point(h.X + 1, h.Y + 7), s.HeadRy * 1.12, s.HeadRz * 1.12);
            }
        }
        void EndCap(DrawingContext dc, V3 c, double r, V3 dir)
        {
            if (dir.Dot(Cam.View) < 0.12) return;                       // seen from the side there is nothing to hide
            V3 y = new V3(0, 0, 1).Cross(dir); if (y.Len < 0.05) y = new V3(0, 1, 0); y = (y - dir * y.Dot(dir)).Norm;
            CapPatch(dc, new Ball3(c, M3.Axes(dir, y, dir.Cross(y)), new V3(r + 0.25, r + 0.25, r + 0.25)), 0, 0, 90, 90, 0, Ink.Body(s.Body));
        }
        static readonly Brush HeadShade = MakeHeadShade();
        static Brush MakeHeadShade()
        {
            RadialGradientBrush g = new RadialGradientBrush(); Color c = Color.FromRgb(60, 25, 40);
            g.GradientStops.Add(new GradientStop(Ink.A(c, 0.20), 0)); g.GradientStops.Add(new GradientStop(Ink.A(c, 0.18), 0.78)); g.GradientStops.Add(new GradientStop(Ink.A(c, 0), 1)); g.Freeze(); return g;
        }

        /// <summary>A point on the body surface: a = position along the back, psi = angle around it.</summary>
        V3 TorsoPt(double a, double psi, out double facing)
        {
            a = U.Clamp(a, -0.12, 1.12);
            V3 c = L3(k.Hip, k.Mid, k.Chest, a), t = (L3(k.Hip, k.Mid, k.Chest, a + 0.02) - L3(k.Hip, k.Mid, k.Chest, a - 0.02)).Norm;
            double r = L3(k.HipR, k.MidR, k.ChestR, a); V3 up, si; TorsoAxes(t, out up, out si);
            V3 n = up * Math.Cos(psi) + si * Math.Sin(psi);
            facing = n.Dot(Cam.View); return c + n * (r + 0.2);
        }
        /// <summary>Directions towards the back and the right side, for a spine running along t (level or upright).</summary>
        void TorsoAxes(V3 t, out V3 up, out V3 si) { si = k.R.Mul(new V3(0, 1, 0)); si = (si - t * si.Dot(t)).Norm; up = t.Cross(si); }
        double TorsoViewAngle(double a)
        {
            V3 t = (L3(k.Hip, k.Mid, k.Chest, a + 0.02) - L3(k.Hip, k.Mid, k.Chest, a - 0.02)).Norm;
            V3 up, si; TorsoAxes(t, out up, out si);
            return Math.Atan2(Cam.View.Dot(si), Cam.View.Dot(up));
        }
        const double Q = Math.PI / 2;
        /// <summary>Point at angle `rel` measured from the side that faces the camera; anything past the horizon sticks to it.</summary>
        Point TorsoRel(double a, double rel) { double f; return Cam.P(TorsoPt(a, TorsoViewAngle(a) + U.Clamp(rel, -Q, Q), out f)); }

        void TorsoPatch(DrawingContext dc, Patch q)
        {
            const int N = 14; bool ring = q.Rb >= 170; double half = q.Rb * U.Rad, mid = U.Wrap(q.B * U.Rad - TorsoViewAngle(q.A));
            // a big patch can show on both edges of the body at once, so try it one turn either way too
            for (int turn = -1; turn <= 1; turn++)
            {
                if (ring && turn != 0) continue;
                double m = mid + turn * U.Tau; if (!ring && (m - half >= Q || m + half <= -Q)) continue;
                Point[] l = new Point[N * 2 + 2];
                for (int i = 0; i <= N; i++)
                {
                    double u = i / (double)N * 2 - 1, a = q.A + q.Ra * u, h = ring ? Math.PI : half * Math.Sqrt(Math.Max(0, 1 - u * u)), c = ring ? 0 : m;
                    l[i] = TorsoRel(a, c - h); l[N * 2 + 1 - i] = TorsoRel(a, c + h);
                }
                dc.DrawGeometry(Ink.Body(q.C), null, Shapes.Poly(l, true));
            }
        }
        void Wedge(DrawingContext dc, double a, int side)
        {
            const int N = 7; Point[] l = new Point[N * 2]; double mid = side * 40 * U.Rad, rm = U.Wrap(mid - TorsoViewAngle(a));
            if (rm - 38 * U.Rad >= Q || rm + 38 * U.Rad <= -Q) return;
            for (int i = 0; i < N; i++)
            {
                double u = i / (N - 1.0), rel = rm + side * U.Lerp(-36, 38, u) * U.Rad, w = 0.046 * Math.Pow(1 - u, 0.6) + 0.006, ax = a + 0.05 * u;
                l[i] = TorsoRel(ax - w, rel); l[N * 2 - 1 - i] = TorsoRel(ax + w, rel);
            }
            dc.DrawGeometry(Ink.Body(s.StripeC), null, Shapes.Poly(l, true));
        }
        void Seam(DrawingContext dc)
        {
            Pen pen = Ink.Line(Species.Mix(s.Body, s.Ink, 0.75), 0.8);
            for (double a = 0.02; a < 0.98; a += 0.13)
            {
                double f0, f1; V3 q0 = TorsoPt(a, 0, out f0), q1 = TorsoPt(a + 0.07, 0, out f1);
                if (f0 > 0.05 && f1 > 0.05) dc.DrawLine(pen, Cam.P(q0), Cam.P(q1));
            }
        }

        /// <summary>A round marking on an ellipsoid, wrapped around it and cut off exactly where the surface turns away from us.</summary>
        void CapPatch(DrawingContext dc, Ball3 e, double az, double el, double ra, double rb, double rot, Color c) { CapPatch(dc, e, az, el, ra, rb, rot, Ink.Solid(c)); }
        void CapPatch(DrawingContext dc, Ball3 e, double az, double el, double ra, double rb, double rot, Brush fill)
        {
            const int N = 40; double a = az * U.Rad, b = el * U.Rad, ro = rot * U.Rad; ra *= U.Rad; rb *= U.Rad;
            V3 c = new V3(Math.Cos(b) * Math.Cos(a), Math.Cos(b) * Math.Sin(a), Math.Sin(b)), h = new V3(-Math.Sin(a), Math.Cos(a), 0), v = new V3(-Math.Sin(b) * Math.Cos(a), -Math.Sin(b) * Math.Sin(a), Math.Cos(b));
            V3 h2 = h * Math.Cos(ro) + v * Math.Sin(ro), v2 = v * Math.Cos(ro) - h * Math.Sin(ro);
            V3 w = e.M.Inv(Cam.View); w = new V3(w.X / e.R.X, w.Y / e.R.Y, w.Z / e.R.Z).Norm;
            V3 e1 = w.Cross(Math.Abs(w.Z) < 0.9 ? new V3(0, 0, 1) : new V3(1, 0, 0)).Norm, e2 = w.Cross(e1);
            V3[] u = new V3[N]; double[] z = new double[N]; int seen = 0;
            for (int i = 0; i < N; i++)
            {
                double t = i * U.Tau / N; V3 d = h2 * (ra * Math.Cos(t)) + v2 * (rb * Math.Sin(t)); double q = d.Len;
                u[i] = c * Math.Cos(q) + d * (Math.Sin(q) / Math.Max(1e-9, q)); z[i] = u[i].Dot(w); if (z[i] > 0) seen++;
            }
            List<Point> l = new List<Point>(72);
            if (seen == N) for (int i = 0; i < N; i++) l.Add(OnBall(e, u[i]));
            else if (seen == 0)
            {
                if (!InPatch(w, c, h2, v2, ra, rb)) return;             // completely on the far side
                for (int i = 0; i < 36; i++) l.Add(OnBall(e, e1 * Math.Cos(i * U.Tau / 36) + e2 * Math.Sin(i * U.Tau / 36)));
            }
            else
            {
                int s0 = 0; while (!(z[s0] > 0 && z[(s0 + N - 1) % N] <= 0)) s0++;
                double leave = 0;
                for (int n = 0; n < N; n++)
                {
                    int i = (s0 + n) % N, j = (i + 1) % N; if (z[i] > 0) l.Add(OnBall(e, u[i]));
                    if ((z[i] > 0) == (z[j] > 0)) continue;
                    V3 x = V3.Lerp(u[i], u[j], z[i] / (z[i] - z[j])); double at = Math.Atan2(x.Dot(e2), x.Dot(e1));
                    if (z[i] > 0) { leave = at; l.Add(OnBall(e, e1 * Math.Cos(at) + e2 * Math.Sin(at))); continue; }
                    // came back into view: follow the horizon, on whichever side lies inside the marking
                    double turn = at - leave; turn -= Math.Floor(turn / U.Tau) * U.Tau; double m = leave + turn / 2;
                    if (!InPatch(e1 * Math.Cos(m) + e2 * Math.Sin(m), c, h2, v2, ra, rb)) turn -= U.Tau;
                    int steps = 1 + (int)(Math.Abs(turn) / 0.16);
                    for (int g = 1; g <= steps; g++) { double f = leave + turn * g / steps; l.Add(OnBall(e, e1 * Math.Cos(f) + e2 * Math.Sin(f))); }
                }
            }
            dc.DrawGeometry(fill, null, Shapes.Poly(l, true));
        }
        static Point OnBall(Ball3 e, V3 u) { return Cam.P(e.C + e.M.Mul(new V3(u.X * e.R.X, u.Y * e.R.Y, u.Z * e.R.Z))); }
        static bool InPatch(V3 u, V3 c, V3 h, V3 v, double ra, double rb)
        {
            double k = U.Clamp(u.Dot(c), -1, 1), q = Math.Acos(k); if (q < 1e-6) return true;
            V3 d = (u - c * k).Norm * q; double x = d.Dot(h) / ra, y = d.Dot(v) / rb; return x * x + y * y <= 1;
        }

        void DrawCollar(DrawingContext dc, Color c, bool tag)
        {
            V3 ct, ax, fw, sd; Neck(out ct, out ax, out fw, out sd);
            double r = Math.Min(k.ChestR * 0.98, s.NeckR * 1.28); List<Point> l = new List<Point>();
            double a0 = Math.Atan2(Cam.View.Dot(sd), Cam.View.Dot(fw));
            for (int i = 0; i <= 14; i++) { double a = a0 + (i / 14.0 - 0.5) * Math.PI * 1.02; l.Add(Cam.P(ct + (fw * Math.Cos(a) + sd * Math.Sin(a)) * r)); }
            StreamGeometry g = Shapes.Poly(l, false);
            dc.DrawGeometry(null, Ink.Line(Ink.Dark(c, 0.45), 4.6), g); dc.DrawGeometry(null, Ink.Line(c, 3.3), g);
            V3 tg = ct + fw * (r + 1.2) - ax * 4.0; if (tag && fw.Dot(Cam.View) > 0.02)
            {
                Point t = Cam.P(tg); dc.DrawEllipse(Ink.Solid(Species.Hex("#A87415")), null, t, 3.3, 3.3); dc.DrawEllipse(Ink.Solid(Species.Hex("#F7C948")), null, t, 2.6, 2.6); dc.DrawEllipse(Ink.Solid(Species.Hex("#FFF1B8")), null, new Point(t.X - 0.8, t.Y - 0.8), 0.8, 0.8);
            }
        }
        void AddBow() { Wardrobe.Bow(this, parts, k, s, s.CollarC, k.R.Mul(new V3(k.ChestR * U.Lerp(1.0, 1.02, k.Tall), 0, k.ChestR * U.Lerp(0.16, p.ToeUp > 0.3 ? 0.10 : 0.34, k.Tall))) + k.Chest, 1.05); if (p.Pitch > 0.2) for (int i = parts.Count - 2; i < parts.Count; i++) parts[i].Depth = Math.Min(parts[i].Depth, Key(k.Head.C) + 1.6 + 0.01 * i); }

        // ---------------------------------------------------------------- head
        void AddHead()
        {
            double hd = Key(k.Head.C) + 2.0;
            Part h = New(Ink.Round(s.Body), hd); h.P.Add(Prim.Egg(k.Head)); h.CreaseFrom = 0; h.CreaseW = s.Contour ? 0.7 : 0.55;
            for (int sd = -1; sd <= 1; sd += 2) h.P.Add(Prim.Dot(k.Head.At(s.CheekX, sd * (s.CheekY + 2.6 * p.Cheeks), s.CheekZ - 0.5 * p.Cheeks), s.CheekR * (1 + 0.12 * p.Cheeks)));
            h.After = delegate(DrawingContext dc, Geometry g)
            {
                dc.PushClip(g); HeadMarks(dc); dc.Pop();
                Face.Draw(dc, s, p, k);
            };
            for (int sd = -1; sd <= 1; sd += 2) AddEar(sd, hd);
            AddFluff(hd);
            if (s.MuzRx > 0)
            {
                bool front = k.Muz.C.Y - k.Head.C.Y > -3; Part m = New(s.Snout ? Ink.Round(s.Muzzle) : Ink.Round(s.Muzzle), hd + (front ? 0.004 : -0.02)); m.P.Add(Prim.Egg(k.Muz));
                m.CreaseFrom = 0; m.CreaseW = 0.55; m.CreaseC = Species.Mix(s.Muzzle, s.Ink, s.Muzzle == s.Body ? 0.35 : 0.28);
                m.After = delegate(DrawingContext dc, Geometry g) { Face.DrawMuzzle(dc, s, p, k); };
            }
            double nl = k.Head.M.Mul(new V3(1, 0, 0)).Dot(Cam.View);
            if (!s.Snout && (s.MuzRx > 0 || s.NoseH > 4))
            {
                V3 at = s.MuzRx > 0 ? k.Muz.Surface(0, 30) : k.Head.Surface(0, s.NoseEl); bool front = at.Y - k.Head.C.Y > -3;
                Part n = New(Ink.Round(s.NoseC), hd + (front ? 0.006 : -0.03)); n.P.Add(Prim.Egg(new Ball3(at, k.Head.M, new V3(2.2, s.NoseW, s.NoseH)))); n.NoShadow = true;
                n.After = delegate(DrawingContext dc, Geometry g) { if (nl > 0.1) { Point c = Cam.P(k.Head.M.Mul(new V3(2.0, 0, s.NoseH * 0.45)) + at); dc.DrawEllipse(Ink.Solid(Color.FromArgb(150, 255, 255, 255)), null, c, s.NoseW * 0.36, s.NoseH * 0.24); } };
            }
        }

        /// <summary>Tufts on the head and the lion mane.</summary>
        void AddFluff(double hd)
        {
            Ball3 h = k.Head;
            foreach (Tuft t in s.Tufts) for (int sd = -1; sd <= 1; sd += 2)
                {
                    V3 at = h.Surface(sd * t.Az, t.El), n = (at - h.C).Norm, d = (n * 0.85 + h.M.Mul(new V3(-0.62, 0, 0)) - new V3(0, 0, t.Drop)).Norm; bool near = n.Dot(Cam.View) > -0.05;
                    Part q = New(Ink.Body(t.C), hd + (near ? 0.003 : -0.012)); q.NoShadow = true; q.P.Add(Prim.Cap(at - n * (t.R * 0.9), t.R, at + d * t.Len, 0.9)); if (!near) q.CreaseFrom = 0;
                }
            if (s.Mane <= 0) return;
            bool face = h.M.Mul(new V3(1, 0, 0)).Dot(Cam.View) > 0; const int N = 17; Part m = New(Ink.Body(s.ManeC), hd + (face ? -0.015 : 0.02)); m.CreaseFrom = 0; m.CreaseW = 0.6; m.CreaseC = Species.Mix(s.ManeC, s.Ink, 0.4); m.NoShadow = true;
            for (int i = 0; i < N; i++)
            {
                double a = i * U.Tau / N, len = (i % 2 == 0 ? 8.4 : 6.2) * s.Mane; V3 u = new V3(0, Math.Cos(a), Math.Sin(a));
                m.P.Add(Prim.Cap(h.At(-4, u.Y * h.R.Y * 0.84, u.Z * h.R.Z * 0.84), 5.0, h.At(-7, u.Y * (h.R.Y + len), u.Z * (h.R.Z + len)) - new V3(0, 0, 1.4), 1.1));
            }
        }

        void HeadMarks(DrawingContext dc)
        {
            foreach (Patch q in s.Patches) if (q.Where == On.Head) CapPatch(dc, k.Head, q.A, q.B, q.Ra, q.Rb, q.Rot, q.C);
            if (s.Stripes)
            {
                Color c = s.StripeC;
                CapPatch(dc, k.Head, 0, 50, 3.4, 15, 0, c); CapPatch(dc, k.Head, 17, 45, 3.0, 11, -10, c); CapPatch(dc, k.Head, -17, 45, 3.0, 11, 10, c);
                for (int sd = -1; sd <= 1; sd += 2) { CapPatch(dc, k.Head, sd * 74, -2, 11, 2.6, sd * -10, c); CapPatch(dc, k.Head, sd * 72, -15, 10, 2.4, sd * 4, c); }
                CapPatch(dc, k.Head, 180, 30, 3.4, 16, 0, c); CapPatch(dc, k.Head, 160, 30, 3.0, 12, 8, c); CapPatch(dc, k.Head, -160, 30, 3.0, 12, -8, c);
                CapPatch(dc, k.Head, 0, -23, 24, 17, 0, s.Muzzle);
            }
            if (s.Stitches)
            {
                Pen pen = Ink.Line(Species.Mix(s.Body, s.Ink, 0.75), 0.8);
                for (double e = 24; e < 150; e += 14)
                {
                    double az0 = e <= 90 ? 0 : 180, e0 = e <= 90 ? e : 180 - e, e2 = e + 8, az1 = e2 <= 90 ? 0 : 180, e1 = e2 <= 90 ? e2 : 180 - e2; Matrix m;
                    if (k.Head.Frame(az0, e0, out m) > 0.1 && k.Head.Frame(az1, e1, out m) > 0.1) dc.DrawLine(pen, Cam.P(k.Head.Surface(az0, e0)), Cam.P(k.Head.Surface(az1, e1)));
                }
            }
        }

        // ---------------------------------------------------------------- ears
        void AddEar(int sd, double hd)
        {
            Ball3 h = k.Head; double tw = sd < 0 ? p.EarL : p.EarR; double back = p.EarBack, outw = p.EarOut + tw * 0.6;
            V3 b = h.At(s.EarX, sd * s.EarY, s.EarZ);
            if (s.Ear == EarKind.Pointy)
            {
                V3 vl = h.M.Inv(Cam.View); double sv = vl.Y * vl.Y / Math.Max(1e-6, vl.X * vl.X + vl.Y * vl.Y), fa = 0.60 + 0.52 * sv * sv;
                double ot = s.EarTilt * U.Rad + outw, bk = 0.07 + back + p.EarSwing * 0.35;
                V3 up = new V3(-Math.Sin(bk) * Math.Cos(ot), sd * Math.Sin(ot), Math.Cos(bk) * Math.Cos(ot)).Norm, f = new V3(Math.Cos(fa), sd * Math.Sin(fa), 0); f = (f - up * f.Dot(up)).Norm; V3 el = up.Cross(f).Norm;
                up = h.M.Mul(up); f = h.M.Mul(f); el = h.M.Mul(el);
                V3 b1 = b + el * s.EarW, b2 = b - el * s.EarW, tip = b + up * (s.EarH - s.EarTip), belly = b + up * (s.EarH * 0.42); bool fold = s.EarFold > 0; if (fold) tip = b + up * (s.EarH * 0.56);
                bool near = h.M.Mul(new V3(s.EarX, sd * s.EarY, 0)).Y > 0.5;
                Part q = New(Ink.Body(s.EarOut), hd + (near ? 0.002 : -0.01));
                double rb = s.EarR, rm = s.EarW * 0.70;                         // a slight outward curve
                if (fold)
                {
                    double th = (62 + 62 * s.EarFold) * U.Rad + p.EarSwing * 0.5; V3 e = tip + (up * Math.Cos(th) + f * Math.Sin(th)) * (s.EarH * 0.62), w1 = tip + el * (s.EarW * 0.62), w2 = tip - el * (s.EarW * 0.62);
                    Part flap = New(Ink.Body(Ink.Light(s.EarOut, 0.06)), hd + (near ? 0.0025 : -0.009)); flap.CreaseFrom = 0; flap.CreaseW = 0.55; flap.P.Add(Prim.Cap(w1, 2.4, w2, 2.4)); flap.P.Add(Prim.Cap(w1, 2.4, e, s.EarTip)); flap.P.Add(Prim.Cap(w2, 2.4, e, s.EarTip)); flap.P.Add(Prim.Tri(w1, w2, e));
                }
                q.P.Add(Prim.Cap(b1, rb, b2, rb)); q.P.Add(Prim.Cap(b1, rb, belly + el * (s.EarW * 0.24), rm * 0.95)); q.P.Add(Prim.Cap(b2, rb, belly - el * (s.EarW * 0.24), rm * 0.95));
                double rt = fold ? rm * 0.62 : s.EarTip; q.P.Add(Prim.Cap(belly + el * (s.EarW * 0.24), rm * 0.95, tip, rt)); q.P.Add(Prim.Cap(belly - el * (s.EarW * 0.24), rm * 0.95, tip, rt));
                q.P.Add(Prim.Tri(b1, b2, tip));
                double fc = f.Dot(Cam.View);
                bool darkTip = s.EarTipDark;
                if (fc > 0.04 || darkTip) q.After = delegate(DrawingContext dc, Geometry g)
                {
                    dc.PushClip(g);
                    if (darkTip) { List<Prim> l = new List<Prim>(); l.Add(Prim.Cap(b + up * (s.EarH * 0.80), s.EarW * 0.42, tip, s.EarTip + 0.6)); dc.DrawGeometry(Ink.Body(s.Sock), null, Shapes.Build(l, 0, 0)); }
                    if (fc > 0.04)
                    {
                        V3 o1 = b + f * (rb * 0.8) + up * (s.EarH * 0.05); double w = s.EarW * 0.60; List<Prim> l = new List<Prim>();
                        V3 i1 = o1 + el * w, i2 = o1 - el * w, m = o1 + up * (s.EarH * 0.34), t = o1 + up * (s.EarH * 0.70);
                        l.Add(Prim.Cap(i1, 1.2, m + el * (w * 0.30), rm * 0.50)); l.Add(Prim.Cap(i2, 1.2, m - el * (w * 0.30), rm * 0.50)); l.Add(Prim.Cap(m + el * (w * 0.30), rm * 0.50, t, 0.7)); l.Add(Prim.Cap(m - el * (w * 0.30), rm * 0.50, t, 0.7)); l.Add(Prim.Tri(i1, i2, t));
                        dc.DrawGeometry(Ink.Body(s.EarIn), null, Shapes.Build(l, 0, 0));
                    }
                    dc.Pop();
                };
            }
            else if (s.Ear == EarKind.Round)
            {
                M3 m = h.M * M3.Yaw(sd * 0.35) * M3.Roll(sd * outw * 0.8); V3 c = b + h.M.Mul(new V3(-back * 4, sd * outw * 3, 0));
                bool near = h.M.Mul(new V3(s.EarX, sd * s.EarY, 0)).Y > 0.5;
                Part q = New(Ink.Body(s.EarOut), hd + (near ? 0.002 : -0.01)); q.P.Add(Prim.Egg(new Ball3(c, m, new V3(s.EarR * 0.55, s.EarR, s.EarR)))); q.CreaseFrom = near ? 0 : -1; q.CreaseW = 0.5;
                if (s.EarFluff) for (int i = 0; i < 9; i++) { double a = (-78 + i * 30) * U.Rad; V3 u = m.Mul(new V3(0, sd * Math.Cos(a), Math.Sin(a))); q.P.Add(Prim.Cap(c + u * (s.EarR * 0.72), s.EarR * 0.30, c + u * (s.EarR * (i % 2 == 0 ? 1.34 : 1.22)), 0.8)); }
                V3 f = m.Mul(new V3(1, 0, 0));
                if (f.Dot(Cam.View) > 0.02) q.After = delegate(DrawingContext dc, Geometry g)
                {
                    List<Prim> l = new List<Prim>(); l.Add(Prim.Egg(new Ball3(c + f * (s.EarR * 0.45), m, new V3(s.EarR * 0.12, s.EarR * 0.60, s.EarR * 0.60))));
                    if (s.EarFluff) for (int i = 0; i < 7; i++) { double a = (-60 + i * 34) * U.Rad; V3 u = m.Mul(new V3(0, sd * Math.Cos(a), Math.Sin(a))), at = c + f * (s.EarR * 0.45); l.Add(Prim.Cap(at + u * (s.EarR * 0.42), s.EarR * 0.24, at + u * (s.EarR * 0.98), 0.7)); }
                    dc.PushClip(g); dc.DrawGeometry(Ink.Body(s.EarIn), null, Shapes.Build(l, 0, 0)); dc.Pop();
                };
            }
            else if (s.Ear == EarKind.Long)
            {
                const int N = 6; V3[] c = new V3[N]; double[] r = new double[N]; double ot = s.EarTilt * U.Rad + outw; double[] pr = { 0.70, 0.90, 1.04, 1.06, 0.92, 0.55 };
                V3 f = new V3(Math.Cos(0.3), sd * Math.Sin(0.3), 0), at = new V3(s.EarX, sd * s.EarY, s.EarZ), up = new V3(0, 0, 1); double seg = s.EarH / (N - 1);
                double fc = h.M.Mul(f).Dot(Cam.View), thin = 0.66 + 0.34 * Math.Abs(fc);
                for (int i = 0; i < N; i++)
                {
                    c[i] = h.M.Mul(at) + h.C; r[i] = s.EarR * pr[i] * thin; double bk = 0.05 + (back * 0.8 + p.EarSwing) * (0.35 + 0.3 * i) + 0.035 * i;
                    up = new V3(-Math.Sin(bk) * Math.Cos(ot), sd * Math.Sin(ot), Math.Cos(bk) * Math.Cos(ot)); at += up * seg; ot += 0.03;
                }
                bool near = h.M.Mul(new V3(s.EarX, sd * s.EarY, 0)).Y > 0.5; Part q = New(Ink.Body(s.EarOut), hd + (near ? 0.002 : -0.01)); Chain(q.P, c, r, N); q.CreaseFrom = near ? 1 : -1; q.CreaseW = 0.5;
                if (fc > 0.02) InnerChain(q, c, r, N, h.M.Mul(f), 0.54);
            }
            else
            {
                bool lop = s.Ear == EarKind.Lop; const int N = 6; V3[] c = new V3[N]; double[] r = new double[N];
                double[] pr = lop ? new double[] { 0.72, 0.92, 1.06, 1.16, 1.16, 0.84 } : new double[] { 0.74, 0.95, 1.10, 1.14, 1.02, 0.72 };
                // direction of each link, from pointing outwards to hanging straight down
                double[] ang = lop ? new double[] { -8, -48, -80, -92, -97, -99 } : new double[] { -14, -48, -76, -90, -99, -102 };
                V3 at = h.At(s.EarX, sd * s.EarY, s.EarZ); double seg = s.EarH / (N - 1), sw = p.EarSwing + back * 0.7, tilt = U.Clamp01((0.94 - h.M.Mul(new V3(0, 0, 1)).Z) * 1.6);
                for (int i = 0; i < N; i++)
                {
                    c[i] = at; r[i] = s.EarR * pr[i]; if (tilt > 0 && c[i].Z < r[i] * 0.8) c[i].Z = r[i] * 0.8; double q0 = (ang[i]) * U.Rad + outw * 1.4 + Math.Abs(sw) * 0.35 * i * 0.4;
                    V3 d = h.M.Mul(new V3(-Math.Sin(sw) * 0.55 * i * 0.5 - 0.02, sd * Math.Cos(q0), Math.Sin(q0)).Norm);
                    if (tilt > 0)
                    {
                        // lying down: gravity takes over, and the floor stops them
                        d = V3.Lerp(d, new V3(d.X * 0.35, d.Y * 0.35, -1).Norm, tilt * Math.Min(1, 0.25 + i * 0.3)).Norm; double rn = s.EarR * pr[Math.Min(N - 1, i + 1)] * 0.8;
                        if (c[i].Z + d.Z * seg < rn) { double z = U.Clamp((rn - c[i].Z) / seg, -1, 1), xy = Math.Sqrt(1 - z * z); V3 f = new V3(d.X, d.Y, 0); if (f.Len < 0.05) f = h.M.Mul(new V3(-0.4, sd, 0)); f.Z = 0; f = f.Norm; d = new V3(f.X * xy, f.Y * xy, z); }
                    }
                    at = c[i] + d * seg;
                }
                double side = h.M.Mul(new V3(0, sd, 0)).Y; bool near = side > -0.40;
                Part q = New(Ink.Body(s.EarOut), hd + (near ? 0.008 : -0.01)); Chain(q.P, c, r, N); q.CreaseFrom = 0; q.CreaseW = 0.65; q.CreaseC = Species.Mix(s.EarOut, s.Ink, 0.7);
            }
        }
        void InnerChain(Part q, V3[] c, double[] r, int n, V3 f, double w)
        {
            V3[] c2 = new V3[n]; double[] r2 = new double[n]; for (int i = 0; i < n; i++) { c2[i] = c[i] + f * (r[i] * 0.55); r2[i] = r[i] * w; }
            q.After = delegate(DrawingContext dc, Geometry g) { List<Prim> l = new List<Prim>(); for (int i = 0; i < n - 2; i++) l.Add(Prim.Cap(c2[i], r2[i], c2[i + 1], r2[i + 1])); l.Add(Prim.Cap(c2[n - 2], r2[n - 2], V3.Lerp(c2[n - 2], c2[n - 1], 0.6), r2[n - 1] * 0.7)); dc.PushClip(g); dc.DrawGeometry(Ink.Body(s.EarIn), null, Shapes.Build(l, 0, 0)); dc.Pop(); };
        }

        // ---------------------------------------------------------------- bones
        static readonly Color BEar = Species.Hex("#7FE0B4"), BSpine = Species.Hex("#F3B63F"), BTail = Species.Hex("#A98BF5"), BFront = Species.Hex("#F2668B"), BHind = Species.Hex("#5BBEEF");
        void DrawBones(DrawingContext dc)
        {
            Ball3 h = k.Head; V3 nk = V3.Lerp(k.Chest, h.C, 0.45), brow = h.At(h.R.X * 0.3, 0, 4);
            Bone(dc, BTail, k.Tail); Bone(dc, BHind, k.Hip, k.Leg[2][0], k.Leg[2][1], k.Leg[2][2], k.Leg[2][3]); Bone(dc, BHind, k.Hip, k.Leg[3][0], k.Leg[3][1], k.Leg[3][2], k.Leg[3][3]);
            Bone(dc, BFront, k.Chest, k.Leg[0][0], k.Leg[0][1], k.Leg[0][2], k.Leg[0][3]); Bone(dc, BFront, k.Chest, k.Leg[1][0], k.Leg[1][1], k.Leg[1][2], k.Leg[1][3]);
            Bone(dc, BSpine, k.Hip, k.Mid, k.Chest, nk, h.C);
            for (int sd = -1; sd <= 1; sd += 2) Bone(dc, BEar, h.C, h.At(s.EarX, sd * s.EarY, s.EarZ), EarTip(sd));
        }
        V3 EarTip(int sd)
        {
            if (s.Ear == EarKind.Round) return k.Head.At(s.EarX, sd * (s.EarY + s.EarR * 0.4), s.EarZ + s.EarR * 0.7);
            if (s.Ear == EarKind.Floppy || s.Ear == EarKind.Lop) return k.Head.At(s.EarX, sd * (s.EarY + 6), s.EarZ - s.EarH * 0.7);
            double ot = s.EarTilt * U.Rad + p.EarOut, bk = p.EarBack + (s.Ear == EarKind.Long ? p.EarSwing : 0); return k.Head.At(s.EarX - Math.Sin(bk) * s.EarH * 0.8, sd * (s.EarY + Math.Sin(ot) * s.EarH * 0.85), s.EarZ + Math.Cos(ot) * Math.Cos(bk) * s.EarH * 0.85);
        }
        static void Bone(DrawingContext dc, Color c, params V3[] j)
        {
            Pen halo = Ink.Line(Color.FromArgb(120, 20, 18, 26), 2.1), pen = Ink.Line(c, 1.15);
            for (int i = 0; i < j.Length - 1; i++) dc.DrawLine(halo, Cam.P(j[i]), Cam.P(j[i + 1]));
            for (int i = 0; i < j.Length - 1; i++) dc.DrawLine(pen, Cam.P(j[i]), Cam.P(j[i + 1]));
            foreach (V3 v in j) { dc.DrawEllipse(Ink.Solid(c), null, Cam.P(v), 1.5, 1.5); dc.DrawEllipse(White, null, Cam.P(v), 0.8, 0.8); }
        }
    }
}
