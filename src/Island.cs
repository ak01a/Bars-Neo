using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
namespace Neo
{
partial class Studio
{
    void IslandSettings()
    {
        var demo = Ui.Box(Island.CompactSample(S, Music), Ui.Current.Wash, 24, 16);
        demo.Margin = new Thickness(0, 12, 0, 10);
        body.Children.Add(demo);
        Hint("Click to pin. Scroll or choose a dot to change pages. Use the arrow to collapse.");
        Toggle("Show Dynamic Island", S.Island, b => S.Island = b);
        Heading("Compact view");
        Toggle("Show clock", S.Clock, b => S.Clock = b);
        if (S.Clock)
            Toggle("Seconds", S.ShowSeconds, b => S.ShowSeconds = b);
        Toggle("Lyrics on compact island", S.CompactLyrics, b => S.CompactLyrics = b);
        Toggle("Reveal on track changes", S.Alerts, b => S.Alerts = b);
        Toggle("Battery level", S.Battery, b => S.Battery = b);
        Toggle("Pinned apps and file shelf", S.Shelf, b => S.Shelf = b);
        if (S.Shelf)
            Hint("Drop files on the island to save local shortcuts. Select Files to open or remove them.");
        Toggle("Album artwork", S.Album, b => S.Album = b);
        Heading("Position and behavior");
        Toggle("Open on hover", S.Hover, b => S.Hover = b);
        Toggle("Always on top", S.Top, b => S.Top = b);
        Toggle("Auto-hide at top edge", S.Hidden, b => S.Hidden = b);
        if (S.Hidden)
            Range("Hide after", S.Delay, 1, 20, v => S.Delay = v, " s");
        Range("Top margin", S.Margin, 0, 90, v => S.Margin = v, " px");
        Range("Scale", S.Scale, 75, 135, v => S.Scale = v);
        Toggle("Match studio colors", S.MatchIsland, value => S.MatchIsland = value);
        if (!S.MatchIsland)
            Pick("Appearance", new[] { "Graphite", "Ocean", "Plum" }, S.IslandColor, v => S.IslandColor = v);
        Pick("Opening animation", new[] { "Glide", "Quick", "Instant" }, S.Motion, v => S.Motion = v);
        Pick("Closing animation", new[] { "Match opening", "Glide", "Quick", "Instant" }, S.CloseMotion + 1,
             v => S.CloseMotion = v - 1);
        Pick("Page changes", new[] { "Slide", "Fade", "Instant" }, S.PageMotion, v => S.PageMotion = v);
        Heading("Pages");
        Toggle("Media seek bar", S.Progress, b => S.Progress = b);
        Toggle("Lyrics", S.LyricPage, b => S.LyricPage = b);
        Toggle("Calendar", S.Calendar, b => S.Calendar = b);
        Toggle("Weather", S.WeatherPage, b => S.WeatherPage = b);
        Toggle("Timer, notes and hydration", S.Tools, b => S.Tools = b);
        if (S.Tools)
        {
            Field("Daily water goal in ml", S.Goal.ToString(),
                  v =>
                  {
                      int goal;
                      if (int.TryParse(v, out goal) && goal > 0)
                          S.Goal = goal;
                  });
            Range("Water reminder", S.Reminder, 0, 120, v => S.Reminder = v, " min");
            Hint("Set to zero to disable reminders.");
        }
    }
    public void Store()
    {
        Changed();
    }
}
partial class Island
{
    Studio host;
    Scene s;
    Feed f;
    Window win = Ui.Float();
    Border shape;
    Grid inside;
    StackPanel large;
    TextBlock title, clock, artist, track, aux;
    Border cover, small;
    TextBlock elapsed, remaining;
    Button play;
    bool? wasPlaying;
    StackPanel dots;
    Rail seek;
    bool expanded, pin, sleep, block;
    bool drag
    {
        get {
            return seek != null && seek.Scrubbing;
        }
    }
    DateTime seen = DateTime.Now;
    DateTime until
    {
        get {
            return s.TimerEnd;
        }
        set {
            s.TimerEnd = value;
            host.Store();
        }
    }
    DateTime drink
    {
        get {
            return s.LastDrink;
        }
        set {
            s.LastDrink = value;
            host.Store();
        }
    }
    string prior = "";
    string page = "Play";
    DispatcherTimer over = new DispatcherTimer(), leave = new DispatcherTimer(),
                    shrink = new DispatcherTimer();
    public Island(Studio owner)
    {
        host = owner;
        s = owner.S;
        f = owner.Music;
    }
    public void Open()
    {
        win.Topmost = s.Top;
        win.Title = "Bars Neo Island";
        win.AllowDrop = s.Shelf;
        win.Drop += (o, e) =>
        {
            if (!s.Shelf || !e.Data.GetDataPresent(DataFormats.FileDrop))
                return;
            foreach (var file in (string[])e.Data.GetData(DataFormats.FileDrop))
            {
                if (s.Files.Count >= 12)
                    break;
                if (!file.StartsWith(@"\\") && System.IO.File.Exists(file) && !s.Files.Contains(file))
                    s.Files.Add(file);
            }
            host.Store();
            pin = true;
            Expand(true);
            Show("Files");
        };
        inside = new Grid { Width = 284, Height = 48, HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Top };
        var row = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(16, 7, 19, 7) };
        small = Trim.Artwork(28);
        row.Children.Add(small);
        clock = Ui.Label("", 13, Ui.Accent, true);
        DockPanel.SetDock(clock, Dock.Right);
        row.Children.Add(clock);
        title = Ui.Label("", 13, Ui.White, true);
        title.Margin = new Thickness(0, 0, 12, 0);
        row.Children.Add(title);
        inside.Children.Add(row);
        row.MouseLeftButtonUp += (o, e) =>
        {
            pin = true;
            Expand(true);
        };
        large = new StackPanel { Width = 345, Height = 188, Margin = new Thickness(23, 14, 54, 14),
                                 Visibility = Visibility.Collapsed };
        var grid = new Grid();
        grid.Children.Add(inside);
        grid.Children.Add(large);
        dots = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right,
                                VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(0, 14, 11, 0), Visibility = Visibility.Collapsed };
        grid.Children.Add(dots);
        close = Trim.Icon("Collapse", "M1 4 L8 11 L15 4 L13.5 2.5 L8 8 L2.5 2.5 Z", () => Expand(false), 26,
                          Brushes.Transparent, Ui.Dim, 12);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        close.VerticalAlignment = VerticalAlignment.Top;
        close.Margin = new Thickness(0, 8, 11, 0);
        close.Visibility = Visibility.Collapsed;
        grid.Children.Add(close);
        shape = Ui.Box(grid, Paint(s), 0, 24);
        win.PreviewKeyDown += (o, e) =>
        {
            if (e.Key == Key.Escape && expanded && !drag)
            {
                Expand(false);
                e.Handled = true;
            }
        };
        win.MouseWheel += (o, e) =>
        {
            if (!expanded || drag || page == "Files" && s.Files.Count > 3)
                return;
            var pages = Pages();
            int i = Array.IndexOf(pages, page);
            Show(pages[(i + pages.Length + (e.Delta > 0 ? -1 : 1)) % pages.Length]);
            e.Handled = true;
        };
        shape.ClipToBounds = true;
        win.Content = shape;
        win.PreviewMouseLeftButtonDown += (o, e) =>
        {
            if (expanded)
            {
                leave.Stop();
                pin = true;
            }
        };
        win.MouseEnter += (o, e) =>
        {
            seen = DateTime.Now;
            leave.Stop();
            if (sleep)
            {
                sleep = false;
                Position();
            }
            if (s.Hover && !block && !expanded)
                over.Start();
        };
        win.MouseLeave += (o, e) =>
        {
            block = false;
            seen = DateTime.Now;
            over.Stop();
            if (!pin)
                leave.Start();
        };
        over.Interval = TimeSpan.FromMilliseconds(140);
        over.Tick += (o, e) =>
        {
            over.Stop();
            if (win.IsMouseOver)
                Expand(true);
        };
        leave.Interval = TimeSpan.FromMilliseconds(290);
        leave.Tick += (o, e) =>
        {
            leave.Stop();
            if (!pin && !drag && !win.IsMouseOver)
                Expand(false);
        };
        shrink.Tick += (o, e) =>
        {
            shrink.Stop();
            if (!expanded)
            {
                shape.Clip = null;
                Position();
            }
        };
        Position();
        win.Show();
        Update();
    }
    public void Position()
    {
        var b = host.Screen.Bounds;
        double scale = s.Scale / 100;
        shape.LayoutTransform = new ScaleTransform(scale, scale);
        win.Width = (expanded ? 422 : 284) * scale;
        win.Height = (expanded ? 216 : 48) * scale;
        win.Left = (b.Left + b.Width * .5) / host.Dpi - win.Width / 2;
        win.Top = b.Top / host.Dpi + (sleep ? 3 - win.Height : s.Margin);
    }
    public void Dispose()
    {
        over.Stop();
        leave.Stop();
        shrink.Stop();
        win.Close();
    }
    void Expand(bool open)
    {
        over.Stop();
        leave.Stop();
        if (open == expanded)
            return;
        expanded = open;
        sleep = false;
        shrink.Stop();
        int motion = open || s.CloseMotion < 0 ? s.Motion : s.CloseMotion;
        int ms = motion == 0 ? (open ? 215 : 175) : motion == 1 ? 115 : 0;
        if (!SystemParameters.ClientAreaAnimation)
            ms = 0;
        if (open)
        {
            Position();
            Show("Play");
        }
        else
        {
            pin = false;
            seen = DateTime.Now;
            block = win.IsMouseOver;
        }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        if (ms > 0)
        {
            var duration = new Duration(TimeSpan.FromMilliseconds(ms));
            var clip = new RectangleGeometry(new Rect(0, 0, 422, 216), 24, 24);
            var a = new Rect(69, 0, 284, 48);
            var b = new Rect(0, 0, 422, 216);
            clip.BeginAnimation(RectangleGeometry.RectProperty,
                                new RectAnimation(shape.Clip is RectangleGeometry
                                                      ? ((RectangleGeometry)shape.Clip).Rect
                                                      : (open ? a : b),
                                                  open ? b : a, duration) { EasingFunction = ease });
            shape.Clip = clip;
            var clear = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms + 5) };
            clear.Tick += (o, e) =>
            {
                clear.Stop();
                if (shape.Clip == clip && expanded)
                    shape.Clip = null;
            };
            clear.Start();
        }
        else
            shape.Clip = null;
        inside.Visibility = open ? Visibility.Hidden : Visibility.Visible;
        close.Visibility = dots.Visibility = large.Visibility =
            open ? Visibility.Visible : Visibility.Collapsed;
        if (!open)
        {
            if (ms == 0)
                Position();
            else
            {
                shrink.Interval = TimeSpan.FromMilliseconds(ms);
                shrink.Start();
            }
        }
        var target = open ? (UIElement)large : inside;
        target.BeginAnimation(UIElement.OpacityProperty,
                              new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)));
    }
    Button Mini(string name, Action action, bool active = false)
    {
        var b = Ui.Btn(name, action, active);
        b.Padding = new Thickness(7, 6, 7, 6);
        return b;
    }
    public void CheckCollapsed()
    {
        if (expanded || shape.Clip != null || Math.Abs(win.Height - 48 * s.Scale / 100) > 1 ||
            large.Visibility == Visibility.Visible)
            throw new Exception("Island did not settle");
    }
    public void CheckPages()
    {
        Expand(true);
        foreach (var n in new[] { "Play", "Lyrics", "Date", "Sky", "Tools", "Files" })
        {
            Show(n);
            win.UpdateLayout();
        }
        Expand(false);
    }
    void Show(string name)
    {
        Prepare(name);
        if (name == "Play")
            Player();
        else if (name == "Files")
        {
            var list = new StackPanel();
            if (s.Files.Count == 0)
                list.Children.Add(Ui.Label("Drop a local file or app here to pin it.", 14, Ui.Dim));
            foreach (var path in s.Files.ToArray())
            {
                var b = Mini(System.IO.Path.GetFileName(path),
                             () =>
                             {
                                 if (!System.IO.File.Exists(path))
                                 {
                                     MessageBox.Show("The original file is unavailable.");
                                     return;
                                 }
                                 if (MessageBox.Show("Open " + path + "?", "Bars Neo",
                                                     MessageBoxButton.OKCancel) != MessageBoxResult.OK)
                                     return;
                                 try
                                 {
                                     System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                                         path) { UseShellExecute = true });
                                 }
                                 catch
                                 {
                                     MessageBox.Show("Windows could not open this file.");
                                 }
                             });
                b.ToolTip = path;
                list.Children.Add(Ui.Row(b, Mini("Remove", () =>
                                                           {
                                                               s.Files.Remove(path);
                                                               host.Store();
                                                               Show("Files");
                                                           })));
            }
            large.Children.Add(new ScrollViewer { Content = list, Height = 140,
                                                  VerticalScrollBarVisibility = ScrollBarVisibility.Hidden });
        }
        else if (name == "Tools")
        {
            Tools();
        }
        else if (name == "Date" || name == "Sky")
        {
            large.Children.Add(new Art(s, new Layer(name == "Date" ? "Calendar" : "Weather"), host.Sound, f,
                                       false) { Height = 182 });
        }
        else
        {
            aux = Ui.Label("", 21, Ui.White, true);
            aux.TextWrapping = TextWrapping.Wrap;
            aux.Margin = new Thickness(12, 16, 12, 0);
            large.Children.Add(aux);
        }
        Update();
    }
    public void Pulse()
    {
        if (!expanded && s.Hidden && !sleep && !win.IsMouseOver &&
            (DateTime.Now - seen).TotalSeconds >= s.Delay)
        {
            sleep = true;
            Position();
        }
        if (expanded && seek != null && !drag)
            seek.Value = f.Position / Math.Max(.001, f.Duration);
    }
    public void Update()
    {
        var now = DateTime.Now;
        if (s.Day != now.ToString("yyyyMMdd"))
        {
            s.Water = 0;
            s.Day = now.ToString("yyyyMMdd");
        }
        bool reminder =
            s.Tools && s.Reminder > 0 && (now - drink).TotalMinutes >= s.Reminder && s.Water < s.Goal;
        bool done = until != DateTime.MinValue && now >= until;
        if (reminder || done)
        {
            if (reminder)
                drink = now;
            if (done)
                until = DateTime.MinValue;
            System.Media.SystemSounds.Asterisk.Play();
            if (sleep)
            {
                seen = now;
                sleep = false;
                Position();
            }
        }
        clock.Text = s.Clock ? now.ToString(s.ShowSeconds ? "HH:mm:ss" : "HH:mm") : "";
        if (s.Battery)
        {
            var battery = System.Windows.Forms.SystemInformation.PowerStatus;
            if (battery.BatteryLifePercent >= 0 && battery.BatteryLifePercent <= 1 &&
                ((int)battery.BatteryChargeStatus & 128) == 0)
                clock.Text += "   " + battery.BatteryLifePercent.ToString("P0");
        }
        if (s.Alerts && f.Track != prior && f.Title != "")
        {
            sleep = false;
            seen = now;
            Position();
        }
        prior = f.Track;
        title.Text = done            ? "Timer complete"
                     : reminder      ? "Time for water"
                     : f.Title == "" ? "Bars Neo"
                                     : f.Title;
        if (s.CompactLyrics && f.Lines.Count > 0 && !done && !reminder && f.Track == s.LyricTrack)
            title.Text = f.Lyric(s);
        Trim.Cover(small, f.Cover, s.Album, Ui.Accent);
        if (!expanded)
            return;
        if (page == "Play")
        {
            track.Text = f.Title == "" ? "No active player" : f.Title;
            artist.Text = f.AudioError == "" ? f.Artist : f.AudioError;
            UpdatePlayer();
        }
        else if (page == "Lyrics")
            aux.Text = f.Lyric(s);
        else if (page == "Tools")
        {
            aux.Text = "Water   " + s.Water + " / " + s.Goal + " ml";
            waterBar.Width = 345 * Math.Max(0, Math.Min(1, s.Water / Math.Max(1, s.Goal)));
            timerText.Text = until > now ? "Focus   " + Duration((until - now).TotalSeconds) : "Focus timer";
        }
        else
            foreach (var a in large.Children.OfType<Art>())
                a.InvalidateVisual();
    }
}
}
