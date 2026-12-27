using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Fifteen signature toys, one per pet, drawn in the same sticker style. Each is about 24 units across, centred on (0,0);
    /// Bao's bamboo tree stands on (0,0) and is taller than the panda.</summary>
    static class Toys
    {
        sealed class Bit { public Geometry G; public Color Fill; public bool Line; public double W; }
        sealed class Look { public readonly List<Bit> Body = new List<Bit>(), Detail = new List<Bit>(); public Color Ink; public Geometry Clip; }
        static readonly Dictionary<ToyKind, Look> looks = new Dictionary<ToyKind, Look>();

        public static string Name(ToyKind k)
        {
            switch (k)
            {
                case ToyKind.Yarn: return "Ball of yarn"; case ToyKind.Fish: return "Toy fish"; case ToyKind.Feather: return "Feather wand"; case ToyKind.Ball: return "Tennis ball"; case ToyKind.Bone: return "Bone";
                case ToyKind.Frisbee: return "Frisbee"; case ToyKind.Snowball: return "Snowball"; case ToyKind.Carrot: return "Carrot"; case ToyKind.Clover: return "Lucky clover"; case ToyKind.Bamboo: return "Bamboo tree";
                case ToyKind.Honey: return "Honey pot"; case ToyKind.Gum: return "Gum leaves"; case ToyKind.Berry: return "Stolen strawberry"; case ToyKind.Seed: return "Sunflower seed"; default: return "Rubber duck";
            }
        }
        /// <summary>Round toys roll and stop anywhere.</summary>
        public static bool Rolls(ToyKind k) { return k == ToyKind.Yarn || k == ToyKind.Ball || k == ToyKind.Snowball || k == ToyKind.Berry; }
        /// <summary>A tree does not tumble: it sways.</summary>
        public static bool Stands(ToyKind k) { return k == ToyKind.Bamboo; }
        /// <summary>How far it reaches from its centre (rolling radius).</summary>
        public static double Reach(ToyKind k) { return Stands(k) ? 16 : 12; }

        static void B(Look l, string path, string c) { Bit b = new Bit(); b.G = Shapes.Path(path); b.Fill = Species.Hex(c); l.Body.Add(b); }
        static void D(Look l, string path, string c) { Bit b = new Bit(); b.G = Shapes.Path(path); b.Fill = Species.Hex(c); l.Detail.Add(b); }
        static void L(Look l, string path, string c, double w) { Bit b = new Bit(); b.G = Shapes.Path(path); b.Fill = Species.Hex(c); b.Line = true; b.W = w; l.Detail.Add(b); }
        /// <summary>A leaf from (x,y) pointing in a direction, as path text.</summary>
        static string Leaf(double x, double y, double deg, double len, double w)
        {
            double a = deg * U.Rad, dx = Math.Cos(a), dy = Math.Sin(a), mx = x + dx * len * 0.45, my = y + dy * len * 0.45, ex = x + dx * len, ey = y + dy * len;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0:0.##},{1:0.##} Q{2:0.##},{3:0.##} {4:0.##},{5:0.##} Q{6:0.##},{7:0.##} {0:0.##},{1:0.##} Z", x, y, mx - dy * w, my + dx * w, ex, ey, mx + dy * w, my - dx * w);
        }
        const string Disc = "M-11,0 A11,11 0 1 1 11,0 A11,11 0 1 1 -11,0 Z";

        static Look Of(ToyKind k)
        {
            lock (looks)
            {
                Look l; if (looks.TryGetValue(k, out l)) return l; l = new Look();
                switch (k)
                {
                    case ToyKind.Yarn:
                        l.Ink = Species.Hex("#8E2F45"); B(l, Disc, "#EE6C82");
                        L(l, "M-10,-4 Q0,-1 8,-8", "#C94862", 1.1); L(l, "M-11,0 Q0,3 10,-4", "#C94862", 1.1); L(l, "M-10,4.5 Q0,7 11,0.5", "#C94862", 1.1); L(l, "M-3,-10.5 Q4,0 -1,10.8", "#F79AA9", 1.2); L(l, "M1.5,-10.8 Q8.5,0 3.5,10.4", "#F79AA9", 1.2); L(l, "M-7,-8.5 Q-1,1 -5.5,9.4", "#F79AA9", 1.2); break;
                    case ToyKind.Fish:
                        l.Ink = Species.Hex("#2F6486"); B(l, "M7,0 C10,-3 13,-6.4 13,-6.4 C13.6,-2 13.6,2 13,6.4 C13,6.4 10,3 7,0 Z", "#4FA3D1"); B(l, "M-12.4,0.6 C-9,-7.6 3,-8.6 8.6,0 C3,8.6 -9,8.4 -12.4,0.6 Z", "#6DBFE8"); L(l, "M-4.4,-5.4 Q-1.6,0 -4.4,5.4", "#3D8BB8", 1.2); L(l, "M0,-3 Q1.8,0 0,3 M3.4,-2.4 Q5,0 3.4,2.4", "#A6DDF5", 1.2); D(l, "M-9.4,-1.6 A1.3,1.3 0 1 1 -6.8,-1.6 A1.3,1.3 0 1 1 -9.4,-1.6 Z", "#1F2A33"); break;
                    case ToyKind.Feather:
                        l.Ink = Species.Hex("#6B4A86"); B(l, "M-14,12.6 L-12.6,13.6 L4.6,-10 L3,-11.2 Z", "#C99A5B"); B(l, Leaf(3, -9, 78, 19, 5.4), "#FF8FB4"); B(l, Leaf(3.4, -9, 44, 19, 5.0), "#8FD3F4"); B(l, Leaf(3, -9, 112, 16, 4.8), "#FFD45E"); D(l, "M1.4,-9.4 A2.2,2.2 0 1 1 5.8,-9.4 A2.2,2.2 0 1 1 1.4,-9.4 Z", "#B28BE0"); break;
                    case ToyKind.Ball:
                        l.Ink = Species.Hex("#7E9422"); B(l, Disc, "#D3E84C"); L(l, "M-8,-7.6 Q-1,0 -8,7.6", "#FFFFFF", 1.7); L(l, "M8,-7.6 Q1,0 8,7.6", "#FFFFFF", 1.7); break;
                    case ToyKind.Bone:
                        l.Ink = Species.Hex("#A98B62"); B(l, "M-7,-3.2 L7,-3.2 C6,-8.6 13.6,-8.6 12.6,-3.6 C12.4,-1.6 11,-0.6 10,0 C11,0.6 12.4,1.6 12.6,3.6 C13.6,8.6 6,8.6 7,3.2 L-7,3.2 C-6,8.6 -13.6,8.6 -12.6,3.6 C-12.4,1.6 -11,0.6 -10,0 C-11,-0.6 -12.4,-1.6 -12.6,-3.6 C-13.6,-8.6 -6,-8.6 -7,-3.2 Z", "#FFF3DC"); L(l, "M-5.5,-1.2 L4,-1.2", "#FFFFFF", 1.3); break;
                    case ToyKind.Frisbee:
                        l.Ink = Species.Hex("#8E2530"); B(l, "M-14,0 C-14,-8 14,-8 14,0 C14,3 12.6,5.4 9,6.6 C4,8 -4,8 -9,6.6 C-12.6,5.4 -14,3 -14,0 Z", "#F0525A"); D(l, "M-11.4,-0.6 C-11.4,-6 11.4,-6 11.4,-0.6 C11.4,4 -11.4,4 -11.4,-0.6 Z", "#FF7A7E"); L(l, "M-7,-0.9 C-7,-3.8 7,-3.8 7,-0.9 C7,1.6 -7,1.6 -7,-0.9 Z", "#FFFFFF", 1.3); L(l, "M-12.4,3 C-9,6 -4,6.2 0,6.2", "#FFB0AE", 1.0); break;
                    case ToyKind.Snowball:
                        l.Ink = Species.Hex("#7FA6C8"); B(l, "M-11,1 C-12,-5 -7,-11 -1,-11 C5,-12 11,-7 11,-1 C12,5 7,11 1,11 C-5,12 -10,7 -11,1 Z", "#F7FCFF"); D(l, "M-9.6,5 C-4,9 5,8.4 10.6,1 C11,7 6,11.6 0.4,11.2 C-4.6,11.4 -8.4,8.6 -9.6,5 Z", "#D3E7F6"); L(l, "M0,-6 L0,4 M-4.4,-3.6 L4.4,1.6 M4.4,-3.6 L-4.4,1.6 M-1.4,-4.8 L0,-3.6 L1.4,-4.8 M-1.4,2.8 L0,1.6 L1.4,2.8", "#9CC8E8", 1.0); break;
                    case ToyKind.Carrot:
                        l.Ink = Species.Hex("#A9531B"); B(l, "M-4,-6 C-9,-10 -12,-7 -12.5,-11 C-8,-13 -6,-11 -4.4,-8.6 C-4.6,-12 -3,-14 -0.4,-13.6 C0.6,-11 -1,-9 -2.2,-7 Z", "#6CBF5A"); B(l, "M-6.6,-3.2 C-6.4,-7 -2,-8.6 1,-6 C5,-2 9.6,6 11.6,11.6 C6,9.6 -2,5 -6,1 C-7,0 -6.8,-1.6 -6.6,-3.2 Z", "#FF9142"); L(l, "M-3,-1.4 L0.4,-4.4", "#D96A22", 1.1); L(l, "M0.4,2 L3.4,-0.8", "#D96A22", 1.1); L(l, "M4.4,5.4 L6.6,3.2", "#D96A22", 1.1); break;
                    case ToyKind.Clover:
                        l.Ink = Species.Hex("#2F7A42"); B(l, "M-0.8,1 C-1,6 -3.4,10 -6,12.4 L-4.2,13.4 C-0.8,10.6 1,6 0.9,1 Z", "#58A862");
                        B(l, "M0,0 C-3.4,-1.6 -8,-4.6 -6.4,-9.4 C-5.2,-12.8 -1,-12.4 0,-9 C1,-12.4 5.2,-12.8 6.4,-9.4 C8,-4.6 3.4,-1.6 0,0 Z", "#6CC477"); B(l, "M0,0 C1.6,-3.4 4.6,-8 9.4,-6.4 C12.8,-5.2 12.4,-1 9,0 C12.4,1 12.8,5.2 9.4,6.4 C4.6,8 1.6,3.4 0,0 Z", "#6CC477"); B(l, "M0,0 C-1.6,-3.4 -4.6,-8 -9.4,-6.4 C-12.8,-5.2 -12.4,-1 -9,0 C-12.4,1 -12.8,5.2 -9.4,6.4 C-4.6,8 -1.6,3.4 0,0 Z", "#6CC477"); B(l, "M0,0 C3.4,1.6 7,4 5.6,8 C4.6,11 1,10.8 0,8 C-1,10.8 -4.6,11 -5.6,8 C-7,4 -3.4,1.6 0,0 Z", "#6CC477");
                        l.Clip = Geometry.Empty; L(l, "M-3.6,-7.4 Q-1.8,-4.6 0,-4.4 Q1.8,-4.6 3.6,-7.4 M7.4,-3.6 Q4.6,-1.8 4.4,0 Q4.6,1.8 7.4,3.6 M-7.4,-3.6 Q-4.6,-1.8 -4.4,0 Q-4.6,1.8 -7.4,3.6 M-3,6.6 Q-1.6,4.4 0,4.2 Q1.6,4.4 3,6.6", "#A9E2B1", 1.1); break;
                    case ToyKind.Honey:
                        l.Ink = Species.Hex("#94591B"); B(l, "M-8,-6 C-12.4,-3 -12.4,8.6 -7,11 L7,11 C12.4,8.6 12.4,-3 8,-6 Z", "#D98B3A"); B(l, "M-8.6,-10 L8.6,-10 Q10,-10 10,-8.4 Q10,-5.6 8.6,-5.6 L-8.6,-5.6 Q-10,-5.6 -10,-8.4 Q-10,-10 -8.6,-10 Z", "#F2B24C"); l.Clip = l.Body[0].G;
                        D(l, "M-8,-5.6 L8,-5.6 L8.6,-3 C8.6,0.6 5.2,0.6 5,-2 C4.6,3.6 0.2,3.4 0,-1.4 C-0.4,1.4 -4,1.4 -4.2,-2 C-4.6,0 -8.6,0 -8.6,-3 Z", "#FFD15C"); D(l, "M-5.4,2.6 L5.4,2.6 L5.4,8.4 L-5.4,8.4 Z", "#FFF3D6"); L(l, "M-2.6,4.2 L-2.6,6.8 M2.6,4.2 L2.6,6.8 M-2.6,5.5 L2.6,5.5", "#B5732A", 1.1); break;
                    case ToyKind.Gum:
                        l.Ink = Species.Hex("#3F7F67"); B(l, "M-12,11.6 L-10.6,12.8 C-4,8 4,0 7.4,-9 L5.8,-9.6 C2.6,-1 -5,6.6 -12,11.6 Z", "#A98A6B");
                        B(l, Leaf(-6, 7, -118, 12, 4.6), "#84CDAA"); B(l, Leaf(-3, 4.4, 16, 13, 4.8), "#74C09B"); B(l, Leaf(0.6, 0.4, -140, 13, 4.8), "#84CDAA"); B(l, Leaf(3.4, -3, 10, 11, 4.4), "#74C09B"); B(l, Leaf(6.4, -8.6, -74, 8, 3.6), "#9ADDBB"); B(l, "M5.6,3.4 A2.3,2.3 0 1 1 10.2,3.4 A2.3,2.3 0 1 1 5.6,3.4 Z", "#D98B6A"); l.Clip = Geometry.Empty; break;
                    case ToyKind.Berry:
                        l.Ink = Species.Hex("#9C2436"); B(l, "M0,12 C-7,8 -11.6,1 -10,-4 C-8.6,-8 -3.6,-8.4 0,-6 C3.6,-8.4 8.6,-8 10,-4 C11.6,1 7,8 0,12 Z", "#F2505F"); B(l, "M0,-5 C-3,-3 -6.4,-3.4 -8,-6 C-6,-9 -3,-9.6 -1,-8.6 L-0.6,-12 L1,-12 L1,-8.6 C3,-9.6 6,-9 8,-6 C6.4,-3.4 3,-3 0,-5 Z", "#6CBF5A"); l.Clip = l.Body[0].G;
                        L(l, "M-5.4,0.4 L-5.4,1.2 M0,0.6 L0,1.4 M5.4,0.4 L5.4,1.2 M-2.7,4.4 L-2.7,5.2 M2.7,4.4 L2.7,5.2 M0,8 L0,8.6", "#FFE08A", 1.3); break;
                    case ToyKind.Seed:
                        l.Ink = Species.Hex("#3B342F"); B(l, "M0,-12 C6,-6 8,1 7,6 C6,11 -6,11 -7,6 C-8,1 -6,-6 0,-12 Z", "#5B524B"); L(l, "M0,-9 C1,-3 1,3 0,8.4", "#F3EBDD", 1.5); L(l, "M-3.6,-4 C-4.6,0 -4.6,4 -3.6,7.6", "#F3EBDD", 1.3); L(l, "M3.6,-4 C4.6,0 4.6,4 3.6,7.6", "#F3EBDD", 1.3); break;
                    case ToyKind.Duck:
                        l.Ink = Species.Hex("#A8740F"); B(l, "M-13.4,-2.4 C-16,-3.6 -16,-0.6 -11.4,0.6 C-8,1.4 -8,-3 -13.4,-2.4 Z", "#FF9142"); B(l, "M-7,2.4 C-1,3 3,-0.6 6,-1 C9,-1.4 11.6,-3 13.4,-4.4 C14,1 13,10.6 1.6,11 C-7.4,11.2 -11,7.6 -9.6,4 C-9,2.6 -8,2.2 -7,2.4 Z", "#FFD23F"); B(l, "M-11.6,-3.6 A6.8,6.8 0 1 1 2,-3.6 A6.8,6.8 0 1 1 -11.6,-3.6 Z", "#FFDA58"); l.Clip = Geometry.Empty;
                        D(l, "M-8.6,-4.6 A1.3,1.5 0 1 1 -6,-4.6 A1.3,1.5 0 1 1 -8.6,-4.6 Z", "#2B2021"); L(l, "M2.4,4.2 C5,6.6 8,5.6 9.4,2.6", "#E0A92E", 1.4); break;
                }
                looks[k] = l; return l;
            }
        }

        /// <summary>z = height above the floor (while flying), spin in degrees (for the tree: how far it bends).</summary>
        public static void Draw(DrawingContext dc, ToyKind k, double spin, double z, bool shadow) { Draw(dc, k, spin, z, shadow, 0); }
        public static void Draw(DrawingContext dc, ToyKind k, double spin, double z, bool shadow, double clock)
        {
            if (Stands(k)) { Tree(dc, spin, z, shadow, clock); return; }
            Look l = Of(k);
            if (shadow) { double f = 1 / (1 + z * 0.02); dc.PushOpacity(f); dc.DrawEllipse(ShadowB, null, new Point(3, 9.5), 13 * (0.8 + 0.2 * f), 4.8 * (0.8 + 0.2 * f)); dc.Pop(); }
            dc.PushTransform(new TranslateTransform(0, -z)); dc.PushTransform(new RotateTransform(spin));
            Pen white = Ink.Line(Colors.White, 5.2), ink = Ink.Line(l.Ink, 1.6);
            foreach (Bit b in l.Body) dc.DrawGeometry(null, white, b.G);
            foreach (Bit b in l.Body) dc.DrawGeometry(null, ink, b.G);
            foreach (Bit b in l.Body) dc.DrawGeometry(Ink.Solid(b.Fill), null, b.G);
            bool clip = l.Clip != Geometry.Empty; if (clip) dc.PushClip(l.Clip ?? l.Body[l.Body.Count - 1].G);
            foreach (Bit b in l.Detail) if (b.Line) dc.DrawGeometry(null, Ink.Line(b.Fill, b.W), b.G); else dc.DrawGeometry(Ink.Solid(b.Fill), null, b.G);
            if (clip) dc.Pop(); dc.Pop();
            // light always comes from the top left, so it does not turn with the toy
            if (Rolls(k)) dc.DrawEllipse(ShineB, null, new Point(-3.6, -4.2), 4.6, 3.6);
            dc.Pop();
        }
        static readonly Brush ShadowB = Radial(Color.FromArgb(95, 20, 18, 34)), ShineB = Radial(Color.FromArgb(120, 255, 255, 255));
        static Brush Radial(Color c) { RadialGradientBrush g = new RadialGradientBrush(); g.GradientStops.Add(new GradientStop(c, 0)); g.GradientStops.Add(new GradientStop(Ink.A(c, c.A / 255.0 * 0.55), 0.55)); g.GradientStops.Add(new GradientStop(Ink.A(c, 0), 1)); g.Freeze(); return g; }

        // ------------------------------------------------------------------ the bamboo tree

        public const double TreeHeight = 142;
        static readonly double[,] stems = { { -9, 104, -5, 3.3 }, { 8.5, 118, 6, 3.4 }, { 0, 136, -1, 4.0 } };        // base x, height, lean, thickness
        static readonly Color[] cane = { Species.Hex("#6FB850"), Species.Hex("#79C158"), Species.Hex("#86CD63") };

        /// <summary>Three canes with leaves, swaying in a breeze. bend = degrees it is being pushed over.</summary>
        static void Tree(DrawingContext dc, double bend, double z, bool shadow, double clock)
        {
            if (shadow) { double f = 1 / (1 + z * 0.02); dc.PushOpacity(f); dc.DrawEllipse(ShadowB, null, new Point(9, 1.5), 31 * f, 8.5 * f); dc.Pop(); }
            dc.PushTransform(new TranslateTransform(0, -z)); Color ink = Species.Hex("#3C7330"), joint = Species.Hex("#4A8A3A"), shine = Species.Hex("#C9EFAE"), leafA = Species.Hex("#8ED66C"), leafB = Species.Hex("#6CBD52"), soil = Species.Hex("#8C6242");
            List<Geometry> canes = new List<Geometry>(), leaves = new List<Geometry>(); List<Color> cc = new List<Color>(), lc = new List<Color>(); StreamGeometry knots = new StreamGeometry(), shines = new StreamGeometry();
            using (StreamGeometryContext kx = knots.Open()) using (StreamGeometryContext sx = shines.Open())
                for (int s = 0; s < 3; s++)
                {
                    const int N = 9; double w = stems[s, 3], push = bend + 2.6 * Math.Sin(clock * 1.25 + s * 1.1) + 0.9 * Math.Sin(clock * 2.9 + s); Point[] c = new Point[N + 1]; Vector[] nn = new Vector[N + 1]; double a = stems[s, 2] * 0.4, x = stems[s, 0], y = 0;
                    for (int i = 0; i <= N; i++)
                    {
                        double q = (a + (stems[s, 2] + push) * i / N * 1.35) * U.Rad; c[i] = new Point(x, y); nn[i] = new Vector(Math.Cos(q), Math.Sin(q)); x += Math.Sin(q) * stems[s, 1] / N; y -= Math.Cos(q) * stems[s, 1] / N;
                    }
                    StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext gx = g.Open())
                    {
                        gx.BeginFigure(c[0] - nn[0] * w, true, true); for (int i = 1; i <= N; i++) gx.LineTo(c[i] - nn[i] * (w * (1 - 0.34 * i / N)), true, true);
                        double e = w * 0.66; gx.ArcTo(c[N] + nn[N] * e, new Size(e, e), 0, false, SweepDirection.Clockwise, true, true); for (int i = N - 1; i >= 0; i--) gx.LineTo(c[i] + nn[i] * (w * (1 - 0.34 * i / N)), true, true);
                    }
                    g.Freeze(); canes.Add(g); cc.Add(cane[s]);
                    for (int i = 1; i <= N; i++)
                    {
                        double r = w * (1 - 0.34 * i / N); Vector up = new Vector(nn[i].Y, -nn[i].X);
                        if (i < N) { kx.BeginFigure(c[i] - nn[i] * (r + 0.5), false, false); kx.QuadraticBezierTo(c[i] - up * 1.3, c[i] + nn[i] * (r + 0.5), true, true); sx.BeginFigure(c[i] - nn[i] * (r * 0.42) + up * 2.4, false, false); sx.LineTo(c[i] - nn[i] * (r * 0.42) + up * 6.6, true, true); }
                        if (i < 3 || (i + s) % 2 == 1 && i < N) continue;
                        // sprays of leaves on alternating sides
                        double sd = (i / 2 + s) % 2 == 0 ? 1 : -1, wind = push * 0.7 + 5 * Math.Sin(clock * 2.1 + i * 1.7 + s), b = Math.Atan2(nn[i].Y, nn[i].X) / U.Rad;
                        int n = i == N ? 4 : 3; for (int j = 0; j < n; j++)
                        {
                            double ang = i == N ? -150 + j * 40 + b + wind : (sd > 0 ? -38 + j * 34 : -142 - j * 34) + b + wind * (sd > 0 ? 1 : 1); double len = (i == N ? 20 : 21 - j * 2.2) * (0.88 + 0.12 * ((i + j) % 2));
                            leaves.Add(Shapes.Path(Leaf(c[i].X, c[i].Y, ang, len, 3.9))); lc.Add((i + j + s) % 2 == 0 ? leafA : leafB);
                        }
                    }
                }
            knots.Freeze(); shines.Freeze(); Geometry mound = Shapes.Path("M-21,2.6 C-22,-4.6 -12,-7.4 0,-7.4 C12,-7.4 22,-4.6 21,2.6 C15,6.8 -15,6.8 -21,2.6 Z"), grass = Shapes.Path("M-18,-2 L-16,-9 L-13.4,-4 L-11,-10.4 L-8.4,-4.6 L-4.6,-9.4 L-3,-4.6 L2.6,-9.4 L4,-4.6 L8.6,-10.4 L10.6,-4.4 L14.6,-9 L16.4,-3 L18.6,-6 L19,0 L-19,0 Z");
            Pen white = Ink.Line(Colors.White, 5.2), line = Ink.Line(ink, 1.5);
            foreach (Geometry g in canes) dc.DrawGeometry(null, white, g); foreach (Geometry g in leaves) dc.DrawGeometry(null, white, g); dc.DrawGeometry(null, white, mound); dc.DrawGeometry(null, white, grass);
            for (int i = 0; i < canes.Count; i++) { dc.DrawGeometry(null, line, canes[i]); dc.DrawGeometry(Ink.Solid(cc[i]), null, canes[i]); }
            dc.DrawGeometry(null, Ink.Line(joint, 1.5), knots); dc.DrawGeometry(null, Ink.Line(shine, 1.2), shines);
            foreach (Geometry g in leaves) dc.DrawGeometry(null, Ink.Line(ink, 1.3), g); for (int i = 0; i < leaves.Count; i++) dc.DrawGeometry(Ink.Solid(lc[i]), null, leaves[i]);
            dc.DrawGeometry(null, Ink.Line(Species.Hex("#5B3A22"), 1.5), mound); dc.DrawGeometry(Ink.Solid(soil), null, mound); dc.DrawGeometry(Ink.Solid(leafB), Ink.Line(ink, 0.9), grass); dc.DrawEllipse(Ink.Solid(Color.FromArgb(60, 255, 240, 220)), null, new Point(-6, 1.4), 9, 1.7);
            dc.Pop();
        }

        // ------------------------------------------------------------------ small things

        static readonly Geometry Pad = Shapes.Path("M0,5.2 C-3.4,5.4 -4.6,2.8 -3,0.8 C-1.8,-0.8 1.8,-0.8 3,0.8 C4.6,2.8 3.4,5.4 0,5.2 Z M-5.4,-0.6 A1.7,2.1 0 1 1 -2.4,-1.8 A1.7,2.1 0 1 1 -5.4,-0.6 Z M-2.6,-3.6 A1.6,2.2 0 1 1 0.4,-3.8 A1.6,2.2 0 1 1 -2.6,-3.6 Z M0.6,-3.8 A1.6,2.2 0 1 1 3.4,-3.4 A1.6,2.2 0 1 1 0.6,-3.8 Z M3,-1.4 A1.7,2.1 0 1 1 5.8,-0.4 A1.7,2.1 0 1 1 3,-1.4 Z");
        /// <summary>A paw print pointing up.</summary>
        public static void Print(DrawingContext dc, Color c) { dc.DrawGeometry(null, Ink.Line(Color.FromArgb(200, 255, 255, 255), 1.6), Pad); dc.DrawGeometry(Ink.Solid(c), null, Pad); }
        /// <summary>The same print without the white edge.</summary>
        public static void Pads(DrawingContext dc, Color c) { dc.DrawGeometry(Ink.Solid(c), null, Pad); }

        /// <summary>A little computer mouse with the pressed button lit up. 1 left, 2 right, 3 middle, 4/5 wheel up/down.</summary>
        public static void MouseBadge(DrawingContext dc, int button)
        {
            Brush body = Ink.Solid(Species.Hex("#F4F4F1")), lit = Ink.Solid(Species.Hex("#45C46B")); Pen halo = Ink.Line(Colors.White, 3.6), ink = Ink.Line(Species.Hex("#5C5F68"), 1.2); Rect r = new Rect(-7.5, -11, 15, 22);
            dc.DrawRoundedRectangle(null, halo, r, 7.5, 7.5); dc.DrawRoundedRectangle(body, ink, r, 7.5, 7.5); RectangleGeometry g = new RectangleGeometry(r, 7.5, 7.5); g.Freeze();
            dc.PushClip(g); if (button == 1) dc.DrawRectangle(lit, null, new Rect(-7.5, -11, 7.5, 9.5)); if (button == 2) dc.DrawRectangle(lit, null, new Rect(0, -11, 7.5, 9.5)); dc.Pop();
            dc.DrawLine(ink, new Point(-7, -1.5), new Point(7, -1.5)); dc.DrawLine(ink, new Point(0, -10.6), new Point(0, -1.5)); dc.DrawRoundedRectangle(button >= 3 ? lit : body, ink, new Rect(-1.7, -8.6, 3.4, 5.4), 1.7, 1.7); dc.DrawRoundedRectangle(null, ink, r, 7.5, 7.5);
            if (button >= 4) { double s = button == 4 ? -1 : 1; dc.DrawGeometry(null, Ink.Line(Species.Hex("#45C46B"), 1.7), Shapes.Poly(new Point[] { new Point(-2.6, 3.2 - s), new Point(0, 4.4 + s), new Point(2.6, 3.2 - s) }, false)); }
        }
    }

    /// <summary>A toy lying on the desktop that can be thrown, bounces off the screen edges and comes to rest. The tree hops and sways instead.</summary>
    sealed class ToyBody
    {
        public ToyKind Kind; public double X, Y, VX, VY, Z, VZ, Spin, SpinV; public bool Held, Carried; double px, held;
        public bool Resting { get { return !Held && !Carried && Z <= 0 && Math.Abs(VX) + Math.Abs(VY) < 1 && Math.Abs(SpinV) < 2; } }

        public void Throw(double vx, double vy, double k)
        {
            double s = Math.Sqrt(vx * vx + vy * vy), cap = (Toys.Stands(Kind) ? 900 : 2400) * k; if (s > cap) { vx *= cap / s; vy *= cap / s; s = cap; }
            VX = vx; VY = vy; VZ = Math.Min(430, s / k * 0.24); Held = Carried = false;
        }
        public void Step(double dt, double k, double radius, Func<double, double, bool> onScreen)
        {
            bool tree = Toys.Stands(Kind); double speed = dt > 0 ? (X - px) / dt : 0; px = X;
            if (tree)
            {
                // bends against the direction it is moved in, then swings back
                if (Math.Abs(speed) > 6000 * k) speed = 0; held = U.Approach(held, speed / k, 14, dt); double goal = U.Clamp(-held * 0.045, -34, 34); SpinV += ((goal - Spin) * 90 - SpinV * 5.2) * dt; Spin += SpinV * dt;
            }
            if (Held || Carried) { Z = VZ = 0; if (!tree) Spin = U.Approach(Spin, Math.Round(Spin / 360) * 360, 8, dt); return; }
            VZ -= 1700 * dt; Z += VZ * dt; if (Z <= 0) { Z = 0; VZ = VZ < -90 ? -VZ * (tree ? 0.25 : 0.48) : 0; }
            bool rolls = Toys.Rolls(Kind); double drag = Z > 0.5 ? 0.35 : rolls ? 1.7 : 3.6; VX *= Math.Exp(-drag * dt); VY *= Math.Exp(-drag * dt); if (Z <= 0 && Math.Sqrt(VX * VX + VY * VY) < 9 * k) VX = VY = 0;
            double nx = X + VX * dt, ny = Y + VY * dt;
            if (!onScreen(nx + Math.Sign(VX) * radius, Y)) { VX = -VX * 0.62; nx = X; }
            if (!onScreen(nx, ny + Math.Sign(VY) * radius)) { VY = -VY * 0.62; ny = Y; }
            X = nx; Y = ny; if (tree) return;
            double run = Math.Abs(VX) > Math.Abs(VY) * 0.3 ? VX : VY; if (Math.Abs(VX) + Math.Abs(VY) > 1) Spin += run * dt / Math.Max(1, radius) * 57.3 * (rolls ? 1 : 0.55);
            if (!rolls && Z <= 0 && Math.Abs(VX) + Math.Abs(VY) < 160 * k) Spin = U.Approach(Spin, Math.Round(Spin / 360) * 360, 9, dt);          // settles the right way up
        }
    }
}
