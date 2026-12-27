using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PetCursor
{
    /// <summary>Your pet at home, with its personality card and wardrobe, and all the others waiting below.</summary>
    sealed class PetsPage : Page
    {
        sealed class Card { public Species S; public PetView View; public RadioButton Button; public TextBlock Name; public bool Hot; }

        /// <summary>A score from 0 to 5, in paw prints.</summary>
        sealed class Score : FrameworkElement
        {
            int n; public int N { set { n = value; InvalidateVisual(); } } public Score() { Width = 82; Height = 16; IsHitTestVisible = false; }
            protected override void OnRender(DrawingContext dc) { SolidColorBrush a = Skin.AccentBrush as SolidColorBrush; for (int i = 0; i < 5; i++) { dc.PushTransform(new MatrixTransform(1.12, 0, 0, 1.12, 8 + i * 16.4, 8.6)); Toys.Pads(dc, i < n ? Species.Mix(a.Color, Species.Hex("#17161A"), 0.14) : Species.Hex("#E0E0DA")); dc.Pop(); } }
        }

        readonly List<Card> cards = new List<Card>(); readonly List<RadioButton> wearButtons = new List<RadioButton>(); readonly List<PetView> wearViews = new List<PetView>(); readonly HomeView home = new HomeView(); readonly Score[] scores = new Score[4];
        readonly PetView big; readonly TextBox name; readonly TextBlock kind, loves, hates, toyName, trickName; readonly ToyView toy; readonly CheckBox toyOut; readonly Random dice = new Random(); Card lively; double nextLively = 2, nextTrick = 5;

        public PetsPage()
        {
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(356) }); RowDefinitions.Add(new RowDefinition { Height = Skin.Star(1) }); Species s0 = Settings.Now.Species;

            // at home
            home.AirTo = 552; Grid hero = new Grid(); hero.Children.Add(home); big = new PetView(s0, 360, 296, 1.86).Turnable(); big.FootY = 0.905; big.Act = Clips.Idle; big.HorizontalAlignment = HorizontalAlignment.Left; big.VerticalAlignment = VerticalAlignment.Top; big.Margin = new Thickness(86, 6, 0, 0); System.Windows.Automation.AutomationProperties.SetName(big, "Your pet. Drag to turn it"); big.Ended = delegate { big.Act = Clips.Idle; }; hero.Children.Add(big);
            StackPanel rail = Skin.Stack(false); for (int i = 0; i < Wardrobe.Names.Length; i++)
            {
                Wear w = (Wear)i; PetView v = new PetView(s0, 36, 36, 0.58); v.Face = true; v.FootY = 0.62; v.Wear = w; RadioButton b = Skin.Radio(v, "Swatch", "wear", delegate { Settings.Now.Dress(Settings.Now.Species, w); App.Touch(); big.Play(Clips.Wave, true); }); b.Margin = new Thickness(1.5, 0, 1.5, 0); b.Width = b.Height = 41; Skin.Name(b, i == 0 ? "Nothing" : Wardrobe.Names[i]); rail.Children.Add(b); wearButtons.Add(b); wearViews.Add(v);
            }
            Border shelf = new Border(); shelf.Background = Ink.Solid(Color.FromArgb(236, 255, 255, 255)); shelf.CornerRadius = new CornerRadius(17); shelf.Padding = new Thickness(4.5, 5, 4.5, 5); shelf.HorizontalAlignment = HorizontalAlignment.Left; shelf.VerticalAlignment = VerticalAlignment.Bottom; shelf.Margin = new Thickness(42, 0, 0, 8); shelf.Child = rail; hero.Children.Add(shelf);

            // who it is
            name = new TextBox(); name.FontSize = 25; name.FontWeight = FontWeights.SemiBold; name.FontFamily = Skin.Head; name.Background = Brushes.Transparent; name.Padding = new Thickness(6, 0, 6, 1); name.MaxLength = 18; Skin.Name(name, "Click to give it another name"); name.GotKeyboardFocus += delegate { ToolTipService.SetIsEnabled(name, false); }; name.LostKeyboardFocus += delegate { ToolTipService.SetIsEnabled(name, true); Rename(); }; name.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter) { Rename(); Keyboard.ClearFocus(); } };
            TextBlock pen = Skin.Icon(0xE70F, 14); pen.Foreground = Skin.Soft; pen.Margin = new Thickness(1, 5, 0, 0); pen.IsHitTestVisible = false; StackPanel title = Skin.Stack(false, name, pen); title.Margin = new Thickness(-14, -3, 0, 0);
            kind = Skin.Text("", 13.5, false, Skin.Soft); loves = Skin.Text("", 13.5, true, Skin.Ink); hates = Skin.Text("", 13.5, true, Skin.Ink); UniformGrid taste = new UniformGrid(); taste.Columns = 2; taste.Margin = new Thickness(0, 14, 0, 0); taste.Children.Add(Skin.Stack(true, Skin.Text("Loves", 12.5, false, Skin.Soft), loves)); taste.Children.Add(Skin.Stack(true, Skin.Text("Can't stand", 12.5, false, Skin.Soft), hates));
            UniformGrid marks = new UniformGrid(); marks.Columns = 2; marks.Margin = new Thickness(0, 14, 0, 0); string[] names = { "Energy", "Appetite", "Cuddles", "Mischief" }; for (int i = 0; i < 4; i++) { scores[i] = new Score(); TextBlock t = Skin.Text(names[i], 13, false, Skin.Ink); t.Width = 62; StackPanel p = Skin.Stack(false, t, scores[i]); p.Margin = new Thickness(0, 3, 0, 3); marks.Children.Add(p); }
            toy = new ToyView(s0.Toy, 42, 1.42); toyName = Skin.Text("", 13.5, true, Skin.Ink); toyOut = Skin.Switch("Put it on the desktop", null, false, App.ToyOut); toyOut.Content = Skin.Stack(true, Skin.Text("Favourite toy", 12.5, false, Skin.Soft), toyName); Skin.Name(toyOut, "Put the toy on your desktop"); DockPanel row = new DockPanel(); row.Margin = new Thickness(-4, 15, 0, 0); row.Children.Add(toy); row.Children.Add(Skin.With(toyOut, 9, 0, 0, 0));
            trickName = Skin.Text("", 13.5, true, Skin.Ink); trickName.TextWrapping = TextWrapping.NoWrap; Button trick = Skin.Button(trickName, "Main", delegate { big.Play(Clips.Trick, true); nextTrick = 12; App.Perform(Clips.Trick); });
            DockPanel inside = new DockPanel(); DockPanel.SetDock(trick, Dock.Bottom); inside.Children.Add(trick); StackPanel facts = Skin.Stack(true, title, kind, taste, marks, row); inside.Children.Add(facts); Border about = new Border(); about.Background = Ink.Solid(Color.FromArgb(244, 255, 255, 255)); about.CornerRadius = new CornerRadius(18); about.Padding = new Thickness(20, 14, 20, 16); about.Width = 398; about.HorizontalAlignment = HorizontalAlignment.Right; about.Margin = new Thickness(0, 14, 14, 14); about.Child = inside; hero.Children.Add(about); Skin.Cell(this, hero, 0, 0);

            // all the others
            UniformGrid grid = new UniformGrid(); grid.Columns = 8; grid.Rows = 2; grid.Margin = new Thickness(-4, 10, -4, -4); Skin.Cell(this, grid, 1, 0);
            foreach (Species x in Species.All)
            {
                Card c = new Card(); c.S = x; c.View = new PetView(x, 108, 92, 0.79); c.View.FootY = 0.89; c.View.Playing = false; c.Name = Skin.Text(x.Name, 13, true, Skin.Ink); c.Name.TextAlignment = TextAlignment.Center; c.Name.TextWrapping = TextWrapping.NoWrap; c.Name.TextTrimming = TextTrimming.CharacterEllipsis; c.Name.Margin = new Thickness(4, 0, 4, 3);
                c.Button = Skin.Radio(Skin.Stack(true, c.View, c.Name), "Swatch", "pet", delegate { App.Pick(c.S); }); c.Button.Margin = new Thickness(4); System.Windows.Automation.AutomationProperties.SetName(c.Button, x.Name + ", " + x.Kind); grid.Children.Add(c.Button); cards.Add(c);
            }
            TextBlock mix = Skin.Icon(0xE8B1, 26); mix.Foreground = Skin.Soft; Button any = Skin.Button(Skin.Stack(true, mix, Skin.With(Skin.Text("Surprise me", 13, true, Skin.Ink), 0, 12, 0, 0)), "Pill", delegate { Species s; do s = Species.All[dice.Next(Species.All.Count)]; while (s.Id == Settings.Now.Pet); App.Pick(s); }); any.Margin = new Thickness(4); grid.Children.Add(any);
        }
        void Rename() { Settings g = Settings.Now; if (g.NameOf(g.Species) == name.Text.Trim()) return; g.Rename(g.Species, name.Text); App.Touch(); }

        Species shown; string worn;
        public override void Refresh()
        {
            Settings g = Settings.Now; Species s = g.Species; Wear w = g.WearOf(s); toyOut.IsChecked = g.ToyOut;
            foreach (Card c in cards) { c.Button.IsChecked = c.S == s; c.Name.Text = g.NameOf(c.S); if (c.View.Wear != g.WearOf(c.S)) { c.View.Wear = g.WearOf(c.S); c.View.InvalidateVisual(); } }
            if (!name.IsKeyboardFocused) name.Text = g.NameOf(s); big.Wear = w; string now = s.Id + w; if (now == worn) return; worn = now; wearButtons[(int)w].IsChecked = true;
            if (shown != s)
            {
                if (shown != null) home.BeginAnimation(OpacityProperty, new DoubleAnimation(0.3, 1, TimeSpan.FromSeconds(0.28))); shown = s; home.Set(s); big.Set(s, Clips.Idle, 0); big.Play(Clips.Wave, true); nextTrick = 9; Traits t = Traits.Of(s); kind.Text = s.Kind + ". " + s.Trait + "."; loves.Text = t.Loves; hates.Text = t.Hates; scores[0].N = t.Energy; scores[1].N = t.Appetite; scores[2].N = t.Cuddles; scores[3].N = t.Mischief;
                toy.Kind = s.Toy; toyName.Text = Toys.Name(s.Toy); trickName.Text = "Show me your " + s.TrickName.ToLowerInvariant(); foreach (PetView v in wearViews) v.Set(s, Clips.Idle, 0);
            }
        }
        public override void Tick(double now, double dt)
        {
            home.Step(dt); big.Step(dt); if ((nextTrick -= dt) < 0) { nextTrick = 11 + dice.NextDouble() * 6; if (big.Act == Clips.Idle) big.Play(Clips.Trick, true); }
            // now and then one of the others does something to catch your eye
            if ((nextLively -= dt) < 0) { nextLively = 2.4 + dice.NextDouble() * 2; lively = cards[dice.Next(cards.Count)]; }
            foreach (Card c in cards)
            {
                bool over = c.Button.IsMouseOver, hot = over || c == lively; PetView v = c.View;
                if (hot && !v.Playing) { v.Play(over ? Clips.Trick : Clips.Idle, true); v.Ended = delegate { v.Act = Clips.Idle; v.Playing = false; }; if (c == lively) lively = null; }
                else if (over && !c.Hot && v.Act != Clips.Trick) v.Play(Clips.Trick, true);
                c.Hot = over; if (v.Playing) v.Step(dt); else if (v.T != 0) { v.T = 0; v.InvalidateVisual(); }
            }
        }
    }
}
