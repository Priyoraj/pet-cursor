using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>Colours, control styles and small builders for the control window. The whole window takes on the colour of the pet.</summary>
    static class Skin
    {
        static Brush B(string c) { SolidColorBrush b = new SolidColorBrush(Species.Hex(c)); b.Freeze(); return b; }
        public static readonly Brush Panel = B("#C8FFFFFF"), Pill = B("#FFFFFF"), Ink = B("#17161A"), Soft = B("#5F605B"), Rule = B("#D9D9D3");
        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI"), Head = new FontFamily("Segoe UI Variable Display, Segoe UI"), Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <SolidColorBrush x:Key='Accent' Color='#E3B73C'/>
  <Style x:Key='Focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Rectangle Stroke='#17161A' StrokeThickness='2' RadiusX='18' RadiusY='18' Margin='-3' SnapsToDevicePixels='True'/></ControlTemplate></Setter.Value></Setter></Style>

  <Style x:Key='Pill' TargetType='ButtonBase'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='Background' Value='#10000000'/><Setter Property='Foreground' Value='#17161A'/><Setter Property='FontSize' Value='13.5'/><Setter Property='Padding' Value='15,7,15,8'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ButtonBase'>
      <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='17' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#1E000000'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#30000000'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.42'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Main' TargetType='ButtonBase' BasedOn='{StaticResource Pill}'>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ButtonBase'>
      <Border x:Name='b' Background='{DynamicResource Accent}' CornerRadius='17' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.86'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.7'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Choice' TargetType='ToggleButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='Background' Value='#10000000'/><Setter Property='Foreground' Value='#17161A'/><Setter Property='FontSize' Value='13.5'/><Setter Property='Padding' Value='15,7,15,8'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToggleButton'>
      <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='17' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#1E000000'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#30000000'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Accent}'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.42'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Tab' TargetType='ToggleButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#4E4F4B'/><Setter Property='FontSize' Value='13.5'/><Setter Property='Padding' Value='14,6,14,7'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToggleButton'>
      <Border x:Name='b' Background='Transparent' CornerRadius='16' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#70FFFFFF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#FFFFFF'/><Setter Property='Foreground' Value='#17161A'/><Setter Property='FontWeight' Value='SemiBold'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Bare' TargetType='ButtonBase'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/><Setter Property='Foreground' Value='#17161A'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ButtonBase'>
      <Border x:Name='b' Background='Transparent' CornerRadius='16'><ContentPresenter HorizontalAlignment='Stretch' VerticalAlignment='Stretch' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#0F000000'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Swatch' TargetType='ToggleButton'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToggleButton'>
      <Border x:Name='b' Background='#0C000000' CornerRadius='14' BorderThickness='2.5' BorderBrush='Transparent'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='False'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#1A000000'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/><Setter TargetName='b' Property='Background' Value='#FFFFFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='Switch' TargetType='CheckBox'>
    <Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/><Setter Property='HorizontalContentAlignment' Value='Stretch'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Grid Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
        <ContentPresenter VerticalAlignment='Center' RecognizesAccessKey='False'/>
        <Border x:Name='t' Grid.Column='1' Width='44' Height='26' CornerRadius='13' Background='#38000000' VerticalAlignment='Center' Margin='16,0,0,0'><Ellipse Width='20' Height='20' Fill='White' HorizontalAlignment='Left' Margin='3,0,0,0'><Ellipse.RenderTransform><TranslateTransform x:Name='x'/></Ellipse.RenderTransform></Ellipse></Border>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='t' Property='Background' Value='{DynamicResource Accent}'/>
          <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='x' Storyboard.TargetProperty='X' To='18' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
          <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='x' Storyboard.TargetProperty='X' To='0' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style x:Key='Fill' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='5' CornerRadius='2.5' Background='{DynamicResource Accent}' VerticalAlignment='Center' Margin='9,0,-9,0'/></Grid></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='Rest' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='Slider'>
    <Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='Cursor' Value='Hand'/><Setter Property='FocusVisualStyle' Value='{StaticResource Focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
      <Grid Background='Transparent' Height='26'><Border Height='5' CornerRadius='2.5' Background='#26000000' VerticalAlignment='Center' Margin='9,0'/>
        <Track x:Name='PART_Track'><Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Style='{StaticResource Fill}'/></Track.DecreaseRepeatButton><Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource Rest}'/></Track.IncreaseRepeatButton>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Grid><Ellipse Width='20' Height='20' Fill='White'/><Ellipse Width='14' Height='14' Fill='#17161A'/></Grid></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid>
    </ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style TargetType='TextBox'>
    <Setter Property='Background' Value='#0F000000'/><Setter Property='Foreground' Value='#17161A'/><Setter Property='CaretBrush' Value='#17161A'/><Setter Property='SelectionBrush' Value='{DynamicResource Accent}'/><Setter Property='Padding' Value='10,6,10,7'/><Setter Property='FontSize' Value='13.5'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='11' BorderThickness='2' BorderBrush='Transparent' Padding='{TemplateBinding Padding}'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center' Margin='-2,0'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#22000000'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style x:Key='Paper' TargetType='TextBox'>
    <Setter Property='Foreground' Value='#17161A'/><Setter Property='CaretBrush' Value='#17161A'/><Setter Property='SelectionBrush' Value='{DynamicResource Accent}'/><Setter Property='Padding' Value='14,10,8,12'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border Background='White' CornerRadius='0,0,11,11' Padding='0,4,5,5'><ScrollViewer x:Name='PART_ContentHost' Padding='{TemplateBinding Padding}'/></Border></ControlTemplate></Setter.Value></Setter>
  </Style>

  <Style TargetType='ScrollBar'><Setter Property='Width' Value='9'/><Setter Property='MinWidth' Value='0'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Grid Background='Transparent'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#30000000' Margin='3,2,0,2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='ToolTip'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='#26252C' CornerRadius='8' Padding='10,5,10,6'><ContentPresenter TextElement.Foreground='White' TextElement.FontSize='12.5'/></Border></ControlTemplate></Setter.Value></Setter></Style>

  <Style TargetType='ContextMenu'><Setter Property='FontSize' Value='13'/><Setter Property='UseLayoutRounding' Value='True'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'>
      <Grid Margin='14' MinWidth='190'><Border CornerRadius='11' Background='#FAFAF8'><Border.Effect><DropShadowEffect BlurRadius='18' ShadowDepth='4' Direction='270' Opacity='0.24'/></Border.Effect></Border><Border Padding='5' CornerRadius='11' Background='#FAFAF8' BorderBrush='#24000000' BorderThickness='1'><StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/></Border></Grid></ControlTemplate></Setter.Value></Setter></Style>
  <Style TargetType='MenuItem'><Setter Property='Cursor' Value='Hand'/><Setter Property='Foreground' Value='#17161A'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'>
      <Border x:Name='b' CornerRadius='6' Background='Transparent' Padding='11,5,9,6'><Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><ContentPresenter ContentSource='Header' VerticalAlignment='Center' RecognizesAccessKey='False'/><TextBlock x:Name='a' Grid.Column='1' Text='&#x203A;' FontSize='16' Visibility='Collapsed' Margin='18,-4,0,-2'/>
        <TextBlock x:Name='k' Grid.Column='1' Text='{TemplateBinding InputGestureText}' FontSize='12' Opacity='0.6' VerticalAlignment='Center' Margin='26,0,2,0'/>
        <Popup x:Name='PART_Popup' IsOpen='{Binding Path=IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}' Placement='Right' AllowsTransparency='True' Focusable='False' HorizontalOffset='-8' VerticalOffset='-20'>
          <Grid Margin='14' MinWidth='160'><Border CornerRadius='11' Background='#FAFAF8'><Border.Effect><DropShadowEffect BlurRadius='18' ShadowDepth='4' Direction='270' Opacity='0.24'/></Border.Effect></Border><Border Padding='5' CornerRadius='11' Background='#FAFAF8' BorderBrush='#24000000' BorderThickness='1'><StackPanel IsItemsHost='True'/></Border></Grid></Popup></Grid></Border>
      <ControlTemplate.Triggers><Trigger Property='InputGestureText' Value=''><Setter TargetName='k' Property='Visibility' Value='Collapsed'/></Trigger><Trigger Property='Role' Value='SubmenuHeader'><Setter TargetName='a' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='{DynamicResource Accent}'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Separator'><Rectangle Height='1' Fill='#E3E3DE' Margin='9,4'/></ControlTemplate></Setter.Value></Setter></Style>
</ResourceDictionary>";

        public static ResourceDictionary Load() { return (ResourceDictionary)XamlReader.Parse(Xaml.Trim()); }
        public static Style Style(string key) { return (Style)Application.Current.Resources[key]; }
        public static void Accent(Color c)
        {
            ResourceDictionary r = Application.Current.Resources; r["Accent"] = PetCursor.Ink.Solid(c); r["Frame"] = PetCursor.Ink.Solid(Species.Mix(c, Colors.White, 0.42)); r["Card"] = PetCursor.Ink.Solid(Species.Mix(c, Species.Hex("#F9F9F6"), 0.90)); r["Track"] = PetCursor.Ink.Solid(Species.Mix(c, Species.Hex("#F1F1EC"), 0.74));
        }
        public static Brush AccentBrush { get { return (Brush)Application.Current.Resources["Accent"]; } }

        // ------------------------------------------------------------------ builders

        public static TextBlock Text(string s, double size, bool bold, Brush c)
        {
            TextBlock t = new TextBlock(); t.Text = s; t.FontSize = size; t.FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal; t.Foreground = c; t.TextWrapping = TextWrapping.Wrap; if (size >= 17) t.FontFamily = Head; return t;
        }
        public static TextBlock Title(string s) { TextBlock t = Text(s, 21, true, Ink); t.TextWrapping = TextWrapping.NoWrap; return t; }
        public static Button Button(object content, string style, Action click) { Button b = new Button(); b.Style = Style(style); b.Content = content; b.Click += delegate { click(); }; return b; }
        public static RadioButton Radio(object content, string style, string group, Action pick) { RadioButton b = new RadioButton(); b.Style = Style(style); b.Content = content; b.GroupName = group; b.Click += delegate { pick(); }; return b; }
        /// <summary>The keyboard shortcuts, drawn as little keys.</summary>
        public static StackPanel Shortcuts() { return Stack(true, Keys("P", "Pet on or off"), Keys("N", "Next pet"), Keys("T", "Toy on or off")); }
        static StackPanel Keys(string key, string what)
        {
            StackPanel p = Stack(false); p.Margin = new Thickness(0, 5, 0, 0); foreach (string k in new string[] { "Ctrl", "Alt", key }) { Border b = new Border(); b.Background = Pill; b.CornerRadius = new CornerRadius(6); b.BorderBrush = Rule; b.BorderThickness = new Thickness(1, 1, 1, 2); b.Padding = new Thickness(8, 2, 8, 3); b.Margin = new Thickness(0, 0, 5, 0); b.Child = Text(k, 12, true, Ink); p.Children.Add(b); }
            TextBlock t = Text(what, 13, false, Soft); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(8, 0, 0, 1); p.Children.Add(t); return p;
        }
        /// <summary>A symbol from the Windows icon font.</summary>
        public static TextBlock Icon(int code, double size) { TextBlock t = new TextBlock(); t.Text = char.ConvertFromUtf32(code); t.FontFamily = Icons; t.FontSize = size; t.VerticalAlignment = VerticalAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
        public static Button Round(int icon, string tip, double size, Action click)
        {
            Button b = Button(Icon(icon, size * 0.36), "Pill", click); b.Width = b.Height = size; b.Padding = new Thickness(0); Name(b, tip); return b;
        }
        public static void Name(FrameworkElement e, string tip) { e.ToolTip = tip; AutomationProperties.SetName(e, tip); }
        public static StackPanel Stack(bool down, params UIElement[] items) { StackPanel p = new StackPanel(); p.Orientation = down ? Orientation.Vertical : Orientation.Horizontal; foreach (UIElement e in items) p.Children.Add(e); return p; }
        public static T With<T>(T e, double l, double t, double r, double b) where T : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }
        /// <summary>A rounded panel with a heading.</summary>
        public static Border Box(params UIElement[] items) { Border b = new Border(); b.Background = Panel; b.CornerRadius = new CornerRadius(18); b.Padding = new Thickness(20, 16, 20, 18); b.Child = Stack(true, items); return b; }
        public static CheckBox Switch(string title, string hint, bool on, Action<bool> set)
        {
            CheckBox c = new CheckBox(); c.Style = Style("Switch"); TextBlock a = Text(title, 13.5, false, Ink); StackPanel p = Stack(true, a); if (hint != null) p.Children.Add(With(Text(hint, 12, false, Soft), 0, 1, 0, 0)); c.Content = p; c.IsChecked = on; c.Click += delegate { set(c.IsChecked == true); }; AutomationProperties.SetName(c, title); return c;
        }
        public static ScrollViewer Scroll(UIElement content) { ScrollViewer s = new ScrollViewer(); s.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; s.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled; s.Content = content; s.Focusable = false; return s; }
        public static void Cell(Grid g, UIElement e, int row, int col) { Grid.SetRow(e, row); Grid.SetColumn(e, col); g.Children.Add(e); }
        public static GridLength Star(double n) { return new GridLength(n, GridUnitType.Star); }
    }

    /// <summary>One page of the control window. Only the page you look at is ticking.</summary>
    abstract class Page : Grid
    {
        public virtual void Enter() { }
        public virtual void Leave() { }
        /// <summary>The pet or a setting has changed.</summary>
        public virtual void Refresh() { }
        public virtual void Tick(double now, double dt) { }
    }
}
