using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Hats and accessories. They are built from the same 3D pieces as the pets, so they turn, tilt and get the sticker outline too.</summary>
    static class Wardrobe
    {
        public static readonly string[] Names = { "None", "Santa hat", "Party hat", "Crown", "Ribbon", "Scarf", "Shades", "Flower", "Headphones", "Nightcap" };

        static Part New(List<Part> l, Color c, Color ink, double depth)
        {
            Part q = new Part(); q.Fill = Ink.Body(c); q.Depth = depth; q.CreaseFrom = 0; q.CreaseW = 0.6; q.CreaseC = ink; q.NoShadow = true; l.Add(q); return q;
        }
        static Color H(string s) { return Species.Hex(s); }

        public static void Add(Painter pt, Species s, Pose p, Skel k, Wear w, List<Part> l)
        {
            if (w == Wear.None) return;
            Ball3 h = k.Head; double top = h.R.Z, hd = h.C.Y + 0.12 * h.C.Z + 2.0;
            bool facing = h.M.Mul(new V3(1, 0, 0)).Dot(Cam.View) > 0;
            // hats sit in front of the ears when we look at the face, behind them from the back
            double over = hd + 0.012;
            switch (w)
            {
                case Wear.Santa: Cap(l, s, p, h, over, H("#DE3B40"), H("#8E1E28"), H("#FFFDF8"), H("#B9A9A0"), false); break;
                case Wear.Nightcap: Cap(l, s, p, h, over, H("#6F86D6"), H("#3B4A8C"), H("#FFF4D6"), H("#B7A67E"), true); break;
                case Wear.Party:
                    {
                        Color a = H("#FF7BA5"), b = H("#FFD65C"), ink = H("#A23C62"); V3 lo = h.At(-1, 0, top * 0.90), hi = h.At(-3 - p.EarSwing * 4, 0, top + 21);
                        Part q = New(l, a, ink, over); q.P.Add(Prim.Cap(lo, 8.6, hi, 1.2));
                        q.After = delegate(DrawingContext dc, Geometry g)
                        {
                            dc.PushClip(g); for (int i = 0; i < 4; i++) { double t = 0.10 + i * 0.25; Point c0 = Cam.P(V3.Lerp(lo, hi, t)); double r = 8.6 * (1 - t) + 1; dc.DrawLine(Ink.Line(i % 2 == 0 ? b : H("#7FD6E8"), 2.0), new Point(c0.X - r - 2, c0.Y + 2.4), new Point(c0.X + r + 2, c0.Y - 2.4)); } dc.Pop();
                        };
                        Part pom = New(l, b, H("#B98A1E"), over + 0.001); pom.P.Add(Prim.Dot(hi, 3.2)); break;
                    }
                case Wear.Crown:
                    {
                        Color gold = H("#FFCF4A"), ink = H("#A8740F"); Part back = New(l, H("#E0A92E"), ink, over), front = New(l, gold, ink, over + 0.001); double z = top * 0.86, r = 9.4;
                        for (int i = 0; i < 7; i++)
                        {
                            double a = i * U.Tau / 7; V3 b = h.At(-1 + r * Math.Cos(a), r * Math.Sin(a), z + 0.5), t = h.At(-1 + r * 1.12 * Math.Cos(a), r * 1.12 * Math.Sin(a), z + 9.5);
                            V3 n = h.At(-1 + r * Math.Cos(a + U.Tau / 7), r * Math.Sin(a + U.Tau / 7), z + 0.5); bool near = b.Y > h.At(-1, 0, z).Y;
                            Part q = near ? front : back; q.P.Add(Prim.Cap(b, 2.6, t, 1.0)); q.P.Add(Prim.Cap(b, 2.4, n, 2.4));
                        }
                        front.After = delegate(DrawingContext dc, Geometry g)
                        {
                            for (int i = 0; i < 7; i++) { double a = i * U.Tau / 7; V3 b = h.At(-1 + (r + 2.2) * Math.Cos(a), (r + 2.2) * Math.Sin(a), z + 0.8); if ((b - h.At(-1, 0, z)).Y > 1.5) dc.DrawEllipse(Ink.Solid(i % 2 == 0 ? H("#E5484D") : H("#4FA8E8")), null, Cam.P(b), 1.2, 1.2); }
                        };
                        break;
                    }
                case Wear.Ribbon: Bow(pt, l, k, s, H("#FF6F9C"), h.At(h.R.X * 0.30, -h.R.Y * 0.52, top * 0.92), 1.05); break;
                case Wear.Flower:
                    {
                        V3 c = h.At(h.R.X * 0.34, h.R.Y * 0.50, top * 0.88); bool near = c.Y > h.C.Y - 4; Part q = New(l, H("#FFFDFD"), H("#D08AA0"), near ? over : hd - 0.03); V3 a1 = h.M.Mul(new V3(-0.2, 0.75, -0.6)).Norm, a2 = h.M.Mul(new V3(-0.55, -0.35, 0.75)).Norm;
                        for (int i = 0; i < 5; i++) { double a = i * U.Tau / 5; q.P.Add(Prim.Dot(c + a1 * (3.7 * Math.Cos(a)) + a2 * (3.7 * Math.Sin(a)), 2.9)); }
                        q.P.Add(Prim.Dot(c, 2.5)); q.After = delegate(DrawingContext dc, Geometry g) { dc.DrawEllipse(Ink.Solid(H("#FFC53D")), Ink.Line(H("#D9942A"), 0.5), Cam.P(c), 2.2, 2.2); }; break;
                    }
                case Wear.Scarf:
                    {
                        Color c = H("#E5575C"), ink = H("#8E2A35"), lt = H("#FFD9A8"); V3 ax = (h.C - k.Chest).Norm, ct = V3.Lerp(k.Chest, h.C, 0.34), fw = k.R.Mul(new V3(1, 0, 0)); fw = (fw - ax * fw.Dot(ax)).Norm; V3 sd = k.R.Mul(new V3(0, 1, 0)); sd = (sd - ax * sd.Dot(ax)).Norm;
                        double r = k.ChestR * 0.90, a0 = Math.Atan2(Cam.View.Dot(sd), Cam.View.Dot(fw)); double dep = Math.Max(k.Chest.Y + 0.12 * k.Chest.Z - 1.4, hd - 0.05); if (h.C.Y < k.Chest.Y - 6) dep = k.Chest.Y + 0.12 * k.Chest.Z - 1.4;
                        Part q = New(l, c, ink, dep); V3 prev = new V3();
                        for (int i = 0; i <= 10; i++) { double a = a0 + (i / 10.0 - 0.5) * Math.PI * 1.04; V3 v = ct + (fw * Math.Cos(a) + sd * Math.Sin(a)) * r; if (i > 0) q.P.Add(Prim.Cap(prev, 3.7, v, 3.7)); prev = v; }
                        V3 kn = ct + (fw * Math.Cos(0.55) + sd * -Math.Sin(0.55)) * (r + 1.5); double sw = p.EarSwing * 6;
                        if ((kn - ct).Dot(Cam.View) > 0) { V3 e = kn + new V3(-sw, 0.5, -12); Part t = New(l, c, ink, dep + 0.002); t.P.Add(Prim.Cap(kn, 2.6, e, 3.4)); t.After = delegate(DrawingContext dc, Geometry g) { dc.PushClip(g); Point a = Cam.P(V3.Lerp(kn, e, 0.62)), b = Cam.P(V3.Lerp(kn, e, 0.95)); dc.DrawLine(Ink.Line(lt, 1.5), new Point(a.X - 6, a.Y), new Point(a.X + 6, a.Y)); dc.DrawLine(Ink.Line(lt, 1.5), new Point(b.X - 6, b.Y), new Point(b.X + 6, b.Y)); dc.Pop(); }; }
                        break;
                    }
                case Wear.Shades:
                    {
                        if (!facing) break; Part q = new Part(); q.Depth = hd + 0.003; q.NoShadow = true; q.Fill = null; l.Add(q);
                        q.After = delegate(DrawingContext dc, Geometry g)
                        {
                            Pen frame = Ink.Line(H("#17171C"), 1.7); Matrix a, b; double fa = h.Frame(s.EyeAz, s.EyeEl + 2, out a), fb = h.Frame(-s.EyeAz, s.EyeEl + 2, out b); double r = s.EyeR;
                            if (h.Frame(0, s.EyeEl + 6, out a) > 0.05) dc.DrawLine(frame, Cam.P(h.Surface(13, s.EyeEl + 7)), Cam.P(h.Surface(-13, s.EyeEl + 7)));
                            for (int sd2 = -1; sd2 <= 1; sd2 += 2)
                            {
                                Matrix m; if (h.Frame(sd2 * 68, s.EyeEl + 10, out m) > 0.05) dc.DrawLine(frame, Cam.P(h.Surface(sd2 * (s.EyeAz + 12), s.EyeEl + 6)), Cam.P(h.Surface(sd2 * 84, s.EyeEl + 14)));
                                if (h.Frame(sd2 * s.EyeAz, s.EyeEl + 1, out m) <= 0.05) continue;
                                dc.PushTransform(new MatrixTransform(m)); Rect rc = new Rect(-r * 1.55, -r * 1.25, r * 3.1, r * 2.5);
                                dc.DrawRoundedRectangle(Ink.Solid(H("#1B1B22")), Ink.Line(H("#FFFFFF"), s.Contour ? 0.01 : 0.9), rc, r * 0.8, r * 1.0);
                                dc.PushClip(new RectangleGeometry(rc, r * 0.8, r * 1.0)); dc.DrawLine(Ink.Line(Color.FromArgb(120, 190, 215, 255), 1.7), new Point(-r * 1.1, r * 0.9), new Point(r * 0.2, -r * 1.3)); dc.DrawLine(Ink.Line(Color.FromArgb(80, 190, 215, 255), 0.8), new Point(-r * 0.4, r * 1.1), new Point(r * 0.9, -r * 1.2)); dc.Pop(); dc.Pop();
                            }
                        };
                        break;
                    }
                case Wear.Headphones:
                    {
                        Color c = s.Accent, ink = H("#2A2833"); Part band = New(l, H("#3A3844"), ink, over); V3 prev = new V3(); double ry = h.R.Y + 2.2, rz = h.R.Z + 2.6;
                        for (int i = 0; i <= 12; i++) { double a = (i / 12.0) * Math.PI; V3 v = h.At(-1, Math.Cos(a) * ry, Math.Sin(a) * rz - 1); if (i > 0) band.P.Add(Prim.Cap(prev, 1.9, v, 1.9)); prev = v; }
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            V3 v = h.At(0, sd * (h.R.Y + 1.2), -1.5); bool near = v.Y > h.C.Y - 3; Part q = New(l, c, ink, near ? over + 0.002 : hd - 0.03); q.P.Add(Prim.Egg(new Ball3(v, h.M, new V3(6.6, 3.8, 7.4))));
                            Ball3 o = new Ball3(h.At(0, sd * (h.R.Y + 3.4), -1.5), h.M, new V3(4.0, 1.8, 4.6)); bool outw = h.M.Mul(new V3(0, sd, 0)).Dot(Cam.View) > 0;
                            if (outw) q.After = delegate(DrawingContext dc, Geometry g) { List<Prim> t = new List<Prim>(); t.Add(Prim.Egg(o)); dc.DrawGeometry(Ink.Body(Ink.Light(c, 0.45)), null, Shapes.Build(t, 0, 0)); };
                        }
                        break;
                    }
            }
        }

        /// <summary>Floppy pointed cap with a fluffy brim and a pom-pom.</summary>
        static void Cap(List<Part> l, Species s, Pose p, Ball3 h, double over, Color c, Color ink, Color trim, Color trimInk, bool stars)
        {
            double top = h.R.Z, sw = p.EarSwing * 9; V3 a = h.At(-1.5, 0, top * 0.92), b = h.At(-4.5 - sw * 0.3, 1.5, top + 10), m = h.At(-9 - sw, 6, top + 15.5), t = h.At(-13 - sw * 1.4, 10.5, top + 11), e = h.At(-15 - sw * 1.6, 13, top + 5);
            Part q = New(l, c, ink, over); q.P.Add(Prim.Cap(a, 10.4, b, 6.8)); q.P.Add(Prim.Cap(b, 6.8, m, 4.4)); q.P.Add(Prim.Cap(m, 4.4, t, 3.0)); q.P.Add(Prim.Cap(t, 3.0, e, 2.2));
            if (stars) q.After = delegate(DrawingContext dc, Geometry g) { dc.PushClip(g); Brush y = Ink.Solid(Species.Hex("#FFE28A")); double[,] at = { { 3, -5, 6 }, { 3, 4, 9 }, { -2, -1, 13 }, { 5, 7, 3 } }; for (int i = 0; i < 4; i++) dc.DrawEllipse(y, null, Cam.P(h.At(at[i, 0], at[i, 1], top + at[i, 2] - 2)), 1.0, 1.0); dc.Pop(); };
            Part br = New(l, trim, trimInk, over + 0.001);                // brim: a fluffy ring of puffs
            for (int i = 0; i < 11; i++) { double an = i * U.Tau / 11; br.P.Add(Prim.Dot(h.At(-1.5 + 9.8 * Math.Cos(an), 10.8 * Math.Sin(an), top * 0.84), 3.5)); }
            br.P.Add(Prim.Egg(new Ball3(h.At(-1.5, 0, top * 0.86), h.M, new V3(10, 11, 2.6))));
            br.CreaseW = 0.5; Part pom = New(l, trim, trimInk, over + 0.002); pom.P.Add(Prim.Dot(e, 4.0));
        }

        /// <summary>A ribbon bow, facing outwards from wherever it is pinned.</summary>
        public static void Bow(Painter pt, List<Part> l, Skel k, Species s, Color c, V3 at, double size)
        {
            Color ink = Ink.Dark(c, 0.5); V3 sd = k.R.Mul(new V3(0, 1, 0)), up = k.R.Mul(new V3(0.15, 0, 1)); double dep = at.Y + 0.12 * at.Z + 0.5; double hd = k.Head.C.Y + 0.12 * k.Head.C.Z + 2.0;
            if ((at - k.Head.C).Z > 4) dep = at.Y > k.Head.C.Y - 8 ? hd + 0.02 : hd - 0.04; else if (k.R.Mul(new V3(1, 0, 0)).Dot(Cam.View) < -0.05) dep = k.Chest.Y - 40;
            Part q = New(l, c, ink, dep);
            for (int i = -1; i <= 1; i += 2) { V3 o = at + sd * (i * 6.6 * size); q.P.Add(Prim.Cap(at, 1.1 * size, o + up * (2.0 * size), 2.8 * size)); q.P.Add(Prim.Cap(at, 1.1 * size, o - up * (2.0 * size), 2.8 * size)); q.P.Add(Prim.Tri(at, o + up * (2 * size), o - up * (2 * size))); }
            Part n = New(l, Ink.Light(c, 0.12), ink, dep + 0.001); n.P.Add(Prim.Dot(at, 2.5 * size));
        }
    }
}
