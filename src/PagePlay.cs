using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PetCursor
{
    /// <summary>A pretend desktop to try everything on: a file, a toy, a volume slider and a row of tiles that light up
    /// with whatever the pet is doing. Nothing in here touches your real files.</summary>
    sealed class PlayPage : Page
    {
        sealed class Tile { public Button Button; public PetView View; public TextBlock Label; public Doing On; public Clip Clip; public double Still, Lit; }
        readonly Canvas stage = new Canvas(); readonly List<Tile> tiles = new List<Tile>(); readonly ToyPiece toy = new ToyPiece(); readonly HomeView home = new HomeView(); readonly Border volume; readonly Slider slider; readonly TextBlock loud; readonly Border asleep; readonly List<FileView> files = new List<FileView>();
        double volumeFor, seenVolume = -2, loading, w, h; bool sliding, placed; Species shown; int top = 10;

        public PlayPage()
        {
            RowDefinitions.Add(new RowDefinition { Height = Skin.Star(1) }); RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); home.Opacity = 0.62; Skin.Cell(this, Skin.With(home, 0, 0, 0, 8), 0, 0); stage.Background = Brushes.Transparent; stage.ClipToBounds = true; Skin.Cell(this, Skin.With(stage, 0, 0, 0, 8), 0, 0);
            TextBlock hint = Skin.Text("Shake the mouse, throw the toy, right-click the file. Every tile lights up when your pet does it.", 12.5, false, Skin.Ink); Border label = new Border(); label.Background = Ink.Solid(Color.FromArgb(215, 255, 255, 255)); label.CornerRadius = new CornerRadius(13); label.Padding = new Thickness(14, 4, 14, 5); label.HorizontalAlignment = HorizontalAlignment.Center; label.VerticalAlignment = VerticalAlignment.Bottom; label.Margin = new Thickness(0, 0, 0, 18); label.IsHitTestVisible = false; label.Child = hint; Skin.Cell(this, label, 0, 0);

            UniformGrid grid = new UniformGrid(); grid.Rows = 2; grid.Columns = 6; Skin.Cell(this, grid, 1, 0);
            Add(grid, "Move", Doing.Move, Clips.Walk, 0.12); Add(grid, "Left click", Doing.Left, Clips.PawL, 0.5); Add(grid, "Right click", Doing.Right, Clips.PawR, 0.5); Add(grid, "Middle click", Doing.Middle, Clips.PawBoth, 0.3); Add(grid, "Drag", Doing.Drag, Clips.Drag, 0.2); Add(grid, "Load", Doing.Load, Clips.Loading, 0.15);
            Add(grid, "Scroll", Doing.Scroll, Clips.Roll, 0.12); Add(grid, "Volume", Doing.Volume, Clips.Meow, 0.45); Add(grid, "Shake gently", Doing.Gentle, Clips.Purr, 0.3); Add(grid, "Shake hard", Doing.Hard, Clips.Dizzy, 0.62); Add(grid, "Rest", Doing.Rest, Clips.Sleep, 0.3); Add(grid, "", Doing.Nothing, Clips.Idle, 0);

            // the volume of the PC, shown while it changes
            slider = new Slider(); slider.Maximum = 100; slider.Width = 170; slider.LayoutTransform = new RotateTransform(-90); slider.HorizontalAlignment = HorizontalAlignment.Center; System.Windows.Automation.AutomationProperties.SetName(slider, "Volume"); loud = Skin.Text("", 12, true, Skin.Ink); loud.TextAlignment = TextAlignment.Center; TextBlock horn = Skin.Icon(0xE767, 15); horn.Margin = new Thickness(0, 4, 0, 0);
            slider.ValueChanged += delegate { if (sliding) return; volumeFor = 2.4; Loud(slider.Value / 100, false); if (App.Live == null) return; double v = slider.Value / 100; if (App.Live.Sound != null && App.Live.Sound.Level >= 0) App.Live.Sound.Turn(v); else App.Live.Do(delegate { App.Live.Main.B.Volume(v, false); }); };
            volume = new Border(); volume.Background = Skin.Pill; volume.CornerRadius = new CornerRadius(20); volume.Padding = new Thickness(6, 12, 6, 12); volume.Width = 48; volume.Child = Skin.Stack(true, loud, slider, horn); volume.Opacity = 0; volume.IsHitTestVisible = false; stage.Children.Add(volume); Panel.SetZIndex(volume, 500);

            StackPanel off = Skin.Stack(true, Skin.Text("Your pet is having a break.", 14, true, Skin.Ink), Skin.With(Skin.Button("Wake it up", "Main", App.Toggle), 0, 10, 0, 0)); asleep = new Border(); asleep.Background = Skin.Pill; asleep.CornerRadius = new CornerRadius(18); asleep.Padding = new Thickness(22, 16, 22, 18); asleep.Child = off; asleep.HorizontalAlignment = HorizontalAlignment.Center; asleep.VerticalAlignment = VerticalAlignment.Center; Skin.Cell(this, asleep, 0, 0);

            stage.Children.Add(toy); Panel.SetZIndex(toy, 400); toy.Inside = delegate(double x, double y) { return x > 0 && y > 0 && x < w && y < h; };
            stage.MouseLeftButtonDown += delegate { Keyboard.ClearFocus(); Select(null); }; stage.ContextMenu = new ContextMenu(); stage.ContextMenuOpening += delegate(object o, ContextMenuEventArgs e) { if (e.Source != stage) return; stage.ContextMenu.Items.Clear(); stage.ContextMenu.Items.Add(App.Item("New file", delegate { FileView f = NewFile(NameFor("new", ".txt"), ""); Put(f, w / 2 - 40, h / 2 - 60); f.StartRename(); })); stage.ContextMenu.Items.Add(App.Item("Tidy up", Tidy)); stage.ContextMenu.Items.Add(App.Item("Call the toy", delegate { toy.T.X = w / 2; toy.T.Y = h * 0.6; toy.T.Z = 90; })); };
            stage.SizeChanged += delegate { w = stage.ActualWidth; h = stage.ActualHeight; Canvas.SetLeft(volume, 4); Canvas.SetTop(volume, Math.Max(0, h / 2 - 130)); if (!placed && w > 0) { placed = true; Tidy(); } };
        }

        void Add(UniformGrid g, string label, Doing on, Clip c, double still)
        {
            Tile t = new Tile(); t.On = on; t.Clip = c; t.Still = still; t.View = new PetView(Settings.Now.Species, 120, 66, on == Doing.Volume ? 0.50 : 0.58); t.View.FootY = on == Doing.Hard ? 0.70 : 0.82; t.View.Act = c; t.View.T = still; t.View.Playing = false; t.Label = Skin.Text(label, 12.5, false, Skin.Ink); t.Label.TextAlignment = TextAlignment.Center;
            StackPanel p = Skin.Stack(true, t.View, Skin.With(t.Label, 0, 1, 0, 6)); t.Button = Skin.Button(p, "Bare", delegate { Try(t); }); t.Button.Margin = new Thickness(3, 2, 3, 0); g.Children.Add(t.Button); tiles.Add(t);
        }
        void Try(Tile t)
        {
            if (t.On == Doing.Nothing) { App.Next(1); return; } if (App.Live == null) return; Live l = App.Live;
            if (t.On == Doing.Scroll) l.Do(delegate { l.Main.B.Wheel(-4); });
            else if (t.On == Doing.Volume) { volumeFor = 3; double v = Math.Max(0, l.Now.Volume < 0 ? slider.Value / 100 : l.Now.Volume); bool m = l.Now.Muted; l.Do(delegate { l.Main.B.Volume(v, m); }); }
            else { if (t.On == Doing.Drag) { toy.T.VZ = 330; toy.T.Z = Math.Max(1, toy.T.Z); } App.Perform(t.Clip); }
        }
        void Loud(double v, bool muted) { loud.Text = muted ? "off" : Math.Round(v * 100).ToString(); }

        public override void Enter() { if (App.Live != null) { App.Live.Arena = true; seenVolume = App.Live.Now.Volume; } }
        public override void Leave() { if (App.Live != null) App.Live.Arena = false; }
        public override void Refresh()
        {
            Settings g = Settings.Now; Species s = g.Species; asleep.Visibility = g.On ? Visibility.Collapsed : Visibility.Visible; Species next = Species.All[(Species.All.IndexOf(s) + 1) % Species.All.Count];
            foreach (Tile t in tiles) { bool other = t.On == Doing.Nothing; Species x = other ? next : s; t.View.Wear = g.WearOf(x); t.View.Set(x, t.Clip, t.Still); if (other) t.Label.Text = g.NameOf(next); if (t.On == Doing.Drag) t.Label.Text = "Drag " + (Toys.Stands(s.Toy) ? "the tree" : "the toy"); }
            toy.T.Kind = s.Toy; toy.InvalidateVisual(); home.Set(s); if (shown == s) return; shown = s; foreach (FileView f in files) if (f.Own) { f.Rename(s.File + f.Tail); f.Body = Story(s); }
        }

        public override void Tick(double now, double dt)
        {
            Peek p = App.Live == null ? new Peek() : App.Live.Now; Doing d = p.Showing ? p.Doing : Doing.Nothing; loading = d == Doing.Load ? loading + dt : 0;
            foreach (Tile t in tiles)
            {
                bool on = t.On != Doing.Nothing && t.On == d, move = on || t.Button.IsMouseOver; t.Lit = U.Approach(t.Lit, on ? 1 : 0, 14, dt); double plate = t.Lit < 0.02 ? 0 : t.Lit > 0.98 ? 1 : t.Lit; FontWeight b = on ? FontWeights.Bold : FontWeights.Normal; if (t.Label.FontWeight != b) t.Label.FontWeight = b;
                double fill = t.On == Doing.Load && on ? U.Clamp01(loading / 2.8) : 1; bool again = plate != t.View.Plate || fill != t.View.Filled; t.View.Plate = plate; t.View.Filled = fill;
                if (move) { t.View.Playing = true; t.View.Step(dt); } else if (t.View.T != t.Still) { t.View.Playing = false; t.View.T = t.Still; t.View.InvalidateVisual(); } else if (again) t.View.InvalidateVisual();
            }
            toy.Step(dt); home.Step(dt);
            // the slider follows the real volume
            if (p.Volume >= 0 && Math.Abs(p.Volume - seenVolume) > 0.003) { if (seenVolume > -1) volumeFor = 2.4; seenVolume = p.Volume; if (!slider.IsMouseCaptureWithin) { sliding = true; slider.Value = p.Volume * 100; sliding = false; } Loud(p.Volume, p.Muted); }
            if (volume.IsMouseOver || slider.IsMouseCaptureWithin) volumeFor = Math.Max(volumeFor, 1); volumeFor -= dt; double o = U.Approach(volume.Opacity, volumeFor > 0 ? 1 : 0, 12, dt); if (Math.Abs(o - volume.Opacity) > 0.002) volume.Opacity = o; volume.IsHitTestVisible = o > 0.3;
        }

        // ------------------------------------------------------------------ files

        static readonly Dictionary<string, string> plans = new Dictionary<string, string> {
            { "midnight", "Nap|Catch the yarn|Nap again" }, { "marmalade", "Second breakfast|Nap in the sun|Third breakfast" }, { "latte", "Brush my fur|Be admired|Brush my fur again" }, { "biscuit", "Fetch the ball|Fetch the ball|FETCH THE BALL" }, { "waffle", "Guard the door|Guard the bone|Guard my nap" },
            { "domino", "Run|Catch the frisbee|Count my spots" }, { "koda", "Howl at the moon|Howl at the postman|Rest my voice" }, { "mochi", "Hide|Nibble the carrot|Jump when nobody looks" }, { "cocoa", "Nap|Find my left ear|Nap" }, { "bao", "Eat bamboo|Sit under the bamboo|Eat that bamboo too" },
            { "teddy", "Hug someone|Honey|Hug someone else" }, { "gumdrop", "Sleep|Turn over|Sleep" }, { "maple", "Borrow a strawberry|Look innocent|Borrow another one" }, { "peanut", "Run|Hide all the seeds|Forget where" }, { "truffle", "Mud bath|Normal bath|Mud bath" } };
        static string Story(Species s) { string[] p = plans[s.Id].Split('|'); string f = s.File; return f + "\n" + f + " " + f + "\n" + f + " " + f + " " + f + "\n\nTo do\n1. " + p[0] + "\n2. " + p[1] + "\n3. " + p[2]; }

        void Tidy()
        {
            Species s = Settings.Now.Species; foreach (FileView f in files.ToArray()) stage.Children.Remove(f); files.Clear(); for (int i = stage.Children.Count - 1; i >= 0; i--) if (stage.Children[i] is MiniWindow) stage.Children.RemoveAt(i);
            FileView n = NewFile(s.File + ".txt", Story(s)); n.Own = true; Put(n, w - 106, 8); toy.T.X = w * 0.70; toy.T.Y = h * 0.66; toy.T.VX = toy.T.VY = 0; toy.T.Z = 60;
        }
        string NameFor(string stem, string tail) { string n = stem + tail; for (int i = 2; ; i++) { bool used = false; foreach (FileView f in files) used |= f.Title == n; if (!used) return n; n = stem + " " + i + tail; } }
        FileView NewFile(string name, string body)
        {
            FileView f = new FileView(name, body); files.Add(f); f.Picked = delegate { Select(f); Panel.SetZIndex(f, ++top); }; f.Opened = delegate { Read(f, false); }; f.Bounds = delegate { return new Size(w, h); }; f.ContextMenu = new ContextMenu(); f.ContextMenuOpening += delegate { Select(f); Fill(f); }; return f;
        }
        void Put(FileView f, double x, double y) { if (!stage.Children.Contains(f)) stage.Children.Add(f); Canvas.SetLeft(f, U.Clamp(x, 0, Math.Max(0, w - f.Width))); Canvas.SetTop(f, U.Clamp(y, 0, Math.Max(0, h - 100))); Panel.SetZIndex(f, ++top); }
        void Beside(FileView from, FileView n) { double x = Canvas.GetLeft(from), y = Canvas.GetTop(from) + 104; if (y > h - 104) { y = Canvas.GetTop(from); x -= 104; } n.Tag = from.Tag; Put(n, x, y); Select(n); }
        void Select(FileView f) { foreach (FileView x in files) x.Selected = x == f; }

        /// <summary>The right-click menu. Everything in it does something.</summary>
        void Fill(FileView f)
        {
            ItemCollection m = f.ContextMenu.Items; m.Clear(); Species s = Settings.Now.Species; m.Add(App.Item("Open", delegate { Read(f, false); })); MenuItem with = App.Item("Open with", null); with.Items.Add(App.Item("Notepad (default)", delegate { Read(f, false); })); with.Items.Add(App.Item("Large print", delegate { Read(f, true); })); with.Items.Add(App.Item("Let " + Settings.Now.NameOf(s) + " read it", delegate { Aloud(f); })); m.Add(with);
            m.Add(new Separator()); m.Add(App.Item("Delete", delegate { stage.Children.Remove(f); files.Remove(f); })); m.Add(new Separator());
            m.Add(App.Item("Properties", delegate { Info(f); })); m.Add(App.Item("Rename", f.StartRename)); m.Add(App.Item("Compress to ZIP file", delegate { FileView n = NewFile(NameFor(f.Stem, ".zip"), f.Body); n.Zip = true; Beside(f, n); })); m.Add(App.Item("Duplicate", delegate { FileView n = NewFile(NameFor(f.Stem + " copy", f.Ext), f.Body); n.Zip = f.Zip; if (f.Own) { n.Own = true; n.Tail = n.Title.Substring(f.Stem.Length); } Beside(f, n); })); m.Add(App.Item("Create shortcut", delegate { FileView n = NewFile(NameFor(f.Stem + " - shortcut", ""), f.Body); n.Link = f.Link ?? f; Beside(f, n); }));
            m.Add(new Separator()); StackPanel dots = Skin.Stack(false); dots.Margin = new Thickness(8, 4, 8, 6); foreach (string c in new string[] { "", "#EF5B5B", "#F29B3F", "#EBC52F", "#5CC26A", "#4C8DF0", "#A866D8", "#9A9A98" })
            {
                string k = c; Border b = new Border(); b.Width = b.Height = 15; b.CornerRadius = new CornerRadius(8); b.Margin = new Thickness(3, 0, 3, 0); b.Cursor = Cursors.Hand; b.Background = k == "" ? Brushes.White : Ink.Solid(Species.Hex(k)); if (k == "") { b.BorderBrush = Skin.Soft; b.BorderThickness = new Thickness(1.2); } b.ToolTip = k == "" ? "No tag" : "Tag"; b.MouseLeftButtonUp += delegate { f.Tag = k == "" ? null : k; f.ContextMenu.IsOpen = false; }; dots.Children.Add(b);
            }
            m.Add(dots);
        }
        void Aloud(FileView f) { string t = f.Body.Trim(); int n = t.IndexOf("\n\n"); if (n > 0) t = t.Substring(0, n); t = t.Replace('\n', ' '); if (t == "") t = "It's empty!"; if (t.Length > 70) t = t.Substring(0, 68) + "..."; if (App.Live != null) App.Live.Do(delegate { App.Live.Speak(t, 3); }); }

        void Read(FileView f, bool large)
        {
            if (f.Link != null) f = f.Link; FileView doc = f;
            if (f.Zip) { FileView n = NewFile(NameFor(f.Stem + " unpacked", ".txt"), f.Body); Beside(f, n); return; }
            TextBox t = new TextBox(); t.Text = f.Body; t.AcceptsReturn = true; t.TextWrapping = TextWrapping.Wrap; t.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; t.VerticalContentAlignment = VerticalAlignment.Top; t.Background = Brushes.White; t.FontSize = large ? 24 : 13.5; if (large) t.FontFamily = Fx.Hand; t.Style = Skin.Style("Paper"); t.Width = large ? 420 : 300; t.Height = large ? 300 : 178; t.TextChanged += delegate { doc.Body = t.Text; }; Show(f.Title, t);
        }
        void Info(FileView f)
        {
            int n = Encoding.UTF8.GetByteCount(f.Body); Grid g = new Grid(); g.Margin = new Thickness(18, 12, 22, 18); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            string[] rows = { "Type", f.Zip ? "ZIP archive" : f.Link != null ? "Shortcut" : "Text document", "Size", n + " bytes (" + (n == 0 ? "0" : ((n + 4095) / 4096 * 4).ToString()) + " KB on disk)", "Location", "Playground", "Created", f.Born.ToString("d MMMM yyyy, HH:mm"), "Tag", f.Tag == null ? "None" : "" };
            for (int i = 0; i < rows.Length; i += 2) { g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Skin.Cell(g, Skin.With(Skin.Text(rows[i], 13, false, Skin.Soft), 0, 5, 0, 0), i / 2, 0); if (rows[i + 1] != "") Skin.Cell(g, Skin.With(Skin.Text(rows[i + 1], 13, false, Skin.Ink), 0, 5, 0, 0), i / 2, 1); else { Border dot = new Border(); dot.Width = dot.Height = 13; dot.CornerRadius = new CornerRadius(7); dot.Background = Ink.Solid(Species.Hex((string)f.Tag)); dot.HorizontalAlignment = HorizontalAlignment.Left; Skin.Cell(g, Skin.With(dot, 0, 7, 0, 0), i / 2, 1); } }
            Show(f.Title + " properties", g);
        }
        void Show(string title, FrameworkElement body)
        {
            MiniWindow m = null; m = new MiniWindow(title, body, delegate { stage.Children.Remove(m); }); m.Bounds = delegate { return new Size(w, h); }; m.Picked = delegate { Panel.SetZIndex(m, ++top); }; int n = 0; foreach (UIElement e in stage.Children) if (e is MiniWindow) n++; stage.Children.Add(m); Panel.SetZIndex(m, ++top);
            m.Measure(new Size(2000, 2000)); Canvas.SetLeft(m, U.Clamp(w * 0.40 - m.DesiredSize.Width / 2 + n % 6 * 26, 0, Math.Max(0, w - m.DesiredSize.Width))); Canvas.SetTop(m, U.Clamp(h * 0.42 - m.DesiredSize.Height / 2 + n % 6 * 22, 0, Math.Max(0, h - m.DesiredSize.Height)));
        }

        // ------------------------------------------------------------------ things on the stage

        /// <summary>Something you can pick up and put down on the stage.</summary>
        abstract class Piece : Grid
        {
            public Func<Size> Bounds; public Action Picked, Opened; Point grab; bool held, moved;
            protected void Handle(FrameworkElement e)
            {
                e.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs a) { Keyboard.ClearFocus(); if (Picked != null) Picked(); a.Handled = true; if (a.ClickCount == 2 && Opened != null) { Opened(); return; } grab = a.GetPosition(this); moved = false; held = e.CaptureMouse(); };
                e.MouseMove += delegate(object o, MouseEventArgs a) { if (!held) return; Point p = a.GetPosition((IInputElement)Parent); double x = p.X - grab.X, y = p.Y - grab.Y; if (!moved && Math.Abs(x - Canvas.GetLeft(this)) + Math.Abs(y - Canvas.GetTop(this)) < 4) return; moved = true; Size b = Bounds(); Canvas.SetLeft(this, U.Clamp(x, 24 - ActualWidth, b.Width - 24)); Canvas.SetTop(this, U.Clamp(y, 0, b.Height - 24)); };
                e.MouseLeftButtonUp += delegate { if (held) { held = false; e.ReleaseMouseCapture(); } }; e.LostMouseCapture += delegate { held = false; };
            }
        }

        sealed class FileView : Piece
        {
            public string Title, Body, Tail = ".txt"; public bool Own; public FileView Link; public readonly DateTime Born = DateTime.Now; bool zip, selected; readonly Sheet sheet; readonly TextBlock label; readonly Border plate; readonly TextBox edit; string tag;
            public bool Zip { get { return zip; } set { zip = value; sheet.InvalidateVisual(); } }
            public new string Tag { get { return tag; } set { tag = value; Retitle(); } }
            public bool Selected { get { return selected; } set { selected = value; Retitle(); sheet.InvalidateVisual(); } }
            public string Ext { get { int i = Title.LastIndexOf('.'); return i > 0 ? Title.Substring(i) : ""; } }
            public string Stem { get { int i = Title.LastIndexOf('.'); return i > 0 ? Title.Substring(0, i) : Title; } }

            public FileView(string name, string body)
            {
                Title = name; Body = body; Width = 98; Background = Brushes.Transparent; sheet = new Sheet(this); label = Skin.Text(name, 12.5, false, Skin.Ink); label.TextAlignment = TextAlignment.Center; label.MaxWidth = 90; plate = new Border(); plate.CornerRadius = new CornerRadius(4); plate.Padding = new Thickness(5, 0, 5, 1); plate.HorizontalAlignment = HorizontalAlignment.Center; plate.Child = label;
                edit = new TextBox(); edit.Visibility = Visibility.Collapsed; edit.FontSize = 12.5; edit.Padding = new Thickness(4, 1, 4, 2); edit.TextAlignment = TextAlignment.Center; edit.MaxLength = 30; edit.LostKeyboardFocus += delegate { EndRename(true); }; edit.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter || e.Key == Key.Escape) { EndRename(e.Key == Key.Enter); e.Handled = true; } };
                StackPanel p = Skin.Stack(true, sheet, plate, edit); Children.Add(p); Cursor = Cursors.Arrow; Handle(this); Retitle();
            }
            void Retitle()
            {
                label.Inlines.Clear(); if (tag != null) { Run r = new Run("\u25CF "); r.Foreground = Ink.Solid(Species.Hex(tag)); label.Inlines.Add(r); } label.Inlines.Add(new Run(Title)); label.Foreground = selected ? Brushes.White : Skin.Ink; plate.Background = selected ? Ink.Solid(Species.Hex("#2F6BD8")) : Brushes.Transparent; sheet.InvalidateVisual();
            }
            public void Rename(string n) { Title = n; Retitle(); }
            public void StartRename() { edit.Text = Title; plate.Visibility = Visibility.Collapsed; edit.Visibility = Visibility.Visible; Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(delegate { edit.Focus(); edit.Select(0, Stem.Length); })); }
            void EndRename(bool keep) { if (edit.Visibility != Visibility.Visible) return; string t = edit.Text.Trim(); if (keep && t != "" && t != Title) { Title = t; Own = false; } edit.Visibility = Visibility.Collapsed; plate.Visibility = Visibility.Visible; Retitle(); }

            /// <summary>The icon: a sheet of paper with a folded corner.</summary>
            sealed class Sheet : FrameworkElement
            {
                static readonly Geometry page = Shapes.Path("M4,0 L28,0 L40,12 L40,48 C40,50.2 38.2,52 36,52 L4,52 C1.8,52 0,50.2 0,48 L0,4 C0,1.8 1.8,0 4,0 Z"), fold = Shapes.Path("M28,0 L28,9 C28,10.7 29.3,12 31,12 L40,12 Z"); readonly FileView f; public Sheet(FileView f) { this.f = f; Height = 66; Width = 74; }
                protected override void OnRender(DrawingContext dc)
                {
                    if (f.selected) dc.DrawRoundedRectangle(Ink.Solid(Color.FromArgb(26, 0, 0, 0)), null, new Rect(5, 0, 64, 64), 8, 8); dc.PushTransform(new TranslateTransform(17, 6)); Pen edge = Ink.Line(Species.Hex("#CFD0CA"), 1); dc.DrawGeometry(Brushes.White, edge, page); dc.DrawGeometry(Ink.Solid(Species.Hex("#E9EAE4")), edge, fold);
                    if (f.zip) for (int i = 0; i < 6; i++) dc.DrawRectangle(Ink.Solid(Species.Hex("#8C8E88")), null, new Rect(i % 2 == 0 ? 15 : 19, 3 + i * 4.6, 4.6, 3)); else for (int i = 0; i < 5; i++) dc.DrawLine(Ink.Line(Species.Hex("#C9CBC4"), 1.4), new Point(7, 16 + i * 4.6), new Point(i == 4 ? 22 : i == 0 ? 25 : 33, 16 + i * 4.6));
                    FormattedText t = Fx.Text(f.zip ? "ZIP" : "TXT", new Typeface(Skin.Font, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 8.5, Ink.Solid(Species.Hex("#8C8E88")), 40); dc.DrawText(t, new Point(0, 38.5));
                    if (f.Link != null) { dc.DrawRoundedRectangle(Brushes.White, edge, new Rect(-5, 37, 17, 17), 4, 4); dc.DrawGeometry(null, Ink.Line(Species.Hex("#2F6BD8"), 2), Shapes.Path("M0,50 L7,42 M2.4,41.6 L7.4,41.6 L7.4,46.8")); } dc.Pop();
                }
            }
        }

        sealed class MiniWindow : Piece
        {
            public MiniWindow(string title, FrameworkElement body, Action close)
            {
                Border shade = new Border(); shade.CornerRadius = new CornerRadius(11); shade.Background = Brushes.White; DropShadowEffect e = new DropShadowEffect(); e.BlurRadius = 26; e.ShadowDepth = 8; e.Direction = 270; e.Opacity = 0.26; shade.Effect = e; Children.Add(shade);
                TextBlock t = Skin.Text(title, 12.5, true, Skin.Ink); t.TextAlignment = TextAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new Thickness(36, 0, 36, 0); Button x = Skin.Round(0xE8BB, "Close", 22, close); x.HorizontalAlignment = HorizontalAlignment.Right; x.Margin = new Thickness(0, 0, 6, 0);
                Grid bar = new Grid(); bar.Height = 32; Border back = new Border(); back.Background = Ink.Solid(Species.Hex("#E6E7E1")); back.CornerRadius = new CornerRadius(11, 11, 0, 0); back.Cursor = Cursors.Arrow; bar.Children.Add(back); t.IsHitTestVisible = false; bar.Children.Add(t); bar.Children.Add(x); Handle(back); Children.Add(Skin.Stack(true, bar, body)); PreviewMouseDown += delegate { if (Picked != null) Picked(); };
            }
        }

        /// <summary>The pet's own toy, with the same physics as the one on the real desktop.</summary>
        sealed class ToyPiece : FrameworkElement
        {
            public readonly ToyBody T = new ToyBody(); public Func<double, double, bool> Inside; readonly List<double[]> path = new List<double[]>(); readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew(); double gx, gy, clock; const double Unit = 1.05;
            public ToyPiece() { Cursor = Cursors.Arrow; }
            public void Step(double dt)
            {
                clock += dt; bool rest = T.Resting && !Toys.Stands(T.Kind); T.Step(dt, 1, Toys.Reach(T.Kind) * Unit, Inside); if (!rest || !T.Resting) InvalidateVisual(); else if (Toys.Stands(T.Kind)) InvalidateVisual(); Canvas.SetLeft(this, T.X); Canvas.SetTop(this, T.Y);
            }
            protected override void OnRender(DrawingContext dc)
            {
                if (Toys.Stands(T.Kind)) dc.DrawRectangle(Brushes.Transparent, null, new Rect(-32, -118, 64, 126)); else dc.DrawEllipse(Brushes.Transparent, null, new Point(0, 0), 24, 24); dc.PushTransform(new ScaleTransform(Unit, Unit)); Toys.Draw(dc, T.Kind, T.Spin, T.Z / Unit, true, clock); dc.Pop();
            }
            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Point p = e.GetPosition((IInputElement)Parent); gx = T.X - p.X; gy = T.Y - p.Y; path.Clear(); T.Held = CaptureMouse(); T.VX = T.VY = 0; e.Handled = true; }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (!T.Held) return; Point p = e.GetPosition((IInputElement)Parent); double x = p.X + gx, y = p.Y + gy, now = watch.Elapsed.TotalSeconds; if (Inside(x, T.Y)) T.X = x; if (Inside(T.X, y)) T.Y = y; path.Add(new double[] { now, p.X, p.Y }); while (path.Count > 1 && now - path[0][0] > 0.09) path.RemoveAt(0); Canvas.SetLeft(this, T.X); Canvas.SetTop(this, T.Y);
            }
            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                if (!T.Held) return; double now = watch.Elapsed.TotalSeconds, vx = 0, vy = 0; while (path.Count > 0 && now - path[0][0] > 0.12) path.RemoveAt(0); if (path.Count > 1) { double[] a = path[0], b = path[path.Count - 1]; double t = Math.Max(0.01, b[0] - a[0]); vx = (b[1] - a[1]) / t; vy = (b[2] - a[2]) / t; }
                T.Throw(vx, vy, 1); ReleaseMouseCapture(); e.Handled = true;
            }
            protected override void OnLostMouseCapture(MouseEventArgs e) { T.Held = false; }
        }
    }
}
