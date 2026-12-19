using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Collections.Generic;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
namespace Neo
{
static class Ui
{
    public static Brush Back = Art.Ink("#0D1118"), Panel = Art.Ink("#161D27"), Tile = Art.Ink("#202937"),
                        Dim = Art.Ink("#A1AFBF"), White = Art.Ink("#F4F6FA"), Accent = Art.Ink("#73E4C4");
    public static TextBlock Label(string text, double size = 14, Brush color = null, bool bold = false)
    {
        return new TextBlock { Text = text,
                               Foreground = color ?? White,
                               FontSize = size,
                               FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                               VerticalAlignment = VerticalAlignment.Center,
                               TextTrimming = TextTrimming.CharacterEllipsis };
    }
    public static Border Box(UIElement child, Brush fill, int pad = 14, int radius = 14)
    {
        return new Border { Child = child, Background = fill, Padding = new Thickness(pad),
                            CornerRadius = new CornerRadius(radius) };
    }
    public static Button Btn(string text, Action go, bool lit = false)
    {
        var b = new Button { Content = Label(text, 13, lit ? Back : White, true),
                             Background = lit ? Accent : Tile,
                             Cursor = Cursors.Hand,
                             Padding = new Thickness(14, 9, 14, 9),
                             Margin = new Thickness(0, 2, 6, 2),
                             BorderThickness = new Thickness(0) };
        var t = new ControlTemplate(typeof(Button));
        var bd = new FrameworkElementFactory(typeof(Border));
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
        bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
        var c = new FrameworkElementFactory(typeof(ContentPresenter));
        c.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        bd.AppendChild(c);
        t.VisualTree = bd;
        b.Template = t;
        b.Click += (o, e) => go();
        b.MouseEnter += (o, e) => b.Opacity = .78;
        b.MouseLeave += (o, e) => b.Opacity = 1;
        return b;
    }
    public static TextBox Field(string value)
    {
        var field = new TextBox { Text = value,
                                  Background = Tile,
                                  Foreground = White,
                                  CaretBrush = White,
                                  FontSize = 14,
                                  BorderThickness = new Thickness(0),
                                  Padding = new Thickness(10, 8, 10, 8),
                                  MinWidth = 155,
                                  VerticalContentAlignment = VerticalAlignment.Center,
                                  Margin = new Thickness(0, 3, 6, 3) };
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));

        var view = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost");
        view.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(view);
        field.Template = new ControlTemplate(typeof(TextBox)) { VisualTree = border };
        return field;
    }
    public static DockPanel Row(UIElement left, UIElement right)
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        DockPanel.SetDock(right, Dock.Right);
        row.Children.Add(right);
        row.Children.Add(left);
        return row;
    }
    public static StackPanel Flow(params UIElement[] items)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var i in items)
            p.Children.Add(i);
        return p;
    }
    public static Window Float()
    {
        return new Window {
            WindowStyle = WindowStyle.None,   AllowsTransparency = true, Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,     ShowActivated = false
        };
    }
}
partial class Studio : Window
{
    public Library Lib;
    public Scene S
    {
        get {
            return Lib.Current;
        }
    }
    public Audio Sound = new Audio();
    public Feed Music = new Feed();
    StackPanel nav, body;
    ScrollViewer scroll;
    TextBlock status;
    public List<Art> previews = new List<Art>();
    string section = "Studio", category = "Visualizers";
    Layer edit;
    readonly System.Drawing.Icon logo =
        System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
    Forms.NotifyIcon tray;
    DispatcherTimer timer = new DispatcherTimer(), save = new DispatcherTimer();
    bool end = false;
    public bool Test;
    public bool OnScreen
    {
        get {
            return IsVisible && WindowState != WindowState.Minimized;
        }
    }
    public Studio(bool test)
    {
        Test = test;
        Lib = Library.Load();
        Title = "Bars Neo";
        Width = 1070;
        Height = 755;
        MinWidth = 790;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Ui.Back;
        Foreground = Ui.White;
        FontFamily = new FontFamily("Segoe UI");
        var layout = new DockPanel { Background = Ui.Back };
        Content = layout;
        var rail = new DockPanel { Width = 188, Background = Ui.Panel };
        DockPanel.SetDock(rail, Dock.Left);
        layout.Children.Add(rail);
        status = Ui.Label("Standby", 12, Ui.Dim);
        status.Margin = new Thickness(18, 18, 10, 20);
        DockPanel.SetDock(status, Dock.Bottom);
        rail.Children.Add(status);
        nav = new StackPanel { Margin = new Thickness(14, 27, 8, 0) };
        rail.Children.Add(nav);
        body = new StackPanel { Margin = new Thickness(26, 22, 24, 32) };
        scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Trim.Scroll(scroll);
        layout.Children.Add(scroll);
        save.Interval = TimeSpan.FromMilliseconds(420);
        save.Tick += (a, b) =>
        {
            save.Stop();
            Lib.Save();
        };
        Loaded += (o, e) =>
        {
            if (!test)
                Tray();
            ActivateScene();
            Sound.Run();
            timer.Tick += Tick;
            timer.Interval = TimeSpan.FromMilliseconds(33);
            timer.Start();
        };
        IsVisibleChanged += (o, e) =>
        {
            if (!IsVisible && !end)
            {
                body.Children.Clear();
                previews.Clear();
            }
            else if (IsLoaded && IsVisible)
                Page();
        };
        Closing += (o, e) =>
        {
            if (!end && !test)
            {
                e.Cancel = true;
                Hide();
            }
        };
    }
    void Tray()
    {
        tray = new Forms.NotifyIcon { Text = "Bars Neo", Icon = logo, Visible = true };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open studio", null, (o, e) => ShowStudio());
        menu.Items.Add("Toggle island", null,
                       (o, e) =>
                       {
                           S.Island = !S.Island;
                           Apply();
                           Page();
                       });
        menu.Items.Add("Exit Bars Neo", null, (o, e) => Quit());
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (o, e) => ShowStudio();
    }
    public void ShowStudio()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }
    public void Quit()
    {
        end = true;
        timer.Stop();
        save.Stop();
        Sound.Exit = true;
        if (tray != null)
            tray.Dispose();
        logo.Dispose();
        Lib.Save();
        Application.Current.Shutdown();
    }
    void Changed()
    {
        save.Stop();
        save.Start();
    }
    void ActivateScene()
    {
        edit = null;
        Ui.Accent = Art.Accent(S);
        Music.LoadLyrics(S);
        Music.Forecast(S.Weather);
        Apply();
        Page();
    }
    void Navigate(string name)
    {
        section = name;
        edit = null;
        scroll.ScrollToTop();
        Page();
    }
    void Page()
    {
        previews.Clear();
        body.Children.Clear();
        nav.Children.Clear();
        var mark = Ui.Label("Bars Neo", 23, Ui.White, true);
        var icon =
            new Image { Width = 34, Height = 34, Margin = new Thickness(0, 0, 10, 0),
                        Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            logo.Handle, Int32Rect.Empty,
                            System.Windows.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(40, 40)) };
        var brand = Ui.Flow(icon, mark);
        brand.Margin = new Thickness(6, 0, 0, 30);
        nav.Children.Add(brand);
        foreach (var item in new[] { "Studio", "Dynamic Island", "Profiles", "Settings" })
        {
            var button = Ui.Btn(item, () => Navigate(item), section == item);
            var iconName =
                new[] { "Studio", "Dynamic Island", "Profiles", "Settings" }.ToList().IndexOf(item);
            var symbol = Ui.Label(new[] { "\uECA5", "\uE7F4", "\uE77B", "\uE713" }[iconName], 16,
                                  section == item ? Ui.Back : Ui.Dim);
            symbol.FontFamily = new FontFamily("Segoe MDL2 Assets");
            symbol.Width = 29;
            var original = (TextBlock)button.Content;
            button.Content = null;
            var entry = Ui.Flow(symbol, original);
            entry.Width = 129;
            button.Content = entry;
            System.Windows.Automation.AutomationProperties.SetName(button, item);
            if (section != item)
                button.Background = Brushes.Transparent;
            button.Height = 42;
            button.Margin = new Thickness(0, 3, 7, 3);
            nav.Children.Add(button);
        }
        var profile = Ui.Label("PROFILE", 11, Ui.Dim, true);
        profile.Margin = new Thickness(10, 35, 0, 7);
        nav.Children.Add(profile);
        var name = Ui.Label(S.Label, 15, Ui.Accent, true);
        name.Margin = new Thickness(10, 0, 0, 0);
        nav.Children.Add(name);
        var head = Ui.Label(edit == null ? section : edit.Name, 29, Ui.White, true);
        body.Children.Add(Ui.Row(
            head, edit != null ? Ui.Btn("Back to studio", () => Navigate("Studio"))
                               : Ui.Btn(S.Layers.Count(l => l.On) + " on desktop", () =>
                                                                                     {
                                                                                         category = "Active";
                                                                                         Navigate("Studio");
                                                                                     })));
        if (edit != null)
        {
            Editor();
            return;
        }
        if (section == "Studio")
            Gallery();
        else if (section == "Profiles")
            Profiles();
        else if (section == "Settings")
            Settings();
        else
            IslandSettings();
    }
    public void Heading(string text)
    {
        var l = Ui.Label(text, 17, Ui.White, true);
        l.Margin = new Thickness(0, 20, 0, 8);
        body.Children.Add(l);
    }
    public void Hint(string text)
    {
        var label = Ui.Label(text, 13, Ui.Dim);
        label.TextWrapping = TextWrapping.Wrap;
        label.Margin = new Thickness(0, 7, 0, 10);
        body.Children.Add(label);
    }
    void Gallery()
    {
        var featured = S.Get("Aurora");
        var preview = new Art(S, featured, Sound, Music, true) { Height = 142 };
        previews.Add(preview);
        var hero = new Grid();
        hero.Children.Add(preview);
        var caption = Ui.Label("  AURORA    /    SAMPLE WHEN IDLE", 10, Ui.Accent, true);
        caption.VerticalAlignment = VerticalAlignment.Top;
        hero.Children.Add(caption);
        var pane =
            Ui.Box(hero, new LinearGradientBrush(Color.FromRgb(21, 46, 53), Color.FromRgb(25, 29, 46), 15));
        pane.Margin = new Thickness(0, 12, 6, 16);
        body.Children.Add(pane);
        var tabs = Ui.Flow();
        foreach (var group in new[] { "Visualizers", "Widgets", "Active" })
            tabs.Children.Add(Ui.Btn(group,
                                     () =>
                                     {
                                         category = group;
                                         Page();
                                     },
                                     category == group));
        var search = Ui.Field("");
        search.ToolTip = "Filter by name";
        search.Width = 160;
        body.Children.Add(Ui.Row(tabs, Ui.Flow(Ui.Label("Find   ", 13, Ui.Dim), search)));
        Hint("Select a card to customize it. Use its switch to show it on your desktop.");
        var cards = new UniformGrid { Columns = 3 };
        body.Children.Add(cards);
        cards.SizeChanged += (o, e) => cards.Columns = Math.Max(2, (int)(cards.ActualWidth / 228));
        Action fill = () =>
        {
            cards.Children.Clear();
            previews.RemoveAll(a => a != preview);
            var ids = category == "Visualizers" ? Art.Modes
                      : category == "Widgets"   ? Art.Info
                                                : S.Layers.Where(x => x.On).Select(x => x.Name).ToArray();
            foreach (string id in ids.Where(i => i.IndexOf(search.Text, StringComparison.OrdinalIgnoreCase) >=
                                                 0))
            {
                var l = S.Get(id);
                var art = new Art(S, l, Sound, Music, true) { Height = 115 };
                previews.Add(art);
                var stack = new StackPanel();
                stack.Children.Add(art);
                var button = Trim.Switch(id, l.On,
                                         () =>
                                         {
                                             l.On = !l.On;
                                             Apply();
                                             Page();
                                         });
                var row = Ui.Row(Ui.Label(id, 14, Ui.White, true), button);
                row.Margin = new Thickness(9, 0, 0, 1);
                stack.Children.Add(row);
                var tile = Ui.Box(stack, Ui.Panel, 7);
                tile.Margin = new Thickness(0, 0, 10, 10);
                tile.Cursor = Cursors.Hand;
                tile.MouseLeftButtonUp += (o, e) =>
                {
                    if (!button.IsMouseOver)
                    {
                        edit = l;
                        Page();
                        scroll.ScrollToTop();
                    }
                };
                tile.MouseEnter += (o, e) => tile.Background = Ui.Tile;
                tile.MouseLeave += (o, e) => tile.Background = Ui.Panel;
                cards.Children.Add(tile);
            }
            if (cards.Children.Count == 0)
                cards.Children.Add(
                    Ui.Label(category == "Active" ? "Add a widget to start." : "No matches", 14, Ui.Dim));
        };
        search.TextChanged += (o, e) => fill();
        fill();
    }
    void Range(string label, double value, double min, double max, Action<double> fn, string unit = "%")
    {
        var number = Ui.Label(value.ToString("0") + unit, 13, Ui.Accent, true);
        number.Width = 78;
        number.TextAlignment = TextAlignment.Right;
        var slider = new Rail(label) { Minimum = min,
                                       Maximum = max,
                                       Value = value,
                                       Width = 285,
                                       VerticalAlignment = VerticalAlignment.Center,
                                       IsMoveToPointEnabled = true,
                                       IsSnapToTickEnabled = true,
                                       TickFrequency = 1 };
        slider.ValueChanged += (o, e) =>
        {
            fn(slider.Value);
            number.Text = slider.Value.ToString("0") + unit;
            Changed();
            Reflow();
        };
        var row = Ui.Row(Ui.Label(label), Ui.Flow(slider, number));
        row.Height = 36;
        body.Children.Add(row);
    }
    void Toggle(string title, bool on, Action<bool> act)
    {
        var toggle = Trim.Switch(title, on,
                                 () =>
                                 {
                                     act(!on);
                                     Apply();
                                     Page();
                                 });
        var row = Ui.Row(Ui.Label(title), toggle);
        row.Margin = new Thickness(2, 5, 4, 5);
        body.Children.Add(
            new Border { Child = row, BorderBrush = Ui.Tile, BorderThickness = new Thickness(0, 0, 0, 1) });
    }
    void Pick(string label, string[] list, int current, Action<int> act)
    {
        var choices = new WrapPanel();
        for (int i = 0; i < list.Length; i++)
        {
            int n = i;
            choices.Children.Add(Ui.Btn(list[n],
                                        () =>
                                        {
                                            act(n);
                                            Apply();
                                            Page();
                                        },
                                        n == current));
        }
        Heading(label);
        body.Children.Add(choices);
    }
    void Field(string label, string value, Action<string> fn)
    {
        var box = Ui.Field(value);
        box.Width = 235;
        body.Children.Add(Ui.Row(Ui.Label(label), Ui.Flow(box, Ui.Btn("Save",
                                                                      () =>
                                                                      {
                                                                          fn(box.Text.Trim());
                                                                          Changed();
                                                                          Page();
                                                                      },
                                                                      true))));
    }
    void Editor()
    {
        var l = edit;
        var art = new Art(S, l, Sound, Music, true) { Height = 155 };
        previews.Add(art);
        body.Children.Add(Ui.Box(art, Ui.Panel));
        Toggle("Show on desktop", l.On, b => l.On = b);
        if (Art.Modes.Contains(l.Name))
        {
            Pick("Variation", new[] { "Classic", "Alternate", "Dense" }, l.Variant, v => l.Variant = v);
            if (!new[] { "Spectrum", "Mirror", "Tiles", "Wave", "Meters" }.Contains(l.Name))
                Range("Motion speed", l.Speed, 0, 200, v => l.Speed = v);
            Range("Sensitivity", l.Strength, 10, 220, v => l.Strength = v);
        }
        if (l.Name == "Clock")
            Pick("Clock format", new[] { "24 hour", "12 hour", "Seconds" }, l.Variant, v => l.Variant = v);
        if (l.Name == "Lyrics")
        {
            Pick("Typography", new[] { "Headline", "Kinetic", "Caption" }, l.Variant, v => l.Variant = v);
            Lyrics();
        }
        if (l.Name == "Weather")
            Weather();
        if (l.Name == "Notes")
            Field("Text", S.Note, v => S.Note = v);
        Heading("Placement");
        Range("Horizontal center", l.X, 0, 100, v => l.X = v);
        Range("Vertical center", l.Y, 0, 100, v => l.Y = v);
        Range("Size", l.Size, 25, 200, v => l.Size = v);
        Range("Opacity", l.Opacity, 10, 100, v => l.Opacity = v);
    }
    void Lyrics()
    {
        body.Children.Add(Ui.Btn("Import .lrc for current track",
                                 () =>
                                 {
                                     var d =
                                         new Microsoft.Win32.OpenFileDialog { Filter = "Timed lyrics|*.lrc" };
                                     if (d.ShowDialog() == true)
                                     {
                                         S.LyricFile = d.FileName;
                                         S.LyricTrack = Music.Track;
                                         Music.LoadLyrics(S);
                                         Changed();
                                         Page();
                                     }
                                 }));
        Hint(Music.Lines.Count + " timed lines  " + Music.LyricsError + "  " + S.LyricTrack);
        Range("Lyrics offset", S.Offset, -4000, 4000, v => S.Offset = v, " ms");
    }
    void Weather()
    {
        Hint("Optional weather from Open-Meteo. Saving coordinates sends them to Open-Meteo every 30 " +
             "minutes. Clear to disable.");
        Field("Latitude, longitude", S.Weather,
              v =>
              {
                  S.Weather = v;
                  Music.Forecast(v);
              });
    }
    void Profiles()
    {
        Hint("Each profile saves its own desktop layout, theme, island and lyric settings.");
        foreach (var scene in Lib.Scenes.ToArray())
        {
            body.Children.Add(Ui.Row(Ui.Label(scene.Label), Ui.Btn(scene == S ? "Current" : "Load",
                                                                   () =>
                                                                   {
                                                                       Lib.Index = Lib.Scenes.IndexOf(scene);
                                                                       ActivateScene();
                                                                   },
                                                                   scene == S)));
        }
        Heading("Save a copy");
        Field("Profile name", "",
              v =>
              {
                  if (v != "" && !Lib.Scenes.Any(s => s.Label == v))
                  {
                      Lib.Duplicate(v);
                      ActivateScene();
                  }
              });
    }
    void Settings()
    {
        Pick("Studio accent and visualizer palette", Art.Themes, Array.IndexOf(Art.Themes, S.Theme),
             i =>
             {
                 S.Theme = Art.Themes[i];
                 Ui.Accent = Art.Accent(S);
             });
        Toggle("Fill wallpaper with the visualizer", S.Wallpaper, b => S.Wallpaper = b);
        Hint("Fills the selected desktop behind its icons while a visualizer is active. Your Windows " +
             "wallpaper file stays unchanged.");
        Pick("Display", Forms.Screen.AllScreens.Select((x, i) => "Screen " + (i + 1)).ToArray(), S.Display,
             i => S.Display = i);
        Pick("Frame rate", new[] { "20 fps", "30 fps", "60 fps" },
             Array.IndexOf(new double[] { 20, 30, 60 }, S.Tempo),
             i => S.Tempo = new double[] { 20, 30, 60 }[i]);
        Range("Output sensitivity", S.Gain, 10, 200, v => S.Gain = v);
        Heading("Playback");
        Hint("Uses the default Windows output and current Windows media session. Control availability " +
             "depends on your player.");
        body.Children.Add(Ui.Flow(Ui.Btn("Previous", () => Music.Control(-1)),
                                  Ui.Btn("Play / pause", () => Music.Control(0)),
                                  Ui.Btn("Next", () => Music.Control(1))));
        Lyrics();
        Weather();
        Heading("Background behavior");
        Hint("Close the window to keep widgets running. Double-click the tray icon to reopen.");
        body.Children.Add(Ui.Btn("Exit Bars Neo", Quit));
    }
}
}
