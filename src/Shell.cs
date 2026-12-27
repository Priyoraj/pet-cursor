using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace PetCursor
{
    /// <summary>What all our windows share: a frame in the colour of the pet, a rounded card, their own title bar and a clock that only runs while you can see them.</summary>
    abstract class PetWindow : Window
    {
        readonly double w, h; readonly DispatcherTimer timer; readonly Stopwatch watch = Stopwatch.StartNew(); double last; protected event Action<double> Moving; protected double Now { get { return last; } } protected bool Awake { get { return timer.IsEnabled; } }

        protected PetWindow(string title, double width, double height)
        {
            w = width; h = height; Title = title; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen; SetResourceReference(BackgroundProperty, "Frame"); Foreground = Skin.Ink; FontFamily = Skin.Font; FontSize = 13.5; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            WindowChrome c = new WindowChrome(); c.CaptionHeight = 62; c.GlassFrameThickness = new Thickness(0, 0, 0, 1); c.ResizeBorderThickness = new Thickness(0); c.CornerRadius = new CornerRadius(0); c.UseAeroCaptionButtons = false; WindowChrome.SetWindowChrome(this, c);
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) if (s != null) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            timer = new DispatcherTimer(DispatcherPriority.Render); timer.Interval = TimeSpan.FromMilliseconds(40); timer.Tick += delegate { double now = watch.Elapsed.TotalSeconds, dt = Math.Min(0.1, now - last); last = now; if (Moving != null) Moving(dt); }; IsVisibleChanged += delegate { Look(); }; StateChanged += delegate { Look(); }; Closed += delegate { if (timer.IsEnabled) { timer.Stop(); Seen(false); } };
        }
        void Look() { bool on = IsVisible && WindowState != WindowState.Minimized; if (on == timer.IsEnabled) return; last = watch.Elapsed.TotalSeconds; if (on) { Seen(true); timer.Start(); } else { timer.Stop(); Seen(false); } }
        /// <summary>Called when the window becomes visible, and when nobody can see it any more.</summary>
        protected virtual void Seen(bool yes) { }

        /// <summary>The logo, whatever goes in the middle, minimise and close; and the contents below.</summary>
        protected void Fill(FrameworkElement body, FrameworkElement middle, params FrameworkElement[] before)
        {
            Grid head = new Grid(); head.Height = 56; head.ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(1) }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); head.ColumnDefinitions.Add(new ColumnDefinition { Width = Skin.Star(1) });
            TextBlock title = Skin.Text(Title, 17, true, Skin.Ink); title.TextWrapping = TextWrapping.NoWrap; title.VerticalAlignment = VerticalAlignment.Center; StackPanel logo = Skin.Stack(false, new LogoView(38), Skin.With(title, 7, 0, 0, 2)); logo.VerticalAlignment = VerticalAlignment.Center; Skin.Cell(head, logo, 0, 0); if (middle != null) { WindowChrome.SetIsHitTestVisibleInChrome(middle, true); Skin.Cell(head, middle, 0, 1); }
            StackPanel right = Skin.Stack(false, before); Button min = Skin.Round(0xE921, "Minimise", 32, delegate { WindowState = WindowState.Minimized; }), close = Skin.Round(0xE8BB, before.Length > 0 ? "Close the window (your pet stays)" : "Close", 32, Close); right.Children.Add(Skin.With(min, 18, 0, 0, 0)); right.Children.Add(Skin.With(close, 7, 0, 0, 0)); right.HorizontalAlignment = HorizontalAlignment.Right; right.VerticalAlignment = VerticalAlignment.Center; WindowChrome.SetIsHitTestVisibleInChrome(right, true); Skin.Cell(head, right, 0, 2);
            DockPanel all = new DockPanel(); all.Margin = new Thickness(22, 5, 22, 18); DockPanel.SetDock(head, Dock.Top); all.Children.Add(head); all.Children.Add(Skin.With(body, 0, 10, 0, 0)); Border card = new Border(); card.SetResourceReference(Border.BackgroundProperty, "Card"); card.CornerRadius = new CornerRadius(20); card.Margin = new Thickness(9); card.Child = all; card.Width = w - 18; card.Height = h - 18;
            Rect work = SystemParameters.WorkArea; double f = Math.Min(1, Math.Min(work.Width / (w + 8), work.Height / (h + 8))); if (f < 1) card.LayoutTransform = new ScaleTransform(f, f); Content = card; Width = w * f; Height = h * f;
        }
    }

    /// <summary>The control window: a header with tabs, and one page at a time below it.</summary>
    sealed class Shell : PetWindow
    {
        static readonly string[] names = { "Pets", "Playground", "Sprite sheet", "Mechanism", "Extras", "Settings" };
        readonly Page[] pages = new Page[names.Length]; readonly RadioButton[] tabs = new RadioButton[names.Length]; readonly Grid host = new Grid(); readonly CheckBox power; int at = -1; static int page;
        public Page Current { get { return at < 0 ? null : pages[at]; } }

        public Shell() : base("Pet Cursor", 1020, 752)
        {
            StackPanel row = Skin.Stack(false); for (int i = 0; i < names.Length; i++) { int n = i; tabs[i] = Skin.Radio(names[i], "Tab", "tabs", delegate { Go(n); }); row.Children.Add(tabs[i]); }
            Border track = new Border(); track.SetResourceReference(Border.BackgroundProperty, "Track"); track.CornerRadius = new CornerRadius(20); track.Padding = new Thickness(4); track.VerticalAlignment = VerticalAlignment.Center; track.Child = row;
            power = Skin.Switch("Pet on", null, true, delegate(bool on) { if (Settings.Now.On != on) App.Toggle(); }); power.VerticalAlignment = VerticalAlignment.Center; Fill(host, track, power);
            Moving += delegate(double dt) { if (Current != null) Current.Tick(Now, dt); }; Action changed = delegate { power.IsChecked = Settings.Now.On; if (Current != null && IsVisible) Current.Refresh(); }; App.Changed += changed; Closed += delegate { App.Changed -= changed; }; Go(page);
        }
        /// <summary>Nothing in here moves, or costs anything, while you cannot see it.</summary>
        protected override void Seen(bool yes) { if (Current == null) return; if (yes) { power.IsChecked = Settings.Now.On; Current.Refresh(); Current.Enter(); } else Current.Leave(); }

        public void Go(int n)
        {
            if (n == at) return; if (Current != null) Current.Leave(); at = page = n; tabs[n].IsChecked = true;
            if (pages[n] == null) pages[n] = n == 0 ? new PetsPage() : n == 1 ? new PlayPage() : n == 2 ? new SheetPage() : n == 3 ? new MechPage() : n == 4 ? (Page)new ExtrasPage() : new SettingsPage();
            host.Children.Clear(); host.Children.Add(pages[n]); pages[n].Refresh(); if (Awake) pages[n].Enter();
        }
    }
}
