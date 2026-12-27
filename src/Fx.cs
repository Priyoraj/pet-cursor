using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Hearts, stars, Zzz, speech bubbles, tap marks and friends. Everything has a light halo so it reads on any wallpaper.</summary>
    static class Fx
    {
        static readonly Color HeartC = Species.Hex("#FF6480"), StarC = Species.Hex("#FFC93D"), Slate = Species.Hex("#4A4F63");
        static readonly Geometry HeartG = Shapes.Path("M0,0.9 C-1.5,-0.25 -0.95,-1.15 -0.42,-1.1 C-0.15,-1.08 0,-0.85 0,-0.68 C0,-0.85 0.15,-1.08 0.42,-1.1 C0.95,-1.15 1.5,-0.25 0,0.9 Z");
        static readonly Geometry StarG = Shapes.Path("M0,-1 C0.12,-0.25 0.25,-0.12 1,0 C0.25,0.12 0.12,0.25 0,1 C-0.12,0.25 -0.25,0.12 -1,0 C-0.25,-0.12 -0.12,-0.25 0,-1 Z");
        static readonly Geometry NoteG = Shapes.Path("M-0.55,0.75 A0.42,0.33 0 1 1 0.05,0.55 L0.05,-1 L0.85,-0.72 L0.85,-0.25 L0.3,-0.45 L0.3,0.6 A0.42,0.33 0 0 1 -0.55,0.75 Z");
        static readonly Geometry ZedG = Shapes.Path("M-0.8,-0.9 L0.8,-0.9 L-0.8,0.9 L0.8,0.9");
        public static readonly FontFamily Hand = new FontFamily("Comic Sans MS, Segoe Print, Segoe UI");
        static readonly Typeface HandBold = new Typeface(Hand, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        static readonly Typeface UiBold = new Typeface(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        /// <summary>How far the ears reach above the centre of the head.</summary>
        public static double EarReach(Species s)
        {
            switch (s.Ear) { case EarKind.Pointy: return s.EarZ + s.EarH * (s.EarFold > 0 ? 0.62 : Math.Cos(s.EarTilt * U.Rad) * 0.94); case EarKind.Long: return s.EarZ + s.EarH * 0.92; case EarKind.Round: return s.EarZ + s.EarR; default: return s.HeadRz; }
        }

        public static void Draw(DrawingContext dc, Species s, Pose p, Skel k, DrawOpts o)
        {
            Point h = Cam.P(k.Head.C); double t = o.Clock, z = o.FxScale; bool upside = Math.Abs(U.Wrap(p.RootRoll)) > 1.5;
            double topY = h.Y - (upside ? s.HeadRz : EarReach(s) * Cam.Cos); double dir = Math.Cos(o.Heading) >= -0.01 ? 1 : -1; if (o.Wear == Wear.Santa || o.Wear == Wear.Nightcap || o.Wear == Wear.Party) topY = Math.Min(topY, h.Y - s.HeadRz - 20);

            if (p.Shake > 0.02) for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < 2; i++)
                    {
                        Point c = Cam.P(k.Mid); double pulse = 0.55 + 0.45 * Math.Sin(t * 16 + i * 1.7), x = c.X + sd * (30 + i * 5.5), y = c.Y - 3; double l = 9 - i * 2;
                        StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext gx = g.Open()) { gx.BeginFigure(new Point(x, y - l), false, false); gx.QuadraticBezierTo(new Point(x + sd * 5, y), new Point(x, y + l), true, true); } g.Freeze();
                        Stroke(dc, g, Slate, 1.3, p.Shake * pulse * 0.8);
                    }
            if (p.Stars > 0.02) for (int i = 0; i < 4; i++)
                {
                    double a = t * 3.4 + i * U.Tau / 4, x = h.X + 21 * Math.Cos(a), y = topY - 3 + 6 * Math.Sin(a); Sprite(dc, StarG, StarC, new Point(x, y), (3.6 + 1.0 * Math.Sin(a)) * z, t * 60, p.Stars * (0.75 + 0.25 * Math.Sin(a)));
                }
            if (p.Hearts > 0.02) for (int i = 0; i < 4; i++)
                {
                    double q = U.Frac(t * 0.62 + i * 0.27), x = h.X + (i % 2 == 0 ? -1 : 1) * (10 + 5 * (i / 2)) + 3 * Math.Sin(t * 3 + i * 2), y = topY + 9 - 27 * q; Sprite(dc, HeartG, HeartC, new Point(x, y), (3.2 + (i % 3) * 0.9) * z * Math.Min(1, q * 5), 10 * Math.Sin(t * 3 + i), p.Hearts * Math.Min(1, (1 - q) * 2.2));
                }
            if (p.Sparkle > 0.02) for (int i = 0; i < 6; i++)
                {
                    double q = U.Frac(t * 0.85 + i * 0.29), a = i * 1.05 + 0.3, x = h.X + Math.Cos(a) * (27 + 7 * (i % 2)), y = h.Y - 6 - Math.Sin(a) * 27, b = Math.Sin(q * Math.PI); Sprite(dc, StarG, StarC, new Point(x, y), (1.4 + 4.4 * b) * z, 25 * q, p.Sparkle * b);
                }
            if (p.Notes > 0.02) for (int i = 0; i < 3; i++)
                {
                    double q = U.Frac(t * 0.55 + i / 3.0), x = h.X + (i % 2 == 0 ? -1 : 1) * (17 + 4 * i) + 3.5 * Math.Sin(t * 4 + i * 2), y = topY + 12 - 26 * q; Sprite(dc, NoteG, i % 2 == 0 ? Slate : Species.Mix(o == null ? s.Accent : s.Accent, Slate, 0.25), new Point(x, y), 5.0 * z * Math.Min(1, q * 5), 12 * Math.Sin(t * 5 + i), p.Notes * Math.Min(1, (1 - q) * 2.4));
                }
            if (p.Zzz > 0.02) for (int i = 0; i < 3; i++)
                {
                    double q = U.Frac(t * 0.38 + i / 3.0), x = h.X + dir * -1 * (8 + 13 * q) + 2 * Math.Sin(q * 7), y = h.Y - s.HeadRz - 3 - 24 * q, sz = (2.2 + 3.0 * q) * z, al = p.Zzz * Math.Min(1, Math.Min(q * 5, (1 - q) * 2.6));
                    TransformGroup g = Place(new Point(x, y), sz, 8 * Math.Sin(t * 2 + i)); dc.PushOpacity(al); dc.PushTransform(g); dc.DrawGeometry(null, Ink.Line(Colors.White, 1.35), ZedG); dc.DrawGeometry(null, Ink.Line(Slate, 0.62), ZedG); dc.Pop(); dc.Pop();
                }
            if (p.Spinner > 0.02)
            {
                Point c = new Point(h.X, topY - 9 * z); double r = 5.6 * z; dc.PushOpacity(U.Clamp01(p.Spinner)); dc.DrawEllipse(null, Ink.Line(Colors.White, 4.4 * z), c, r, r); dc.DrawEllipse(null, Ink.Line(Color.FromRgb(214, 216, 222), 2.2 * z), c, r, r);
                double a0 = t * 6.2, sw = 1.7 + 0.9 * Math.Sin(t * 3.1); StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext gx = g.Open()) { gx.BeginFigure(new Point(c.X + r * Math.Cos(a0), c.Y + r * Math.Sin(a0)), false, false); gx.ArcTo(new Point(c.X + r * Math.Cos(a0 + sw), c.Y + r * Math.Sin(a0 + sw)), new Size(r, r), 0, sw > Math.PI, SweepDirection.Clockwise, true, true); } g.Freeze();
                dc.DrawGeometry(null, Ink.Line(Species.Mix(s.Accent, Colors.Black, 0.08), 2.2 * z), g); dc.Pop();
            }
            if (p.Startle > 0.02)
            {
                Point c = new Point(h.X + dir * 15, topY + 2); dc.PushOpacity(p.Startle); double b = 1.5; Pen w = Ink.Line(Colors.White, 5), r = Ink.Line(Species.Hex("#F0524F"), 2.6);
                dc.DrawLine(w, new Point(c.X, c.Y - 9 - b), new Point(c.X - dir * 1, c.Y - 2)); dc.DrawLine(w, new Point(c.X - dir * 1.6, c.Y + 3), new Point(c.X - dir * 1.6, c.Y + 3.1)); dc.DrawLine(r, new Point(c.X, c.Y - 9 - b), new Point(c.X - dir * 1, c.Y - 2)); dc.DrawLine(r, new Point(c.X - dir * 1.6, c.Y + 3), new Point(c.X - dir * 1.6, c.Y + 3.1)); dc.Pop();
            }
            if (p.Tap > 0.02 && !o.Centre) Taps(dc, new Point(0, 0), p.Tap, s);
            else if (p.Tap > 0.02) Taps(dc, Cam.P(p.FL.X + p.FL.Z > p.FR.X + p.FR.Z ? k.Leg[0][3] : k.Leg[1][3]) + new Vector(0, 3), p.Tap, s);
            if (p.Bubble > 0.02 && !string.IsNullOrEmpty(o.Bubble)) Bubble(dc, o.Bubble, new Point(h.X, topY), dir, p.Bubble, o.BubbleScale);
            if (!string.IsNullOrEmpty(o.Badge)) Badge(dc, o.Badge, new Point(Cam.P(k.Mid).X, 6 + 9 * o.BadgeScale), o.BadgeScale, s);
        }

        static void Taps(DrawingContext dc, Point c, double a, Species s)
        {
            double g = (1 - a) * 6; double[] an = { 200, 235, 270, 305, 340 };
            foreach (double d in an)
            {
                double q = d * U.Rad, cx = Math.Cos(q), cy = -Math.Sin(q) * 0.55; Point p0 = new Point(c.X + cx * (7 + g), c.Y + cy * (7 + g) + 1), p1 = new Point(c.X + cx * (11.5 + g), c.Y + cy * (11.5 + g) + 1);
                dc.PushOpacity(Math.Min(1, a * 1.6)); dc.DrawLine(Ink.Line(Colors.White, 3.3), p0, p1); dc.DrawLine(Ink.Line(Slate, 1.4), p0, p1); dc.Pop();
            }
        }

        static TransformGroup Place(Point at, double size, double rot)
        {
            TransformGroup g = new TransformGroup(); g.Children.Add(new ScaleTransform(size, size)); g.Children.Add(new RotateTransform(rot)); g.Children.Add(new TranslateTransform(at.X, at.Y)); return g;
        }
        static void Sprite(DrawingContext dc, Geometry g, Color c, Point at, double size, double rot, double alpha)
        {
            if (size < 0.1 || alpha <= 0) return; dc.PushOpacity(U.Clamp01(alpha)); dc.PushTransform(Place(at, size, rot)); dc.DrawGeometry(null, Ink.Line(Colors.White, 0.75), g); dc.DrawGeometry(Ink.Solid(c), null, g); dc.Pop(); dc.Pop();
        }
        static void Stroke(DrawingContext dc, Geometry g, Color c, double w, double alpha)
        {
            dc.PushOpacity(U.Clamp01(alpha)); dc.DrawGeometry(null, Ink.Line(Colors.White, w + 1.8), g); dc.DrawGeometry(null, Ink.Line(c, w), g); dc.Pop();
        }

        public static FormattedText Text(string s, Typeface f, double size, Brush b, double maxW)
        {
#pragma warning disable 618
            FormattedText t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, f, size, b);
#pragma warning restore 618
            t.TextAlignment = TextAlignment.Center; if (maxW > 0) t.MaxTextWidth = maxW; return t;
        }

        /// <summary>Comic speech bubble that pops out of the pet's head.</summary>
        static void Bubble(DrawingContext dc, string msg, Point head, double dir, double k, double z)
        {
            bool big = msg.Length > 14; double size = (big ? 8.6 : 10.6) * z, wrap = big ? 96 * z : 200;
            FormattedText t = Text(msg, HandBold, size, Ink.Solid(Species.Hex("#17141A")), wrap); double w = t.Width / 2 + (big ? 9 : 8) * z, h = t.Height / 2 + (big ? 5.5 : 3.5) * z;
            // springy pop
            double e = k >= 1 ? 1 : k * (1 + 0.35 * Math.Sin(k * Math.PI)); double lx = head.X + dir * 5 * z, by = head.Y - 11 * z - h, bx = head.X + dir * (big ? 10 : 9) * z;
            dc.PushTransform(new ScaleTransform(e, e, lx, head.Y)); dc.PushOpacity(U.Clamp01(k * 1.6));
            Brush paper = Ink.Solid(Colors.White); Pen ink = Ink.Line(Species.Hex("#17141A"), 1.35 * Math.Min(z, 1.6)), halo = Ink.Line(Color.FromArgb(235, 255, 255, 255), 3.6 * Math.Min(z, 1.6));
            Geometry g; if (big) { RectangleGeometry r = new RectangleGeometry(new Rect(bx - w, by - h, 2 * w, 2 * h), 9 * z, 9 * z); r.Freeze(); g = r; } else g = Blob(bx, by, w, h);
            Point d1 = new Point(lx + dir * 2.2 * z, head.Y - 7.6 * z), d2 = new Point(lx, head.Y - 3.0 * z); double r1 = 2.5 * z, r2 = 1.6 * z;
            dc.DrawEllipse(null, halo, d1, r1, r1); dc.DrawEllipse(null, halo, d2, r2, r2); dc.DrawGeometry(null, halo, g); dc.DrawEllipse(paper, ink, d2, r2, r2); dc.DrawEllipse(paper, ink, d1, r1, r1); dc.DrawGeometry(paper, ink, g);
            dc.DrawText(t, new Point(big ? bx - wrap / 2 : bx - wrap / 2, by - t.Height / 2)); dc.Pop(); dc.Pop();
        }
        static StreamGeometry Blob(double x, double y, double w, double h)
        {
            StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open())
            {
                c.BeginFigure(new Point(x - w, y + h * 0.10), true, true); c.BezierTo(new Point(x - w * 1.03, y - h * 0.75), new Point(x - w * 0.5, y - h * 1.04), new Point(x + w * 0.05, y - h), true, true); c.BezierTo(new Point(x + w * 0.66, y - h * 1.0), new Point(x + w * 1.05, y - h * 0.62), new Point(x + w, y + h * 0.02), true, true);
                c.BezierTo(new Point(x + w * 0.98, y + h * 0.80), new Point(x + w * 0.45, y + h * 1.03), new Point(x - w * 0.06, y + h), true, true); c.BezierTo(new Point(x - w * 0.62, y + h * 0.99), new Point(x - w * 0.98, y + h * 0.78), new Point(x - w, y + h * 0.10), true, true);
            } g.Freeze(); return g;
        }
        static void Badge(DrawingContext dc, string s, Point c, double z, Species sp)
        {
            FormattedText t = Text(s, UiBold, 9.5 * z, Ink.Solid(Colors.White), 0); double w = t.Width / 2 + 6 * z, h = t.Height / 2 + 1.5 * z; t.TextAlignment = TextAlignment.Left;
            dc.DrawRoundedRectangle(Ink.Solid(Color.FromArgb(225, 38, 36, 46)), Ink.Line(Color.FromArgb(230, 255, 255, 255), 1.1 * z), new Rect(c.X - w, c.Y - h, 2 * w, 2 * h), h, h); dc.DrawText(t, new Point(c.X - t.Width / 2, c.Y - t.Height / 2));
        }
    }
}
