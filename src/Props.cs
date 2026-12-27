using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Things pets hold, hug, run in or roll in. Built from the same 3D pieces as the pets, so paws really go around them.</summary>
    static class Props
    {
        static Color H(string s) { return Species.Hex(s); }
        static double Key(V3 w) { return w.Y + 0.12 * w.Z; }
        static Part New(List<Part> l, Color c, Color ink, double depth)
        {
            Part q = new Part(); q.Fill = Ink.Body(c); q.Depth = depth; q.CreaseFrom = 0; q.CreaseW = 0.65; q.CreaseC = ink; l.Add(q); return q;
        }
        static readonly Color Green = H("#7CC35A"), GreenD = H("#3F7A33"), Leaf = H("#93D672"), LeafD = H("#4E8F3C"), Bark = H("#C9AE92"), BarkD = H("#7D6350"), Gum = H("#86C9A6"), GumD = H("#3F7F67");

        public static void Add(Species s, Pose p, Skel k, DrawOpts o, List<Part> l)
        {
            double a = U.Clamp01(p.Prop); if (a < 0.05) return;
            switch (p.Item)
            {
                case PropKind.Bamboo: Stalk(p, k, a, l); break;
                case PropKind.Seed: SeedInPaws(k, a, l); break;
                case PropKind.Trunk: Trunk(s, p, k, a, o, l); break;
                case PropKind.Wheel: Wheel(s, k, a, o, l); break;
                case PropKind.Puddle: Puddle(s, p, k, a, l); break;
                case PropKind.Laptop: Laptop(s, k, a, l); break;
            }
        }

        static double Arm(Skel k, int i) { return Key(k.Leg[i][0] * 0.35 + k.Leg[i][2] * 0.65); }

        /// <summary>A pointed leaf made of two tapered pieces.</summary>
        static void AddLeaf(Part q, V3 at, V3 dir, double len, double w)
        {
            V3 m = at + dir * (len * 0.45), e = at + dir * len; q.P.Add(Prim.Cap(at, w * 0.3, m, w)); q.P.Add(Prim.Cap(m, w, e, w * 0.16));
        }

        /// <summary>A bamboo stalk held in both paws, leaves at the top end.</summary>
        static void Stalk(Pose p, Skel k, double a, List<Part> l)
        {
            V3 lf = k.Leg[0][3], rt = k.Leg[1][3], d = (rt - lf); if (d.Len < 1) return; d = d.Norm; V3 up = new V3(0, 0, 1);
            double dep = Math.Min(Arm(k, 0), Arm(k, 1)) - 0.05; V3 e0 = lf - d * (9 * a), e1 = rt + d * (15 * a);
            Part lv = New(l, Leaf, LeafD, dep - 0.02); V3 side = d.Cross(up).Norm;
            AddLeaf(lv, e1, (d * 0.75 + up * 0.75).Norm, 15 * a, 2.7); AddLeaf(lv, e1, (d * 1.0 - up * 0.25 + side * 0.2).Norm, 14 * a, 2.6); AddLeaf(lv, rt + d * (8 * a), (up * 1.0 + d * 0.15 - side * 0.2).Norm, 13 * a, 2.5);
            Part q = New(l, Green, GreenD, dep); double r = 2.9 * a; q.P.Add(Prim.Cap(e0, r, e1, r * 0.92));
            q.After = delegate(DrawingContext dc, Geometry g)
            {
                dc.PushClip(g); double len = (e1 - e0).Len;
                for (double x = 6; x < len - 2; x += 9.5) { Point c = Cam.P(e0 + d * x), c2 = Cam.P(e0 + d * (x + 0.01)); Vector v = Cam.D(d); if (v.Length < 0.05) break; v.Normalize(); Vector n = new Vector(-v.Y, v.X) * (r * 1.2); dc.DrawLine(Ink.Line(LeafD, 1.3), c - n, c + n); dc.DrawLine(Ink.Line(H("#C6EFA8"), 0.7), c - n + v * 1.2, c + n + v * 1.2); }
                dc.Pop();
            };
        }

        /// <summary>A sunflower seed, nearly as big as the head that is nibbling it.</summary>
        static void SeedInPaws(Skel k, double a, List<Part> l)
        {
            V3 c = (k.Leg[0][3] + k.Leg[1][3]) * 0.5 + new V3(0, 0, 2.5); double dep = Math.Min(Arm(k, 0), Arm(k, 1)) - 0.05;
            Part q = New(l, H("#5B524B"), H("#2E2824"), dep); V3 up = new V3(0, 0, 1); q.P.Add(Prim.Cap(c - up * (1.6 * a), 5.4 * a, c + up * (8.6 * a), 1.0 * a));
            q.After = delegate(DrawingContext dc, Geometry g)
            {
                Point t = Cam.P(c + up * (8.6 * a)), b = Cam.P(c - up * (6.2 * a)); dc.PushClip(g); Pen w = Ink.Line(H("#F3EBDD"), 0.9);
                for (int i = -1; i <= 1; i++) { StreamGeometry sg = new StreamGeometry(); using (StreamGeometryContext x = sg.Open()) { x.BeginFigure(t, false, false); x.QuadraticBezierTo(new Point((t.X + b.X) / 2 + i * 4.4, (t.Y + b.Y) / 2 + 1), new Point(b.X + i * 1.6, b.Y), true, true); } sg.Freeze(); dc.DrawGeometry(null, w, sg); }
                dc.Pop();
            };
        }

        /// <summary>A gum tree, just beside the pet.</summary>
        static void Trunk(Species s, Pose p, Skel k, double a, DrawOpts o, List<Part> l)
        {
            double sway = 1.6 * Math.Sin(o.Clock * 1.3); V3 b = k.Ground(s.Hot - 9, p.PropY, 0), t = b + new V3(sway * 0.5, 0, 96 * a), m = b + new V3(sway * 0.1 - 1, 0, 48 * a); double dep = Math.Min(b.Y + 0.12 * k.Head.C.Z, Math.Max(Arm(k, 0), Arm(k, 1)) - 0.05);
            Part lv = New(l, Gum, GumD, dep - 0.03);
            for (int i = 0; i < 3; i++)
            {
                int sd = i % 2 == 0 ? 1 : -1; V3 f = V3.Lerp(m, t, i == 0 ? 0.62 : i == 1 ? 0.86 : 1.0), dir = new V3(sd * 0.85, 0.1, 0.55).Norm; V3 tip = f + dir * (12 * a); lv.P.Add(Prim.Cap(f, 1.0, tip, 0.8));
                double w = Math.Sin(o.Clock * 1.7 + i) * 0.12; AddLeaf(lv, tip, new V3(sd * 0.75 + w, 0, 0.7).Norm, 12 * a, 2.9); AddLeaf(lv, tip, new V3(sd * 1.0 + w, 0.1, -0.35).Norm, 12 * a, 2.9); AddLeaf(lv, V3.Lerp(f, tip, 0.45), new V3(sd * 0.25 + w, 0, 1).Norm, 10 * a, 2.6);
            }
            Part q = New(l, Bark, BarkD, dep); q.P.Add(Prim.Cap(b, 6.2, m, 5.2)); q.P.Add(Prim.Cap(m, 5.2, t, 4.6)); q.P.Add(Prim.Cap(b, 6.2, b + new V3(0, 0, 0.5), 8.2));
            q.After = delegate(DrawingContext dc, Geometry g)
            {
                dc.PushClip(g); Pen w = Ink.Line(Species.Mix(Bark, BarkD, 0.45), 1.2);
                for (int i = 0; i < 9; i++) { V3 v = V3.Lerp(b, t, 0.08 + i * 0.105); Point c = Cam.P(v); double off = i % 2 == 0 ? -3.4 : 1.2; dc.DrawLine(w, new Point(c.X + off, c.Y), new Point(c.X + off + 2.6, c.Y + 0.8)); }
                Point tp = Cam.P(t); dc.DrawEllipse(Ink.Solid(H("#EAD8C0")), Ink.Line(BarkD, 0.7), new Point(tp.X, tp.Y - 0.8), 4.2, 2.0); dc.DrawEllipse(null, Ink.Line(BarkD, 0.6), new Point(tp.X, tp.Y - 0.8), 1.9, 0.9); dc.Pop();
            };
        }

        /// <summary>A running wheel around the pet. The rungs keep turning while it runs.</summary>
        static void Wheel(Species s, Skel k, double a, DrawOpts o, List<Part> l)
        {
            const int N = 30; double r = 41 * a, w = 15, cx = (s.HipX + s.ChestX) * 0.5 + 3, cz = r + 3, turn = -o.Clock * 5.2; Color rim = H("#8FC7EE"), ink = H("#3D6C92"), rung = H("#C9E5F8"), leg = H("#F4B860");
            V3 near0 = k.Ground(cx, w, 0), far0 = k.Ground(cx, -w, 0); double nearY = near0.Y > far0.Y ? w : -w;
            Part stand = New(l, leg, H("#A8740F"), -200); V3 hub = k.Ground(cx, -nearY * 1.15, cz); stand.P.Add(Prim.Cap(k.Ground(cx - 26, -nearY * 1.15, 1.5), 2, hub, 2)); stand.P.Add(Prim.Cap(k.Ground(cx + 26, -nearY * 1.15, 1.5), 2, hub, 2)); stand.P.Add(Prim.Dot(hub, 3.4));
            Part back = New(l, rim, ink, -199), bars = New(l, rung, ink, -198), front = New(l, rim, ink, 400); back.NoShadow = bars.NoShadow = true;
            for (int i = 0; i < N; i++)
            {
                double q0 = i * U.Tau / N, q1 = (i + 1) * U.Tau / N; V3 u0 = new V3(Math.Cos(q0), 0, Math.Sin(q0)) * r, u1 = new V3(Math.Cos(q1), 0, Math.Sin(q1)) * r;
                back.P.Add(Prim.Cap(k.Ground(cx + u0.X, -nearY, cz + u0.Z), 1.5, k.Ground(cx + u1.X, -nearY, cz + u1.Z), 1.5)); front.P.Add(Prim.Cap(k.Ground(cx + u0.X, nearY, cz + u0.Z), 1.6, k.Ground(cx + u1.X, nearY, cz + u1.Z), 1.6));
            }
            for (int i = 0; i < 14; i++) { double q = turn + i * U.Tau / 14; V3 u = new V3(Math.Cos(q), 0, Math.Sin(q)) * r; bars.P.Add(Prim.Cap(k.Ground(cx + u.X, -nearY, cz + u.Z), 1.0, k.Ground(cx + u.X, nearY, cz + u.Z), 1.0)); }
        }

        /// <summary>A fresh, inviting mud puddle.</summary>
        static void Puddle(Species s, Pose p, Skel k, double a, List<Part> l)
        {
            Color mud = H("#8A5A3C"), dark = H("#5B3823"); double cx = (s.HipX + s.ChestX) * 0.5 + 6; Part q = New(l, mud, dark, -300); q.NoShadow = true; double[,] e = { { 0, 0, 36, 25 }, { 20, 9, 24, 18 }, { -21, -7, 23, 17 }, { 11, -14, 21, 14 }, { -13, 12, 22, 14 } };
            for (int i = 0; i < 5; i++) q.P.Add(Prim.Egg(new Ball3(k.Ground(cx + e[i, 0] * a, e[i, 1] * a, 0.2), k.R0, new V3(e[i, 2] * a, e[i, 3] * a, 0.6))));
            q.After = delegate(DrawingContext dc, Geometry g) { Point c = Cam.P(k.Ground(cx, 0, 0)); dc.PushClip(g); dc.DrawEllipse(Ink.Solid(Species.Mix(mud, dark, 0.35)), null, new Point(c.X + 2, c.Y + 1.5), 30 * a, 7.6 * a); dc.DrawEllipse(Ink.Solid(Color.FromArgb(70, 255, 235, 215)), null, new Point(c.X - 27 * a, c.Y - 1), 7 * a, 1.7 * a); dc.Pop(); };
            if (p.Tap > 0.05)
            {
                Part d = New(l, mud, dark, 300); d.NoShadow = true; double b = 1 - p.Tap; V3 c = k.Ground(cx, 0, 2);
                for (int i = 0; i < 9; i++) { double q0 = i * U.Tau / 9 + 0.3, far = 26 + 26 * b, up = 34 * b * (1 - b) * 3 + 5; d.P.Add(Prim.Dot(c + new V3(Math.Cos(q0) * far, Math.Sin(q0) * far * 0.8, up * (0.7 + 0.3 * (i % 3))), (1.4 + (i % 3) * 0.7) * Math.Min(1, p.Tap * 2))); }
            }
        }

        /// <summary>A tiny laptop with the pet's own sticker on the lid.</summary>
        static void Laptop(Species s, Skel k, double a, List<Part> l)
        {
            double x0 = s.Hot - 5, x1 = s.Hot + 7, w = 12 * a; Color shell = H("#D9DCE4"), ink = H("#6B7080"); V3 b0 = k.Ground(x0, -w, 1.4), b1 = k.Ground(x0, w, 1.4), b2 = k.Ground(x1, w, 1.4), b3 = k.Ground(x1, -w, 1.4), t0 = k.Ground(x1 + 4.5, -w, 1.4 + 15 * a), t1 = k.Ground(x1 + 4.5, w, 1.4 + 15 * a);
            Part q = New(l, H("#B9BECB"), ink, Math.Min(Arm(k, 0), Arm(k, 1)) - 0.1); Quad(q, b0, b1, b2, b3, 1.1);
            bool lid = k.Ground(1, 0, 0).Y > k.Ground(0, 0, 0).Y; Part sc = New(l, lid ? shell : H("#2B2E38"), ink, lid ? Key((b2 + b3) * 0.5) + 6 : Key((b2 + b3) * 0.5) - 6); Quad(sc, b3, b2, t1, t0, 1.1);
            V3 c = (b2 + b3 + t0 + t1) * 0.25, u = (b3 - b2) * (1 / Math.Max(1, (b3 - b2).Len)), v = (t0 - b3).Norm;
            sc.After = delegate(DrawingContext dc, Geometry g)
            {
                Vector du = Cam.D(u), dv = Cam.D(v) * -1; if (Math.Abs(du.X * dv.Y - du.Y * dv.X) < 0.12) return; Point o = Cam.P(c); dc.PushClip(g); dc.PushTransform(new MatrixTransform(new Matrix(du.X, du.Y, dv.X, dv.Y, o.X, o.Y)));
                if (lid) { dc.PushTransform(new ScaleTransform(0.75 * a, 0.75 * a)); Toys.Pads(dc, s.Accent); dc.Pop(); }
                else { dc.DrawRectangle(Ink.Solid(H("#5B7FD8")), null, new Rect(-w + 1.2, -6 * a, Math.Max(0, 2 * w - 2.4), 12 * a)); for (int i = 0; i < 4; i++) dc.DrawLine(Ink.Line(Color.FromArgb(220, 255, 255, 255), 0.9), new Point(-w + 4, -3.6 + i * 2.5), new Point(-w + 9 + (i * 5) % 9, -3.6 + i * 2.5)); }
                dc.Pop(); dc.Pop();
            };
        }
        static void Quad(Part q, V3 a, V3 b, V3 c, V3 d, double r)
        {
            q.P.Add(Prim.Tri(a, b, c)); q.P.Add(Prim.Tri(a, c, d)); q.P.Add(Prim.Cap(a, r, b, r)); q.P.Add(Prim.Cap(b, r, c, r)); q.P.Add(Prim.Cap(c, r, d, r)); q.P.Add(Prim.Cap(d, r, a, r));
        }
    }
}
