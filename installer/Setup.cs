using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>The installer: pick a pet, press Install, done. PetCursorSetup.exe --quiet does the same without a window.</summary>
    static class Setup
    {
        public static Stream Program { get { return Assembly.GetExecutingAssembly().GetManifestResourceStream("PetCursor.exe"); } }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Settings.Load(); if (Array.IndexOf(args, "--quiet") < 0) { App.Prepare(); new SetupWindow().ShowDialog(); return 0; }
                using (Stream p = Program) Install.Put(p, Install.HasIcon, Install.Here && Install.Starts(Install.Exe), delegate { }); return 0;
            }
            catch (Exception e) { if (Array.IndexOf(args, "--quiet") < 0) MessageBox.Show("Pet Cursor could not be installed.\n\n" + e.Message, "Pet Cursor", MessageBoxButton.OK, MessageBoxImage.Warning); return 1; }
        }
    }

    sealed class SetupWindow : PetWindow
    {
        readonly HomeView home = new HomeView(); readonly PetView pet; readonly ContentControl side = new ContentControl(); readonly TextBlock who; readonly CheckBox icon, start; readonly List<PetView> faces = new List<PetView>(); readonly FrameworkElement choose; readonly Button go;
        readonly bool update = Install.Here; Species s = Settings.Now.Species; readonly List<KeyValuePair<double, string>> steps = new List<KeyValuePair<double, string>>(); double shown; string error; bool working, finished; Track track; TextBlock step;

        public SetupWindow() : base("Pet Cursor", 780, 548)
        {
            home.Middle = true; home.Set(s); pet = new PetView(s, 316, 330, 1.95); pet.FootY = 0.84; pet.VerticalAlignment = VerticalAlignment.Bottom; pet.HorizontalAlignment = HorizontalAlignment.Center; pet.Wear = Settings.Now.WearOf(s); pet.Play(Clips.Wave, true); pet.Ended = delegate { pet.Act = finished ? Clips.Dance : Clips.Idle; };
            Grid hero = new Grid(); hero.Width = 330; hero.Children.Add(home); hero.Children.Add(pet);

            // 1. choose
            UniformGrid grid = new UniformGrid(); grid.Columns = 5; grid.Margin = new Thickness(-3, 12, -3, 0); foreach (Species x in Species.All)
            {
                Species one = x; PetView v = new PetView(x, 58, 52, 0.80); v.Face = true; v.FootY = 0.60; v.Playing = false; faces.Add(v); RadioButton b = Skin.Radio(v, "Swatch", "pet", delegate { Pick(one); }); b.Margin = new Thickness(3); b.IsChecked = x == s; System.Windows.Automation.AutomationProperties.SetName(b, x.Name + ", " + x.Kind); grid.Children.Add(b);
            }
            who = Skin.Text("", 13.5, false, Skin.Soft); icon = Skin.Switch("Icon on the desktop", null, !update || Install.HasIcon, delegate { }); start = Skin.Switch("Start with Windows", null, !update || Install.Starts(Install.Exe), delegate { }); go = Skin.Button(update ? "Update" : "Install", "Main", Begin); go.IsDefault = true;
            TextBlock small = Skin.Text("Only for you on this PC. No administrator needed.", 12, false, Skin.Soft); small.TextAlignment = TextAlignment.Center; StackPanel low = Skin.Stack(true, icon, Skin.With(start, 0, 9, 0, 0), Skin.With(go, 0, 16, 0, 0), Skin.With(small, 0, 7, 0, 0));
            DockPanel a = new DockPanel(); DockPanel.SetDock(low, Dock.Bottom); a.Children.Add(low); a.Children.Add(Skin.Stack(true, Skin.Title(update ? "Pet Cursor is already here" : "Pick your first pet"), Skin.With(who, 0, 3, 0, 0), grid)); choose = a; side.Content = choose; side.Margin = new Thickness(26, 4, 4, 4);

            DockPanel all = new DockPanel(); all.Children.Add(hero); all.Children.Add(side); Fill(all, null); Describe(); Moving += Step; Closing += delegate(object o, System.ComponentModel.CancelEventArgs e) { e.Cancel = working; };
        }
        void Describe() { who.Text = Settings.Now.NameOf(s) + ", " + s.Kind.ToLowerInvariant() + ". " + s.Trait + "."; }
        void Pick(Species n) { if (n == s) return; s = n; Skin.Accent(s.Accent); home.Set(s); pet.Wear = Settings.Now.WearOf(s); pet.Set(s, Clips.Idle, 0); pet.Play(Clips.Wave, true); Describe(); }

        // 2. install
        void Begin()
        {
            working = true; error = null; shown = 0; steps.Clear(); track = new Track(s); step = Skin.Text("", 13.5, false, Skin.Soft); StackPanel p = Skin.Stack(true, Skin.Title(Settings.Now.NameOf(s) + " is moving in"), Skin.With(step, 0, 4, 0, 34), track); p.VerticalAlignment = VerticalAlignment.Center; side.Content = p; pet.Heading = 28 * U.Rad; pet.Act = Clips.Run; pet.Once = false; pet.T = 0;
            bool wantIcon = icon.IsChecked == true, wantStart = start.IsChecked == true; string id = s.Id; Thread t = new Thread(delegate()
            {
                try { using (Stream f = Setup.Program) Install.Put(f, wantIcon, wantStart, delegate(string what, double far) { if (far < 1) Tell(far, what); }); if (Settings.Now.Pet != id) { Settings.Now.Pet = id; if (Settings.Now.Friend == id) Settings.Now.Friend = ""; Settings.Now.Save(); } Tell(1, "Done"); }
                catch (Exception e) { lock (steps) error = e.Message; }
            }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }
        void Tell(double far, string what) { lock (steps) steps.Add(new KeyValuePair<double, string>(far, what)); }
        void Step(double dt)
        {
            home.Step(dt); pet.Step(dt); foreach (PetView v in faces) { RadioButton b = v.Parent as RadioButton; bool hot = b != null && b.IsMouseOver; if (hot) { v.Playing = true; v.Step(dt); } else if (v.T != 0) { v.T = 0; v.InvalidateVisual(); } }
            if (!working) return; string what = ""; double far = 0;
            // the bar runs at a pace you can follow, but never ahead of the real work
            lock (steps) { if (error != null) { Sorry(); return; } foreach (KeyValuePair<double, string> k in steps) { far = k.Key; if (what == "" || k.Key <= shown + 0.02) what = k.Value; } }
            shown = Math.Min(far, shown + dt * 0.62); track.Far = shown; track.Step(dt); if (step.Text != what) step.Text = what; if (shown >= 1) Ready();
        }

        // 3. done
        void Ready()
        {
            working = false; finished = true; string n = Settings.Now.NameOf(s); pet.Heading = PetView.Rest(s); pet.Play(Clips.Trick, true); Button open = Skin.Button("Say hello to " + (n.Length > 14 ? "your pet" : n), "Main", delegate { Launch(); Close(); }), close = Skin.Button("Close", "Pill", Close); open.IsDefault = close.IsCancel = true;
            StackPanel p = Skin.Stack(true, Skin.Title(n + (update ? " is up to date" : " has moved in!")), Skin.With(Skin.Text("Your pet lives next to the clock: click its face there to change pets, toys and outfits, or right-click it to quit.", 13.5, false, Skin.Soft), 0, 6, 0, 0));
            if (Settings.Now.Keys) { p.Children.Add(Skin.With(Skin.Text("These keys work everywhere", 13.5, true, Skin.Ink), 0, 16, 0, 1)); p.Children.Add(Skin.Shortcuts()); }
            p.Children.Add(Skin.With(Skin.Text("You can remove Pet Cursor any time in the Windows settings, under Apps.", 13.5, false, Skin.Soft), 0, 16, 0, 22)); p.Children.Add(Skin.Stack(false, open, Skin.With(close, 8, 0, 0, 0))); p.VerticalAlignment = VerticalAlignment.Center; side.Content = p; open.Focus();
        }
        static void Launch() { try { ProcessStartInfo i = new ProcessStartInfo(Install.Exe); i.WorkingDirectory = Install.Folder; i.UseShellExecute = false; Process.Start(i); } catch (Exception e) { MessageBox.Show(e.Message, "Pet Cursor", MessageBoxButton.OK, MessageBoxImage.Warning); } }
        void Sorry()
        {
            working = false; pet.Heading = PetView.Rest(s); pet.Act = Clips.Sit; pet.T = 0; Button again = Skin.Button("Try again", "Main", Begin), close = Skin.Button("Close", "Pill", Close); again.IsDefault = close.IsCancel = true;
            StackPanel p = Skin.Stack(true, Skin.Title("That didn't work"), Skin.With(Skin.Text(error, 13.5, false, Skin.Soft), 0, 6, 0, 24), Skin.Stack(false, again, Skin.With(close, 8, 0, 0, 0))); p.VerticalAlignment = VerticalAlignment.Center; side.Content = p;
        }

        /// <summary>A progress bar with somebody running on it.</summary>
        sealed class Track : Canvas
        {
            readonly Border back = new Border(), front = new Border(); readonly PetView runner; public double Far { set { double w = Math.Max(10, ActualWidth - 34) * value + 17; front.Width = w; SetLeft(runner, w - 40); } }
            public Track(Species s) { Height = 58; back.Height = front.Height = 8; back.CornerRadius = front.CornerRadius = new CornerRadius(4); back.Background = Ink.Solid(Color.FromArgb(28, 0, 0, 0)); front.SetResourceReference(Border.BackgroundProperty, "Accent"); front.Width = 10; SetTop(back, 50); SetTop(front, 50); Children.Add(back); Children.Add(front); runner = new PetView(s, 80, 58, 0.56); runner.FootY = 0.90; runner.Act = Clips.Run; runner.Heading = 14 * U.Rad; runner.Wear = Settings.Now.WearOf(s); Children.Add(runner); SetLeft(runner, -24); SetTop(runner, -2); SizeChanged += delegate { back.Width = ActualWidth; }; }
            public void Step(double dt) { runner.Step(dt); }
        }
    }
}
