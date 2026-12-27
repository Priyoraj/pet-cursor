using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>A second pet, toys, the focus timer, reminders and little habits.</summary>
    sealed class ExtrasPage : Page
    {
        readonly Dictionary<string, RadioButton> friends = new Dictionary<string, RadioButton>(), toys = new Dictionary<string, RadioButton>(); readonly List<PetView> faces = new List<PetView>(); readonly CheckBox toyOut; readonly Button focus; readonly TextBlock left, about; readonly Dictionary<int, RadioButton> minutes = new Dictionary<int, RadioButton>(); readonly TextBox note; readonly List<Action> sync = new List<Action>(); readonly ToyView own; bool running;

        public ExtrasPage()
        {
            Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); Children.Add(Skin.Scroll(g));

            // a friend
            UniformGrid f = new UniformGrid(); f.Columns = 8; f.Margin = new Thickness(-3, 8, -3, 0); friends[""] = Pick(f, "friend", "Nobody", None(), delegate { Settings.Now.Friend = ""; App.Touch(); });
            foreach (Species x in Species.All) { Species s = x; PetView v = new PetView(s, 42, 42, 0.74); v.Face = true; v.FootY = 0.58; faces.Add(v); friends[s.Id] = Pick(f, "friend", s.Name, v, delegate { Settings.Now.Friend = s.Id; App.Touch(); }); }
            Border friend = Skin.Box(Head("A friend"), Note("A second pet that walks along beside your pointer."), f);

            // toys
            toyOut = Skin.Switch("Put a toy on the desktop", null, false, App.ToyOut); UniformGrid t = new UniformGrid(); t.Columns = 8; t.Margin = new Thickness(-3, 10, -3, 0); own = new ToyView(ToyKind.Yarn, 34, 1.15); toys["auto"] = Pick(t, "toy", "Always my pet's favourite", Star(own), delegate { Choose("auto"); });
            foreach (ToyKind x in Enum.GetValues(typeof(ToyKind))) { string k = x.ToString(); toys[k] = Pick(t, "toy", Toys.Name(x), new ToyView(x, 40, 1.35), delegate { Choose(k); }); }
            Button call = Skin.Button("Bring it here", "Pill", delegate { if (!Settings.Now.ToyOut) App.ToyOut(true); if (App.Live != null) App.Live.Do(App.Live.Fetch); }); call.HorizontalAlignment = HorizontalAlignment.Left;
            Border toy = Skin.Box(Head("Toys"), Note("Throw it anywhere. A friend, or a pet that follows you, brings it back."), Skin.With(toyOut, 0, 10, 0, 0), t, Skin.With(call, 0, 12, 0, 0));
            StackPanel a = Skin.Stack(true, friend, Skin.With(toy, 0, 14, 0, 0)); a.Margin = new Thickness(0, 0, 7, 0); Skin.Cell(g, a, 0, 0);

            // focus
            StackPanel m = Skin.Stack(false); foreach (int x in new int[] { 15, 25, 45, 60 }) { int n = x; RadioButton b = Skin.Radio(n + " min", "Choice", "focus", delegate { Settings.Now.Focus = n; App.Touch(); }); b.Margin = new Thickness(0, 0, 6, 0); b.Padding = new Thickness(12, 7, 12, 8); minutes[n] = b; m.Children.Add(b); }
            focus = Skin.Button("Start", "Main", delegate { App.Focus(!running); }); focus.MinWidth = 92; left = Skin.Text("", 26, true, Skin.Ink); left.VerticalAlignment = VerticalAlignment.Center; left.IsHitTestVisible = false; about = Note(""); Grid row = new Grid(); row.Margin = new Thickness(0, 12, 0, 0); row.Height = 36; row.Children.Add(m); row.Children.Add(left); focus.HorizontalAlignment = HorizontalAlignment.Right; row.Children.Add(focus);
            Border work = Skin.Box(Head("Focus time"), about, row);

            // reminders
            note = new TextBox(); note.MaxLength = 60; note.LostKeyboardFocus += delegate { Keep(); }; note.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) { Keep(); Keyboard.ClearFocus(); } }; System.Windows.Automation.AutomationProperties.SetName(note, "Your own reminder");
            TextBlock ghost = Skin.Text("Your own, like: call grandma", 13.5, false, Skin.Soft); ghost.IsHitTestVisible = false; ghost.VerticalAlignment = VerticalAlignment.Center; ghost.Margin = new Thickness(12, 0, 0, 1); note.TextChanged += delegate { ghost.Visibility = note.Text == "" ? Visibility.Visible : Visibility.Collapsed; }; Grid mine = new Grid(); mine.Children.Add(note); mine.Children.Add(ghost); mine.Margin = new Thickness(-2, 18, -2, 2);
            Border remind = Skin.Box(Head("Gentle reminders"), Note("Your pet tells you in its own words. Only time at the computer counts."), Every("Drink water", new int[] { 0, 30, 60, 120 }, delegate { return Settings.Now.Water; }, delegate(int v) { Settings.Now.Water = v; }), Every("Stretch", new int[] { 0, 30, 60, 120 }, delegate { return Settings.Now.Stretch; }, delegate(int v) { Settings.Now.Stretch = v; }), Every("Rest your eyes", new int[] { 0, 20, 40, 60 }, delegate { return Settings.Now.Eyes; }, delegate(int v) { Settings.Now.Eyes = v; }), mine, Every("Say it", new int[] { 0, 30, 60, 120 }, delegate { return Settings.Now.NoteEvery; }, delegate(int v) { Settings.Now.NoteEvery = v; }));
            DockPanel c = new DockPanel(); DockPanel.SetDock(work, Dock.Top); c.Children.Add(work); c.Children.Add(Skin.With(remind, 0, 14, 0, 0)); c.Margin = new Thickness(7, 0, 0, 0); Skin.Cell(g, c, 0, 1);

            // habits
            UniformGrid h = new UniformGrid(); h.Columns = 2; h.Margin = new Thickness(-14, 6, -14, -4);
            Habit(h, "Types along with you", "Gets out a tiny laptop when you do. It never sees what you type.", delegate { return Settings.Now.Typing; }, delegate(bool v) { Settings.Now.Typing = v; }); Habit(h, "Dances to music", "Puts on headphones when your PC plays something.", delegate { return Settings.Now.Dance; }, delegate(bool v) { Settings.Now.Dance = v; });
            Habit(h, "Leaves paw prints", "They fade after two seconds.", delegate { return Settings.Now.Prints; }, delegate(bool v) { Settings.Now.Prints = v; }); Habit(h, "Shows mouse clicks", "A small mouse lights up next to the pet. Handy for videos.", delegate { return Settings.Now.Clicks; }, delegate(bool v) { Settings.Now.Clicks = v; });
            Habit(h, "Talks now and then", "Says something when it has nothing to do.", delegate { return Settings.Now.Chatty; }, delegate(bool v) { Settings.Now.Chatty = v; }); Habit(h, "Shows off its trick", "When you leave it alone for a while.", delegate { return Settings.Now.Playful; }, delegate(bool v) { Settings.Now.Playful = v; });
            Habit(h, "Wears a nightcap", "Between 10 in the evening and 6 in the morning.", delegate { return Settings.Now.Nightcap; }, delegate(bool v) { Settings.Now.Nightcap = v; }); Habit(h, "Watches the battery", "Tells you when it drops to 20, 10 and 5 percent.", delegate { return Settings.Now.Battery; }, delegate(bool v) { Settings.Now.Battery = v; });
            Border habits = Skin.Box(Head("Little habits"), h); habits.Margin = new Thickness(0, 14, 0, 0); Grid.SetColumnSpan(habits, 2); Skin.Cell(g, habits, 1, 0);
        }

        public static TextBlock Head(string s) { return Skin.Text(s, 16, true, Skin.Ink); }
        public static TextBlock Note(string s) { return Skin.With(Skin.Text(s, 12.5, false, Skin.Soft), 0, 2, 0, 0); }
        static RadioButton Pick(Panel p, string group, string name, UIElement content, Action act) { RadioButton b = Skin.Radio(content, "Swatch", group, act); b.Margin = new Thickness(3); b.Height = 47; Skin.Name(b, name); p.Children.Add(b); return b; }
        static UIElement None() { TextBlock t = Skin.Icon(0xE711, 15); t.Foreground = Skin.Soft; return t; }
        /// <summary>The pet's own favourite, marked with a small star.</summary>
        static UIElement Star(ToyView v) { Grid g = new Grid(); g.Children.Add(v); TextBlock s = Skin.Icon(0xE735, 11); s.HorizontalAlignment = HorizontalAlignment.Right; s.VerticalAlignment = VerticalAlignment.Top; s.Margin = new Thickness(0, -3, -6, 0); s.Foreground = Ink.Solid(Species.Hex("#C98A12")); g.Children.Add(s); return g; }
        void Choose(string k) { Settings.Now.Toy = k; Settings.Now.ToyOut = true; App.Touch(); }
        void Keep() { string n = note.Text.Trim(); if (n == Settings.Now.Note) return; Settings.Now.Note = n; if (n != "" && Settings.Now.NoteEvery == 0) Settings.Now.NoteEvery = 60; App.Touch(); }

        FrameworkElement Every(string label, int[] mins, Func<int> get, Action<int> set)
        {
            Grid g = new Grid(); g.Margin = new Thickness(0, 13, 0, 0); TextBlock t = Skin.Text(label, 13.5, false, Skin.Ink); t.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(t); StackPanel p = Skin.Stack(false); p.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(p); List<RadioButton> l = new List<RadioButton>();
            foreach (int x in mins) { int m = x; string n = m == 0 ? "Off" : m < 60 ? m + " min" : m / 60 + " h"; RadioButton b = Skin.Radio(n, "Choice", "every " + label, delegate { set(m); App.Touch(); }); b.Margin = new Thickness(5, 0, 0, 0); b.Padding = new Thickness(11, 5, 11, 6); System.Windows.Automation.AutomationProperties.SetName(b, label + ": " + n); l.Add(b); p.Children.Add(b); }
            sync.Add(delegate { int now = get(); for (int i = 0; i < mins.Length; i++) l[i].IsChecked = mins[i] == now; }); return g;
        }
        void Habit(Panel p, string title, string hint, Func<bool> get, Action<bool> set) { CheckBox c = Skin.Switch(title, hint, get(), delegate(bool on) { set(on); App.Touch(); }); c.Margin = new Thickness(14, 9, 14, 9); p.Children.Add(c); sync.Add(delegate { c.IsChecked = get(); }); }

        public override void Refresh()
        {
            Settings g = Settings.Now; Species s = g.Species; foreach (KeyValuePair<string, RadioButton> f in friends) { f.Value.IsChecked = f.Key == g.Friend; f.Value.IsEnabled = f.Key != g.Pet; } foreach (PetView v in faces) if (v.Wear != g.WearOf(v.S)) { v.Wear = g.WearOf(v.S); v.InvalidateVisual(); }
            foreach (KeyValuePair<string, RadioButton> t in toys) t.Value.IsChecked = t.Key == g.Toy; own.Kind = s.Toy; toyOut.IsChecked = g.ToyOut; foreach (KeyValuePair<int, RadioButton> m in minutes) m.Value.IsChecked = m.Key == g.Focus; if (!note.IsKeyboardFocused) note.Text = g.Note; foreach (Action a in sync) a(); Focus();
        }
        new void Focus()
        {
            Peek p = App.Live == null ? new Peek() : App.Live.Now; running = p.FocusStage != 0; string n = Settings.Now.NameOf(Settings.Now.Species), t = !running ? n + " keeps you company and tells you when to take a break." : p.FocusStage == 1 ? n + " is keeping quiet. You can do it!" : "Break time! Stand up, look outside, have a snack."; if (about.Text != t) about.Text = t;
            foreach (RadioButton b in minutes.Values) b.Visibility = running ? Visibility.Collapsed : Visibility.Visible; string l = running ? App.Clock(p.FocusLeft) : ""; if (left.Text != l) left.Text = l; string c = running ? "Stop" : "Start"; if ((string)focus.Content != c) focus.Content = c;
        }
        double again; public override void Tick(double now, double dt) { if ((again -= dt) < 0) { again = 0.25; Focus(); } }
    }

    /// <summary>How the pet and the pointer share the screen, size, shortcuts and starting with Windows.</summary>
    sealed class SettingsPage : Page
    {
        readonly RadioButton[] modes = new RadioButton[3]; readonly List<PetView> actors = new List<PetView>(); readonly Slider size, nap; readonly TextBlock sizeText, napText; readonly List<Action> sync = new List<Action>(); readonly CheckBox auto; readonly StackPanel keys; bool syncing; readonly HomeView home = new HomeView(); readonly PetView napper; readonly Border corner;

        public SettingsPage()
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(1) }); ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(1) }); RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); RowDefinitions.Add(new RowDefinition { Height = Skin.Star(1) }); Settings g = Settings.Now;
            UniformGrid m = new UniformGrid(); m.Columns = 3; m.Margin = new Thickness(-4, 10, -4, 0); string[] names = { "Is the pointer", "Next to the pointer", "Walks after you" }, tips = { "The front paw is the tip.", "You keep your arrow.", "It trots along by itself." };
            for (int i = 0; i < 3; i++)
            {
                Mode k = (Mode)i; Canvas c = new Canvas(); c.Width = 128; c.Height = 96; PetView v = new PetView(g.Species, 100, 90, i == 0 ? 0.86 : i == 1 ? 0.52 : 0.66); v.FootY = 0.9; actors.Add(v); Canvas.SetLeft(v, i == 0 ? 14 : i == 1 ? 26 : -2); Canvas.SetTop(v, i == 0 ? 5 : i == 1 ? 6 : 6); c.Children.Add(v);
                if (i > 0) { System.Windows.Shapes.Path a = new System.Windows.Shapes.Path(); a.Data = Shapes.Path("M0,0 L0,17 L4.1,13.3 L6.7,19.4 L9.2,18.3 L6.6,12.3 L12,12 Z"); a.Fill = Brushes.White; a.Stroke = Skin.Ink; a.StrokeThickness = 1.2; a.StrokeLineJoin = PenLineJoin.Round; Canvas.SetLeft(a, i == 1 ? 40 : 98); Canvas.SetTop(a, i == 1 ? 26 : 30); c.Children.Add(a); }
                TextBlock t = Skin.Text(names[i], 13, true, Skin.Ink), d = Skin.Text(tips[i], 12, false, Skin.Soft); t.TextAlignment = d.TextAlignment = TextAlignment.Center; modes[i] = Skin.Radio(Skin.With(Skin.Stack(true, c, t, Skin.With(d, 0, 1, 0, 0)), 4, 2, 4, 9), "Swatch", "mode", delegate { Settings.Now.Mode = k; App.Touch(); }); modes[i].Margin = new Thickness(4); System.Windows.Automation.AutomationProperties.SetName(modes[i], names[i]); m.Children.Add(modes[i]);
            }
            sizeText = Skin.Text("", 13.5, false, Skin.Soft); size = Bar(Settings.MinSize, Settings.MaxSize, "Size", delegate(double v) { Settings.Now.Size = v; }); napText = Skin.Text("", 13.5, false, Skin.Soft); nap = Bar(10, 300, "Falls asleep after", delegate(double v) { Settings.Now.Nap = v; });
            Border look = Skin.Box(ExtrasPage.Head("Your pet"), m, Line("Size", sizeText), size, Line("Falls asleep after", napText), nap); look.Margin = new Thickness(0, 0, 7, 0); look.VerticalAlignment = VerticalAlignment.Top;
            Border off = Skin.Box(ExtrasPage.Head("Private by design"), Skin.With(Skin.Text("Pet Cursor works without the internet. It never records what you type, what is on your screen or where you click. All it keeps is a small file with these settings.", 13, false, Skin.Ink), 0, 5, 0, 0)); off.Margin = new Thickness(0, 14, 7, 0); Skin.Cell(this, Skin.Stack(true, look, off), 0, 0);

            auto = Skin.Switch("Start with Windows", "Your pet is there as soon as you sign in.", false, delegate(bool on) { try { App.AutoStart = on; } catch (Exception e) { Log.Write(e); } Refresh(); });
            CheckBox full = Skin.Switch("Hide in full-screen apps", "Films, games and presentations stay pet-free.", g.HideFull, delegate(bool on) { Settings.Now.HideFull = on; App.Touch(); }), hot = Skin.Switch("Keyboard shortcuts", null, g.Keys, delegate(bool on) { Settings.Now.Keys = on; App.Touch(); if (App.Live != null) App.Live.Do(App.Live.Keys); }); sync.Add(delegate { full.IsChecked = Settings.Now.HideFull; hot.IsChecked = Settings.Now.Keys; });
            keys = Skin.Shortcuts(); keys.Margin = new Thickness(0, 8, 0, 0); Border general = Skin.Box(ExtrasPage.Head("General"), Skin.With(auto, 0, 10, 0, 0), Skin.With(full, 0, 16, 0, 0), Skin.With(hot, 0, 16, 0, 0), keys); general.Margin = new Thickness(7, 0, 0, 0);
            Button reset = Skin.Button("Reset everything", "Pill", delegate { if (MessageBox.Show(Window.GetWindow(this), "Go back to how everything was in the beginning? Names, outfits and reminders are forgotten.", "Pet Cursor", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return; Settings n = new Settings(); n.Seen = Settings.Now.Seen; Settings.Now = n; App.Touch(); if (App.Live != null) App.Live.Do(App.Live.Keys); }), quit = Skin.Button("Quit Pet Cursor", "Pill", App.Quit);
            Border bye = Skin.Box(ExtrasPage.Head("Good to know"), Skin.With(Skin.Text("Closing this window does not send your pet away. It lives next to the clock: click its face to open this window, right-click it for a quick menu.", 13, false, Skin.Ink), 0, 5, 0, 12), Skin.Stack(false, quit, Skin.With(reset, 8, 0, 0, 0))); bye.Margin = new Thickness(7, 14, 0, 0); StackPanel r = Skin.Stack(true, general, bye); Skin.Cell(this, r, 0, 1);

            // your pet, asleep at home until you come near
            Grid nest = new Grid(); nest.Children.Add(home); napper = new PetView(g.Species, 300, 150, 1.02); napper.FootY = 0.62; napper.Act = Clips.Sleep; napper.HorizontalAlignment = HorizontalAlignment.Left; napper.Margin = new Thickness(112, 0, 0, 0); napper.Ended = delegate { napper.Act = corner.IsMouseOver ? Clips.Idle : Clips.Sleep; }; nest.Children.Add(napper); corner = new Border(); corner.Background = Brushes.Transparent; corner.Margin = new Thickness(0, 14, 0, 0); corner.Child = nest; corner.MouseEnter += delegate { napper.Play(Clips.WakeUp, true); }; corner.MouseLeave += delegate { napper.Play(Clips.LieDown, true); }; Skin.Cell(this, corner, 1, 0); Grid.SetColumnSpan(corner, 2);
        }
        Slider Bar(double lo, double hi, string name, Action<double> set) { Slider s = new Slider(); s.Minimum = lo; s.Maximum = hi; s.Margin = new Thickness(-8, 0, -8, 0); System.Windows.Automation.AutomationProperties.SetName(s, name); s.ValueChanged += delegate { if (syncing) return; set(s.Value); App.Touch(); }; return s; }
        static Grid Line(string label, TextBlock value) { Grid g = new Grid(); g.Margin = new Thickness(0, 16, 0, 2); g.Children.Add(Skin.Text(label, 13.5, false, Skin.Ink)); value.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(value); return g; }
        public override void Refresh()
        {
            Settings g = Settings.Now; home.Set(g.Species); napper.Wear = g.WearOf(g.Species); if (napper.S != g.Species) napper.Set(g.Species, Clips.Sleep, 0); syncing = true; size.Value = g.Size; nap.Value = g.Nap; syncing = false; sizeText.Text = Math.Round(g.Size / 76 * 100) + "%"; napText.Text = g.Nap < 60 ? Math.Round(g.Nap) + " seconds" : (g.Nap / 60).ToString("0.#") + (g.Nap < 63 ? " minute" : " minutes"); modes[(int)g.Mode].IsChecked = true; foreach (Action a in sync) a(); auto.IsChecked = App.AutoStart; keys.Opacity = g.Keys ? 1 : 0.4;
            for (int i = 0; i < 3; i++) { actors[i].Wear = g.WearOf(g.Species); actors[i].Set(g.Species, i == 2 ? Clips.Walk : Clips.Idle, 0); if (i == 2) actors[i].Heading = 20 * U.Rad; else if (i == 1) actors[i].Heading = 60 * U.Rad; }
        }
        public override void Tick(double now, double dt) { for (int i = 0; i < 3; i++) if (modes[i].IsMouseOver || modes[i].IsChecked == true) actors[i].Step(dt); home.Step(dt); napper.Step(dt); }
    }
}
