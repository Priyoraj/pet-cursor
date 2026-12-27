using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PetCursor
{
    /// <summary>A pet inside the window: a still picture, or playing an animation while somebody calls Step.</summary>
    sealed class PetView : FrameworkElement
    {
        readonly Painter painter = new Painter(); readonly DrawOpts o = new DrawOpts(); double clock, hold;
        public Species S; public Clip Act = Clips.Idle; public Wear Wear;
        public double T, Speed = 1, Unit, FootX = 0.5, FootY = 0.82, Heading;
        public bool Playing = true, Bones, Disc, Face, Once;
        public double Plate, Filled = 1;                        // the coloured spot under the pet: how visible, and how far it has filled up
        public Action Ended, Turned; public string Says;           // Says: something else than its usual words

        public PetView(Species s, double w, double h, double unit) { S = s; Width = w; Height = h; Unit = unit; Heading = Rest(s); IsHitTestVisible = false; }
        public static double Rest(Species s) { return (90 + s.RestTurn) * U.Rad; }

        /// <summary>Hearts, bubbles and tails may stick out of the frame.</summary>
        protected override Geometry GetLayoutClip(Size s) { return null; }
        /// <summary>But only the frame itself can be clicked or dragged, not what sticks out over the buttons around it.</summary>
        protected override HitTestResult HitTestCore(PointHitTestParameters p) { Point q = p.HitPoint; return q.X >= 0 && q.Y >= 0 && q.X <= ActualWidth && q.Y <= ActualHeight ? new PointHitTestResult(this, q) : null; }
        /// <summary>Switch to another pet or animation.</summary>
        public void Set(Species s, Clip c, double t) { if (s != S) Heading = Rest(s); S = s; Act = c; T = t; hold = 0; InvalidateVisual(); }
        public void Play(Clip c, bool once) { Act = c; T = 0; hold = 0; Once = once; Playing = true; }

        public void Step(double dt)
        {
            clock += dt;
            if (Playing)
            {
                if (hold > 0) { hold -= dt; if (hold <= 0) T = 0; }
                else
                {
                    T += dt * Speed / Act.Secs(S);
                    if (T >= 1) { if (Act.Loop && !Once) T = U.Frac(T); else if (Once) { Once = false; T = 0; if (Ended != null) Ended(); } else { T = 1; hold = 0.7; } }
                }
            }
            InvalidateVisual();
        }

        RenderTargetBitmap picture; readonly DrawingVisual stage = new DrawingVisual(); const double Rim = 64;       // room for bubbles, hearts and tails outside of the frame

        /// <summary>Inside a window the pet is drawn into a picture first. That takes a third of the effort of handing all its shapes to the window,
        /// and a pet that stands still costs nothing when something moves nearby.</summary>
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 1 || h < 1) return; if (IsHitTestVisible) dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); if (PresentationSource.FromVisual(this) == null) { Paint(dc, w, h); return; }
            double k = VisualTreeHelper.GetDpi(this).DpiScaleX; int rim = Face ? 0 : (int)Math.Round(Rim * k), pw = (int)Math.Ceiling(w * k) + 2 * rim, ph = (int)Math.Ceiling(h * k) + 2 * rim;
            if (picture == null || picture.PixelWidth != pw || picture.PixelHeight != ph) picture = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32); else picture.Clear();
            using (DrawingContext c = stage.RenderOpen()) { c.PushTransform(new MatrixTransform(k, 0, 0, k, rim, rim)); Paint(c, w, h); c.Pop(); } picture.Render(stage); dc.DrawImage(picture, new Rect(-rim / k, -rim / k, pw / k, ph / k));
        }
        void Paint(DrawingContext dc, double w, double h)
        {
            double z = Unit;
            Pose p = Act.At(T, S); o.Heading = Heading; o.Centre = true; o.Clock = clock; o.Bones = Bones; o.Wear = Wear; o.Soft = z > 1.7 ? 5 : 3; o.Bubble = Says != null ? Says : Act == Clips.Wave ? S.Say(Line.Hello) : Act == Clips.Trick ? S.TrickLine : S.Sound; o.Shadow = !Face; o.BubbleScale = z < 0.8 ? 1.25 : 1;
            double x = w * FootX, y = h * FootY;
            if (Face) { Skel k = Skel.Build(S, p, Heading, true); Point c = Cam.P(k.Head.C); z = Unit * Math.Min(1, 21 / Math.Max(S.HeadRy, 1)) / S.Scale; x = w / 2 - c.X * z * S.Scale; y = h * FootY - c.Y * z * S.Scale; dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 12, 12)); }
            dc.PushTransform(new TranslateTransform(x, y)); dc.PushTransform(new ScaleTransform(z, z));
            if (Disc) Turntable(dc); if (Plate > 0.01) Spot(dc, Plate, Filled);
            painter.Draw(dc, S, p, o); dc.Pop(); dc.Pop(); if (Face) dc.Pop();
        }

        static readonly Brush disc = Ink.Solid(Color.FromArgb(22, 0, 0, 0)), tick = Ink.Solid(Color.FromArgb(44, 0, 0, 0)), grey = Ink.Solid(Color.FromArgb(34, 0, 0, 0));
        void Turntable(DrawingContext dc)
        {
            const double r = 66; dc.DrawEllipse(disc, null, new Point(0, 0), r, r * Cam.Sin);
            for (int i = 0; i < 8; i++) { double a = i * U.Tau / 8; dc.DrawEllipse(tick, null, new Point(Math.Cos(a) * r * 0.93, Math.Sin(a) * r * 0.93 * Cam.Sin), 1.1, 0.7); }
            dc.DrawEllipse(Skin.AccentBrush, null, new Point(Math.Cos(Heading) * r * 0.93, Math.Sin(Heading) * r * 0.93 * Cam.Sin), 3.6, 1.7);
        }
        public static void Spot(DrawingContext dc, double alpha, double filled)
        {
            const double r = 34; double ry = r * Cam.Sin * 1.12; dc.PushOpacity(alpha); Point c = new Point(0, 1);
            if (filled < 1)
            {
                dc.DrawEllipse(grey, null, c, r, ry); StreamGeometry g = new StreamGeometry(); double a = U.Tau * U.Clamp01(filled) - Math.PI / 2;
                using (StreamGeometryContext x = g.Open()) { x.BeginFigure(c, true, true); x.LineTo(new Point(c.X, c.Y - ry), false, false); x.ArcTo(new Point(c.X + r * Math.Cos(a), c.Y + ry * Math.Sin(a)), new Size(r, ry), 0, filled > 0.5, SweepDirection.Clockwise, false, false); }
                if (filled > 0.01) dc.DrawGeometry(Skin.AccentBrush, null, g);
            }
            else dc.DrawEllipse(Skin.AccentBrush, null, c, r, ry);
            dc.Pop();
        }

        // ------------------------------------------------------------------ turning it by hand

        double grabX; bool turning;
        /// <summary>Let the user spin the pet around by dragging it.</summary>
        public PetView Turnable() { IsHitTestVisible = true; Cursor = Cursors.Hand; return this; }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (!IsHitTestVisible) return; grabX = e.GetPosition(this).X; turning = CaptureMouse(); e.Handled = true; }
        protected override void OnMouseMove(MouseEventArgs e) { if (!turning) return; double x = e.GetPosition(this).X; Heading = U.Wrap(Heading - (x - grabX) * 0.0125); grabX = x; if (Turned != null) Turned(); InvalidateVisual(); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (turning) { turning = false; ReleaseMouseCapture(); e.Handled = true; } }
        protected override void OnLostMouseCapture(MouseEventArgs e) { turning = false; }
    }

    /// <summary>A picture of a toy.</summary>
    sealed class ToyView : FrameworkElement
    {
        ToyKind kind; readonly double unit; public double Spin;
        public ToyView(ToyKind k, double size, double unit) { kind = k; Width = Height = size; this.unit = unit; IsHitTestVisible = false; }
        public ToyKind Kind { get { return kind; } set { if (kind == value) return; kind = value; InvalidateVisual(); } }
        protected override void OnRender(DrawingContext dc)
        {
            bool tree = Toys.Stands(kind); double z = tree ? ActualHeight * 0.84 / Toys.TreeHeight : unit;
            dc.PushTransform(new TranslateTransform(ActualWidth / 2, tree ? ActualHeight * 0.93 : ActualHeight / 2)); dc.PushTransform(new ScaleTransform(z, z)); Toys.Draw(dc, kind, Spin, 0, tree); dc.Pop(); dc.Pop();
        }
    }

    /// <summary>Several frames of one animation side by side, with a coloured spot that runs along under the frame being played.
    /// The pets are drawn once; after that only the spot moves, so a whole page of these costs next to nothing.</summary>
    sealed class StripView : FrameworkElement
    {
        readonly DrawingVisual spot = new DrawingVisual(), pets = new DrawingVisual(); readonly Species s; readonly Clip clip; readonly int frames, cols; readonly double cellW, cellH, unit; readonly Wear wear; bool drawn; int at = -1; double t;

        public StripView(Species s, Clip c, int frames, int cols, double cellW, double cellH, double unit, Wear wear)
        {
            this.s = s; clip = c; this.frames = frames; this.cols = cols; this.cellW = cellW; this.cellH = cellH; this.unit = unit; this.wear = wear; Width = cols * cellW; Height = Math.Ceiling(frames / (double)cols) * cellH; IsHitTestVisible = false; AddVisualChild(spot); AddVisualChild(pets);
        }
        protected override Geometry GetLayoutClip(Size z) { return null; }
        protected override int VisualChildrenCount { get { return 2; } }
        protected override Visual GetVisualChild(int i) { return i == 0 ? spot : pets; }

        Point Foot(int i) { return new Point((i % cols + 0.5) * cellW, (i / cols + 1) * cellH - 17 * unit); }

        /// <summary>Returns true when it had to be drawn, so a page can spread the work over a few ticks.</summary>
        public bool Draw()
        {
            if (drawn) return false; drawn = true;
            using (DrawingContext dc = pets.RenderOpen()) Paint(dc, s, clip, frames, cols, cellW, cellH, unit, wear, Foot);
            using (DrawingContext dc = spot.RenderOpen()) { dc.PushTransform(new ScaleTransform(unit, unit)); PetView.Spot(dc, 1, 1); dc.Pop(); }
            return true;
        }
        public static void Paint(DrawingContext dc, Species s, Clip clip, int frames, int cols, double cellW, double cellH, double unit, Wear wear, Func<int, Point> foot)
        {
            Painter p = new Painter(); DrawOpts o = new DrawOpts(); o.Heading = PetView.Rest(s); o.Centre = true; o.Soft = 3; o.Wear = wear; o.Bubble = clip == Clips.Wave ? s.Say(Line.Hello) : clip == Clips.Trick ? s.TrickLine : s.Sound; int n = clip.Frames;
            for (int i = 0; i < frames; i++)
            {
                Point f = foot(i); int k = frames == n ? i : (int)Math.Round((i + 0.5) * n / frames - 0.5); double t = clip.Loop ? k / (double)n : k / (double)Math.Max(1, n - 1); o.Clock = t * clip.Secs(s);
                dc.PushTransform(new TranslateTransform(f.X, f.Y)); dc.PushTransform(new ScaleTransform(unit, unit)); p.Draw(dc, s, clip.At(t, s), o); dc.Pop(); dc.Pop();
            }
        }
        public void Step(double dt)
        {
            if (!drawn) return; t += dt / clip.Secs(s); double len = clip.Loop ? 1 : 1.35; if (t >= len) t = 0; int i = Math.Min(frames - 1, (int)(Math.Min(t, 0.9999) * frames)); if (i == at) return; at = i; Point f = Foot(i); spot.Offset = new Vector(f.X, f.Y);
        }
    }

    /// <summary>The Pet Cursor logo: a pointer that has grown an ear, two eyes and a tail.</summary>
    sealed class LogoView : FrameworkElement
    {
        public LogoView(double size) { Width = Height = size; IsHitTestVisible = false; }
        protected override void OnRender(DrawingContext dc) { Draw(dc, ActualWidth); }

        static readonly Geometry plate = Shapes.Path("M24,2 L76,2 C91,2 98,9 98,24 L98,76 C98,91 91,98 76,98 L24,98 C9,98 2,91 2,76 L2,24 C2,9 9,2 24,2 Z"),
            arrow = Shapes.Path("M15.6,18.4 C14.6,14.2 18.6,11.2 22.2,13.6 L76.6,50.4 C80.4,53 78.8,58.8 74.2,59 L52.2,60 L38.2,78.8 C35.4,82.6 29.6,81.2 28.6,76.6 Z"), ear = Shapes.Path("M41.6,28.6 L60.4,16.2 C62.8,14.6 65.8,16.8 65,19.6 L58.4,41.6 Z"), tail = Shapes.Path("M56,57 C61,71 67,84 78,81.6 C88,79.4 87.6,67.4 80,65.8");
        /// <summary>Drawn on a 100 x 100 square and scaled to fit. Small sizes leave out what would only blur.</summary>
        public static void Draw(DrawingContext dc, double size)
        {
            bool tiny = size < 29; dc.PushTransform(new ScaleTransform(size / 100, size / 100)); Color night = Species.Hex("#17161A"); Brush ink = Ink.Solid(night), white = Ink.Solid(Colors.White), eye = Ink.Solid(Species.Hex("#FFD65A"));
            LinearGradientBrush gold = new LinearGradientBrush(Species.Hex("#FFD968"), Species.Hex("#F0AE2E"), 90); gold.Freeze(); dc.DrawGeometry(gold, null, plate); if (tiny) dc.PushTransform(new MatrixTransform(1.17, 0, 0, 1.17, -5.5, -5)); double h = tiny ? 0 : 9;
            if (h > 0) { dc.DrawGeometry(null, Ink.Line(Colors.White, 7 + h), tail); dc.DrawGeometry(white, Ink.Line(Colors.White, h), ear); dc.DrawGeometry(white, Ink.Line(Colors.White, h), arrow); }
            if (!tiny) dc.DrawGeometry(null, Ink.Line(night, 7), tail); dc.DrawGeometry(ink, Ink.Line(night, 1.6), ear); dc.DrawGeometry(ink, Ink.Line(night, 1.6), arrow);
            double rx = tiny ? 6.4 : 5.9, ry = tiny ? 7.4 : 7; Point a = new Point(31.5, 38.5), b = new Point(50, 48.6); dc.DrawEllipse(eye, null, a, rx, ry); dc.DrawEllipse(eye, null, b, rx, ry); if (!tiny) { dc.DrawEllipse(ink, null, a, 2.2, 5); dc.DrawEllipse(ink, null, b, 2.2, 5); }
            if (tiny) dc.Pop(); dc.Pop();
        }
    }
}
