using System;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Eyes, nose, mouth and blush. Everything is drawn on little planes lying on the head, so faces turn with it.</summary>
    static class Face
    {
        static readonly Brush W = Ink.Solid(Colors.White), Dark = Ink.Solid(Species.Hex("#19120F"));
        static readonly Brush BlushB = MakeBlush();
        static Brush MakeBlush()
        {
            RadialGradientBrush g = new RadialGradientBrush(); Color c = Species.Hex("#FF7E86");
            g.GradientStops.Add(new GradientStop(Ink.A(c, 0.85), 0)); g.GradientStops.Add(new GradientStop(Ink.A(c, 0.55), 0.5)); g.GradientStops.Add(new GradientStop(Ink.A(c, 0), 1)); g.Freeze(); return g;
        }

        public static void Draw(DrawingContext dc, Species s, Pose p, Skel k)
        {
            Matrix m; double blush = Math.Min(1, s.BlushA + p.Blush * 0.55);
            if (blush > 0.02 && s.Contour) for (int sd = -1; sd <= 1; sd += 2)
                if (k.Head.Frame(sd * (s.EyeAz + 19), s.EyeEl - 19, out m) > 0.05)
                {
                    dc.PushTransform(new MatrixTransform(m)); dc.PushOpacity(blush); dc.DrawEllipse(BlushB, null, new Point(0, 0), 4.6, 3.1); dc.Pop(); dc.Pop();
                }
            for (int sd = -1; sd <= 1; sd += 2)
                if (k.Head.Frame(sd * s.EyeAz, s.EyeEl, out m) > 0.04) { dc.PushTransform(new MatrixTransform(m)); Eye(dc, s, p, sd); dc.Pop(); }
            if (s.MuzRx <= 0 || s.Snout)
            {
                double el = s.Snout ? -27 : s.NoseEl;
                if (k.Head.Frame(0, el, out m) > 0.03)
                {
                    dc.PushTransform(new MatrixTransform(m)); if (p.Sniff != 0) dc.PushTransform(new TranslateTransform(p.Sniff * 0.25, p.Sniff * -0.5));
                    if (!s.Snout && s.NoseH < 4) Nose(dc, s);
                    Mouth(dc, s, p, s.Snout ? 1 : s.NoseH > 4 ? s.NoseH + 0.4 : s.NoseH * 0.8, 1);
                    if (p.Sniff != 0) dc.Pop(); dc.Pop();
                }
            }
        }

        public static void DrawMuzzle(DrawingContext dc, Species s, Pose p, Skel k)
        {
            Matrix m;
            if (s.Snout)
            {
                if (k.Muz.Frame(0, 0, out m) > 0.06)
                {
                    dc.PushTransform(new MatrixTransform(m)); Brush b = Ink.Solid(s.NoseC);
                    dc.DrawEllipse(b, null, new Point(-2.4, 0), 1.15, 1.75); dc.DrawEllipse(b, null, new Point(2.4, 0), 1.15, 1.75); dc.Pop();
                }
                return;
            }
            if (k.Muz.Frame(0, -4, out m) > 0.04) { dc.PushTransform(new MatrixTransform(m)); Mouth(dc, s, p, 0.2, 1.08); dc.Pop(); }
        }

        static void Eye(DrawingContext dc, Species s, Pose p, int sd)
        {
            double r = s.EyeR; Pen line = Ink.Line(sd < 0 ? s.EyeLineL : s.EyeLine, r * 0.36);
            if (p.Dizzy > 0.5)
            {
                double q = r * 0.62; dc.DrawLine(line, new Point(-q, -q), new Point(q, q)); dc.DrawLine(line, new Point(-q, q), new Point(q, -q)); return;
            }
            if (p.Happy > 0.5) { dc.DrawGeometry(null, line, Curve(-0.95 * r, 0.42 * r, 0, -1.35 * r, 0.95 * r, 0.42 * r)); return; }
            bool turn = s.EyeSlant != 0; if (turn) dc.PushTransform(new RotateTransform(sd * s.EyeSlant));          // outer corners up
            Open(dc, s, p, sd, r, line);
            if (s.Lashes) { double e = U.Clamp01(p.Eye), y = e < 0.2 ? 0.1 * r : -0.45 * r * e; Pen l = Ink.Line(s.EyeLine, r * 0.24); for (int i = 0; i < 2; i++) { double q = (i == 0 ? -24 : -58) * U.Rad, x0 = r * (1.15 - i * 0.32); dc.DrawLine(l, new Point(-sd * x0, y - i * r * 0.30), new Point(-sd * (x0 + r * 0.50 * Math.Cos(q)), y - i * r * 0.30 + r * 0.55 * Math.Sin(q))); } }
            if (turn) dc.Pop();
        }

        static void Open(DrawingContext dc, Species s, Pose p, int sd, double r, Pen line)
        {
            double e = U.Clamp01(p.Eye); if (e < 0.2) { dc.DrawGeometry(null, line, Curve(-0.92 * r, -0.05 * r, 0, 1.0 * r, 0.92 * r, -0.05 * r)); return; }
            r *= U.Clamp(p.Eye, 1, 1.2); Point o = new Point(0, (1 - e) * r * 0.25);
            if (s.Eye == EyeKind.Ring)
            {
                dc.DrawEllipse(Ink.Solid(s.RingC), null, o, r, r * e); dc.DrawEllipse(Ink.Solid(s.EyeC), null, o, r * 0.70, Math.Max(0.4, r * 0.70 * e - (1 - e) * 0.6));
                if (e > 0.6) dc.DrawEllipse(W, null, new Point(-0.24 * r, -0.26 * r), r * 0.17, r * 0.17);
                return;
            }
            if (s.Eye == EyeKind.Button)
            {
                // sewn on with four holes and a cross of thread
                dc.DrawEllipse(Ink.Solid(s.EyeC), null, o, r * 1.06, r * 1.06 * e); dc.DrawEllipse(null, Ink.Line(Ink.Light(s.EyeC, 0.34), r * 0.13), o, r * 0.80, r * 0.80 * e); if (e < 0.6) return;
                double h = r * 0.27; Pen th = Ink.Line(Species.Hex("#F0D9B4"), r * 0.13); dc.DrawLine(th, new Point(-h, -h), new Point(h, h)); dc.DrawLine(th, new Point(-h, h), new Point(h, -h));
                dc.DrawEllipse(Ink.Solid(Color.FromArgb(200, 255, 255, 255)), null, new Point(-0.50 * r, -0.56 * r), r * 0.17, r * 0.13); return;
            }
            Color ec = sd > 0 ? s.EyeC2 : s.EyeC; bool almond = s.EyeSlant >= 10; double rx = r * (almond ? 1.12 : 0.94), ry = r * (almond ? 0.90 : 1.08) * e, rim = s.Eye == EyeKind.Rimmed ? 1.1 : 0;
            if (rim > 0) dc.DrawEllipse(Ink.Solid(s.RingC), null, o, rx + rim, ry + rim * e);
            dc.DrawEllipse(Ink.Solid(ec), null, o, rx, ry);
            if (ec.R + ec.G + ec.B > 200) dc.DrawEllipse(Dark, null, o, rx * (almond ? 0.48 : 0.62), ry * 0.70);      // coloured iris gets a pupil
            else if (e > 0.6) dc.DrawEllipse(Ink.Solid(Color.FromArgb(70, 255, 190, 150)), null, new Point(0, o.Y + 0.46 * ry), rx * 0.62, ry * 0.38);
            if (e > 0.45)
            {
                dc.DrawEllipse(W, null, new Point(-0.30 * rx, o.Y - 0.36 * ry + (1 - s.Lid) * ry), r * 0.31, r * 0.31 * Math.Min(1, e * 1.1));
                dc.DrawEllipse(Ink.Solid(Color.FromArgb(215, 255, 255, 255)), null, new Point(0.34 * rx, o.Y + 0.40 * ry), r * 0.14, r * 0.14);
            }
            if (s.Lid < 0.97)
            {
                // heavy eyelids
                double cut = o.Y - ry + 2 * ry * (1 - s.Lid), u = (cut - o.Y) / ry, half = rx * Math.Sqrt(Math.Max(0, 1 - u * u)) + rim * 0.7; EllipseGeometry g = new EllipseGeometry(o, rx + rim + 0.15, ry + rim + 0.15); g.Freeze();
                dc.PushClip(g); dc.DrawRectangle(Ink.Solid(s.LidC), null, new Rect(-rx - 3, o.Y - ry - 3, 2 * rx + 6, cut - o.Y + ry + 3)); dc.Pop(); dc.DrawLine(Ink.Line(s.EyeLine, r * 0.27), new Point(-half, cut), new Point(half, cut));
            }
        }

        static void Nose(DrawingContext dc, Species s)
        {
            double w = s.NoseW, h = s.NoseH; StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext x = g.Open())
            {
                x.BeginFigure(new Point(-w * 0.75, -h), true, true); x.LineTo(new Point(w * 0.75, -h), true, true);
                x.QuadraticBezierTo(new Point(w * 1.25, -h * 0.7), new Point(w * 0.8, h * 0.05), true, true); x.QuadraticBezierTo(new Point(w * 0.3, h), new Point(0, h), true, true);
                x.QuadraticBezierTo(new Point(-w * 0.3, h), new Point(-w * 0.8, h * 0.05), true, true); x.QuadraticBezierTo(new Point(-w * 1.25, -h * 0.7), new Point(-w * 0.75, -h), true, true);
            }
            g.Freeze(); dc.DrawGeometry(Ink.Solid(s.NoseC), null, g);
            if (s.Contour) dc.DrawEllipse(Ink.Solid(Color.FromArgb(120, 255, 255, 255)), null, new Point(-w * 0.2, -h * 0.5), w * 0.34, h * 0.22);
        }

        static void Mouth(DrawingContext dc, Species s, Pose p, double y, double k)
        {
            double open = U.Clamp01(p.Mouth); Pen pen = Ink.Line(s.MouthC, 0.95);
            if (open < 0.12)
            {
                double w = 2.9 * k; StreamGeometry g = new StreamGeometry();
                using (StreamGeometryContext x = g.Open())
                {
                    x.BeginFigure(new Point(-w, y + 0.5), false, false);
                    x.BezierTo(new Point(-w * 0.9, y + 2.6), new Point(-w * 0.12, y + 2.7), new Point(0, y + 0.8), true, true);
                    x.BezierTo(new Point(w * 0.12, y + 2.7), new Point(w * 0.9, y + 2.6), new Point(w, y + 0.5), true, true);
                }
                g.Freeze();
                if (s.Teeth) { dc.DrawRoundedRectangle(W, Ink.Line(s.MouthC, 0.45), new Rect(-1.15, y + 1.5, 1.15, 2.0), 0.4, 0.4); dc.DrawRoundedRectangle(W, Ink.Line(s.MouthC, 0.45), new Rect(0, y + 1.5, 1.15, 2.0), 0.4, 0.4); }
                if (p.Tongue > 0.25) Tongue(dc, y + 1.6, 1.8 + 3.6 * p.Tongue, 1.7);
                dc.DrawGeometry(null, pen, g);
                return;
            }
            double hw = (2.6 + 1.5 * open) * k, h = (1.6 + 5.6 * open) * k, t = y + 0.7; StreamGeometry m = new StreamGeometry();
            using (StreamGeometryContext x = m.Open())
            {
                x.BeginFigure(new Point(-hw, t + 0.2), true, true); x.QuadraticBezierTo(new Point(-hw * 0.5, t + 1.2), new Point(0, t), true, true); x.QuadraticBezierTo(new Point(hw * 0.5, t + 1.2), new Point(hw, t + 0.2), true, true);
                x.BezierTo(new Point(hw * 1.05, t + h * 0.75), new Point(hw * 0.55, t + h), new Point(0, t + h), true, true); x.BezierTo(new Point(-hw * 0.55, t + h), new Point(-hw * 1.05, t + h * 0.75), new Point(-hw, t + 0.2), true, true);
            }
            m.Freeze();
            dc.DrawGeometry(Ink.Solid(Species.Hex("#7E1F33")), Ink.Line(s.Contour ? s.MouthC : Species.Hex("#0D0D10"), 0.8), m);
            dc.PushClip(m); dc.DrawEllipse(Ink.Solid(Species.Hex("#FF8792")), null, new Point(0, t + h * 0.98), hw * 0.72, h * 0.42); dc.Pop();
            if (!s.Dog && !s.Teeth && s.MuzRx <= 0) for (int sd = -1; sd <= 1; sd += 2)
                    dc.DrawGeometry(W, null, Shapes.Poly(new Point[] { new Point(sd * hw * 0.72, t + 0.8), new Point(sd * hw * 0.32, t + 0.9), new Point(sd * hw * 0.52, t + 2.4) }, true));
            if (s.Teeth) { dc.DrawRoundedRectangle(W, null, new Rect(-1.2, t + 0.5, 1.15, 2.0), 0.3, 0.3); dc.DrawRoundedRectangle(W, null, new Rect(0.05, t + 0.5, 1.15, 2.0), 0.3, 0.3); }
            if (p.Tongue > 0.25) Tongue(dc, t + h * 0.45, 2.2 + 4.4 * p.Tongue, 2.0);
        }

        static void Tongue(DrawingContext dc, double y, double len, double w)
        {
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext x = g.Open())
            {
                x.BeginFigure(new Point(-w, y), true, true); x.LineTo(new Point(w, y), true, true); x.LineTo(new Point(w * 1.08, y + len - w), true, true);
                x.ArcTo(new Point(-w * 1.08, y + len - w), new Size(w * 1.08, w * 1.08), 0, false, SweepDirection.Clockwise, true, true);
            }
            g.Freeze(); dc.DrawGeometry(Ink.Solid(Species.Hex("#FF8792")), Ink.Line(Species.Hex("#D9566A"), 0.45), g);
            dc.DrawLine(Ink.Line(Species.Hex("#E8697A"), 0.5), new Point(0, y + 0.6), new Point(0, y + len * 0.62));
        }

        static StreamGeometry Curve(double x0, double y0, double cx, double cy, double x1, double y1)
        {
            StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext x = g.Open()) { x.BeginFigure(new Point(x0, y0), false, false); x.QuadraticBezierTo(new Point(cx, cy), new Point(x1, y1), true, true); }
            g.Freeze(); return g;
        }
    }
}
