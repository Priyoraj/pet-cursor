using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PetCursor
{
    /// <summary>Every animation of the pet at a glance. Click one to see all of its frames, or save them as a picture.</summary>
    sealed class SheetPage : Page
    {
        readonly TextBlock title; readonly Button back, save; readonly ScrollViewer scroll; readonly Grid list = new Grid(); readonly List<StripView> strips = new List<StripView>(); readonly StackPanel left = Skin.Stack(true), right = Skin.Stack(true); Clip one; string shown = "";

        public SheetPage()
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); RowDefinitions.Add(new RowDefinition { Height = Skin.Star(1) });
            Grid head = new Grid(); head.Margin = new Thickness(0, 0, 0, 8); title = Skin.Title(""); title.VerticalAlignment = VerticalAlignment.Center; head.Children.Add(title); back = Skin.Button("All animations", "Pill", delegate { one = null; Refresh(); }); save = Skin.Button("Save as picture", "Pill", Export); Skin.Name(save, "Save these frames as a PNG with a see-through background");
            StackPanel r = Skin.Stack(false, back, Skin.With(save, 8, 0, 0, 0)); r.HorizontalAlignment = HorizontalAlignment.Right; head.Children.Add(r); Skin.Cell(this, head, 0, 0); list.ColumnDefinitions.Add(new ColumnDefinition()); list.ColumnDefinitions.Add(new ColumnDefinition()); scroll = Skin.Scroll(list); Skin.Cell(this, scroll, 1, 0);
        }
        public override void Refresh()
        {
            Settings g = Settings.Now; Species s = g.Species; Wear w = g.WearOf(s); title.Text = one == null ? g.NameOf(s) + "'s animations" : one.Title(s); back.Visibility = one == null ? Visibility.Collapsed : Visibility.Visible;
            string now = s.Id + w + (one == null ? "" : one.Id); if (now == shown) return; shown = now; strips.Clear(); list.Children.Clear(); left.Children.Clear(); right.Children.Clear(); Grid.SetColumnSpan(left, 1); scroll.ScrollToTop();
            if (one != null)
            {
                int cols = one.Frames / 4; double cw = Math.Floor(944.0 / cols); StripView v = new StripView(s, one, one.Frames, cols, cw, 144, Math.Min(1.12, cw / 104), w); v.HorizontalAlignment = HorizontalAlignment.Center; strips.Add(v); Grid.SetColumnSpan(v, 2); list.Children.Add(v); return;
            }
            for (int i = 0; i < Clips.All.Length; i++)
            {
                Clip c = Clips.All[i]; StripView v = new StripView(s, c, 4, 4, 112, 78, 0.66, w); strips.Add(v); TextBlock t = Skin.Text(c.Title(s), 12.5, true, Skin.Ink); t.Margin = new Thickness(10, 5, 0, 0); Grid cell = new Grid(); cell.Children.Add(Skin.With(v, 0, 14, 0, 0)); cell.Children.Add(t); v.HorizontalAlignment = HorizontalAlignment.Center;
                Button b = Skin.Button(cell, "Bare", delegate { one = c; Refresh(); }); Skin.Name(b, "Show all " + c.Frames + " frames of \"" + c.Title(s) + "\""); b.ToolTip = null; b.Margin = new Thickness(i % 2 == 0 ? 0 : 4, 0, i % 2 == 0 ? 4 : 0, 2); (i % 2 == 0 ? left : right).Children.Add(b);
            }
            Grid.SetColumn(left, 0); Grid.SetColumn(right, 1); list.Children.Add(left); list.Children.Add(right);
        }
        public override void Tick(double now, double dt)
        {
            int budget = 3; foreach (StripView v in strips) { if (budget > 0 && v.Draw()) budget--; v.Step(dt); }      // a few rows at a time, so the page opens at once
        }

        void Export()
        {
            Species s = Settings.Now.Species; Microsoft.Win32.SaveFileDialog d = new Microsoft.Win32.SaveFileDialog(); d.Filter = "PNG picture|*.png"; d.FileName = s.Name + (one == null ? " sprite sheet" : " " + one.Title(s).ToLowerInvariant()) + ".png"; if (d.ShowDialog(Window.GetWindow(this)) != true) return;
            // drawing up to 160 frames takes a few seconds, so somebody else does it
            string file = d.FileName; Clip c = one; Wear w = Settings.Now.WearOf(s); save.IsEnabled = false; save.Content = "Saving..."; Thread t = new Thread(delegate()
            {
                string error = null; try { BitmapSource b = Sheet(s, c, w); using (FileStream f = File.Create(file)) App.Png(b, f); } catch (Exception e) { error = e.Message; }
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    save.IsEnabled = true; save.Content = "Save as picture"; if (error != null) { Window o = Window.GetWindow(this); if (o != null) MessageBox.Show(o, "The picture could not be saved.\n\n" + error, "Pet Cursor", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                    save.Content = "Saved!"; DispatcherTimer again = new DispatcherTimer(); again.Interval = TimeSpan.FromSeconds(2.5); again.Tick += delegate { again.Stop(); if (save.IsEnabled) save.Content = "Save as picture"; }; again.Start();
                }));
            }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }
        /// <summary>One animation with all its frames, or all animations with eight frames each, one per row.</summary>
        public static BitmapSource Sheet(Species s, Clip one, Wear w)
        {
            const double cell = 192, unit = 1.35, rim = 24; Clip[] rows = one == null ? Clips.All : new Clip[] { one }; int cols = one == null ? 8 : one.Frames / 4, high = one == null ? 1 : 4; DrawingVisual all = new DrawingVisual();
            using (DrawingContext sheet = all.RenderOpen()) for (int r = 0; r < rows.Length; r++)
                {
                    // row by row, because several small pictures are drawn much faster than a huge one
                    DrawingVisual v = new DrawingVisual(); using (DrawingContext dc = v.RenderOpen()) StripView.Paint(dc, s, rows[r], one == null ? 8 : one.Frames, cols, cell, cell, unit, w, delegate(int i) { return new Point((i % cols + 0.5) * cell, rim + (i / cols) * cell + cell * 0.84); });
                    RenderTargetBitmap b = Drawn(v, cols * cell, high * cell + 2 * rim); sheet.DrawImage(b, new Rect(0, r * cell - rim, b.PixelWidth, b.PixelHeight));
                }
            return Drawn(all, cols * cell, rows.Length * high * cell);
        }
        static RenderTargetBitmap Drawn(DrawingVisual v, double w, double h) { RenderTargetBitmap b = new RenderTargetBitmap((int)w, (int)h, 96, 96, PixelFormats.Pbgra32); b.Render(v); b.Freeze(); return b;
        }
    }

    /// <summary>The pet on a turntable: any animation, any direction, frame by frame, with or without its bones.</summary>
    sealed class MechPage : Page
    {
        readonly PetView pet; readonly Dictionary<Clip, RadioButton> picks = new Dictionary<Clip, RadioButton>(); readonly RadioButton[] ways = new RadioButton[8]; readonly TextBlock frame, pauseIcon; readonly Slider slider; readonly ToggleButton bones; bool syncing; double goal; bool gliding; string shown = "";
        static readonly int[] angles = { 225, 270, 315, 180, 0, 135, 90, 45 };         // reading order, without the middle

        public MechPage()
        {
            RowDefinitions.Add(new RowDefinition { Height = Skin.Star(1) }); RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Species s = Settings.Now.Species;
            pet = new PetView(s, 560, 306, 2.35).Turnable(); pet.FootY = 0.84; pet.Disc = true; pet.Act = Clips.Walk; pet.Heading = 135 * U.Rad; pet.Turned = delegate { gliding = false; Way(-1); }; Skin.Cell(this, pet, 0, 0);
            StackPanel low = Skin.Stack(true); low.Width = 700; low.HorizontalAlignment = HorizontalAlignment.Center; Skin.Cell(this, low, 1, 0);
            int[][] rows = { new int[] { 0, 1, 2, 3, 4, 5, 6 }, new int[] { 7, 8, 9, 10 }, new int[] { 11, 12, 13, 14, 15 }, new int[] { 16, 17, 18, 19 } };
            foreach (int[] r in rows)
            {
                Grid g = new Grid(); g.Margin = new Thickness(-3, 0, -3, 7); low.Children.Add(g);
                for (int i = 0; i < r.Length; i++) { Clip c = Clips.All[r[i]]; RadioButton b = Skin.Radio(c.Name, "Choice", "clip", delegate { Play(c); }); b.Margin = new Thickness(3, 0, 3, 0); b.Padding = new Thickness(8, 6, 8, 7); picks[c] = b; g.ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(c.Name.Length + 7) }); Skin.Cell(g, b, 0, i); }
            }
            Grid deck = new Grid(); deck.Margin = new Thickness(0, 9, 0, 0); deck.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) }); deck.ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(1) }); low.Children.Add(deck);

            UniformGrid pad = new UniformGrid(); pad.Columns = pad.Rows = 3; pad.Width = pad.Height = 120; pad.HorizontalAlignment = HorizontalAlignment.Left; string[] names = { "Up left", "Up", "Up right", "Left", "Right", "Down left", "Down", "Down right" }; int k = 0;
            for (int i = 0; i < 9; i++)
            {
                if (i == 4) { System.Windows.Shapes.Ellipse e = new System.Windows.Shapes.Ellipse(); e.Width = e.Height = 6; e.Fill = Skin.Soft; e.Opacity = 0.6; pad.Children.Add(e); continue; }
                int n = k++; System.Windows.Shapes.Path a = new System.Windows.Shapes.Path(); a.Data = Shapes.Path("M-5.5,0 L5.5,0 M1.4,-4.2 L5.6,0 L1.4,4.2"); a.Stroke = Skin.Ink; a.StrokeThickness = 1.7; a.StrokeLineJoin = PenLineJoin.Round; a.StrokeStartLineCap = a.StrokeEndLineCap = PenLineCap.Round; a.RenderTransform = new RotateTransform(angles[n]); Canvas can = new Canvas(); can.Width = can.Height = 0; can.Children.Add(a);
                RadioButton b = Skin.Radio(can, "Choice", "way", delegate { goal = angles[n] * U.Rad; gliding = true; }); b.Width = b.Height = 34; b.Padding = new Thickness(0); Skin.Name(b, names[n]); b.ToolTip = null; ways[n] = b; pad.Children.Add(b);
            }
            Skin.Cell(deck, pad, 0, 0);

            Button prev = Skin.Round(0xE76B, "Previous frame", 34, delegate { Move(-1); }), next = Skin.Round(0xE76C, "Next frame", 34, delegate { Move(1); }), pause = Skin.Round(0xE769, "Pause or play", 34, delegate { pet.Playing = !pet.Playing; }); pauseIcon = (TextBlock)pause.Content; frame = Skin.Text("", 13.5, false, Skin.Soft); frame.VerticalAlignment = VerticalAlignment.Center;
            slider = new Slider(); slider.Minimum = 1; slider.IsSnapToTickEnabled = true; slider.TickFrequency = 1; slider.Margin = new Thickness(-8, 6, -8, 6); System.Windows.Automation.AutomationProperties.SetName(slider, "Frame"); slider.ValueChanged += delegate { if (syncing) return; pet.Playing = false; To((int)Math.Round(slider.Value)); };
            Grid last = new Grid(); StackPanel speeds = Skin.Stack(false); foreach (double v in new double[] { 0.25, 0.5, 1 }) { double q = v; RadioButton b = Skin.Radio(q.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x", "Choice", "speed", delegate { pet.Speed = q; }); b.IsChecked = q == 1; b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(13, 7, 13, 8); speeds.Children.Add(b); }
            bones = new ToggleButton(); bones.Style = Skin.Style("Choice"); bones.Content = "Show bones"; bones.HorizontalAlignment = HorizontalAlignment.Right; bones.Click += delegate { pet.Bones = bones.IsChecked == true; pet.InvalidateVisual(); }; Button try1 = Skin.Button("Do it on my desktop", "Pill", delegate { App.Perform(pet.Act); }); Skin.Name(try1, "Your pet performs this animation right now"); try1.HorizontalAlignment = HorizontalAlignment.Right; try1.Margin = new Thickness(0, 0, 120, 0); last.Children.Add(speeds); last.Children.Add(try1); last.Children.Add(bones);
            StackPanel desk = Skin.Stack(true, Skin.Stack(false, prev, Skin.With(pause, 7, 0, 7, 0), next, Skin.With(frame, 14, 0, 0, 0)), slider, last); desk.VerticalAlignment = VerticalAlignment.Center; Skin.Cell(deck, desk, 0, 1); ways[5].IsChecked = true; picks[Clips.Walk].IsChecked = true;
        }
        int Count { get { return pet.Act.Frames; } }
        int Frame { get { return pet.Act.Loop ? Math.Min(Count, (int)Math.Floor(pet.T * Count + 1e-6) + 1) : (int)Math.Round(pet.T * (Count - 1)) + 1; } }
        void To(int f) { pet.T = pet.Act.Loop ? (f - 1) / (double)Count : (f - 1) / (double)(Count - 1); pet.InvalidateVisual(); }
        void Move(int by) { pet.Playing = false; To((Frame - 1 + by + Count) % Count + 1); }
        void Play(Clip c) { bool p = pet.Playing; pet.Play(c, false); if (!p) pet.Playing = true; }
        void Way(int n) { for (int i = 0; i < 8; i++) if (i != n) ways[i].IsChecked = false; }

        public override void Refresh() { Settings g = Settings.Now; Species s = g.Species; string now = s.Id + g.WearOf(s); if (now == shown) return; shown = now; double h = pet.Heading; pet.Wear = g.WearOf(s); pet.Set(s, pet.Act, pet.T); pet.Heading = h; picks[Clips.Trick].Content = s.TrickName; picks[Clips.Meow].Content = s.SoundName; }
        public override void Tick(double now, double dt)
        {
            if (gliding) { pet.Heading = U.ApproachAngle(pet.Heading, goal, 9, dt); if (Math.Abs(U.Wrap(pet.Heading - goal)) < 0.004) { pet.Heading = goal; gliding = false; } }
            pet.Step(dt); syncing = true; slider.Maximum = Count; if (!slider.IsMouseCaptureWithin) slider.Value = Frame; syncing = false; string f = "Frame " + Frame + " of " + Count; if (frame.Text != f) frame.Text = f; string p = char.ConvertFromUtf32(pet.Playing ? 0xE769 : 0xE768); if (pauseIcon.Text != p) pauseIcon.Text = p;
        }
    }
}
