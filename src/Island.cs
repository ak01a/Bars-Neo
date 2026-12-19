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
        Hint("Hover to peek. Click the compact island to pin it open. Click the down arrow to close.");
        Toggle("Show Dynamic Island", S.Island, b => S.Island = b);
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
        Toggle("Open on hover", S.Hover, b => S.Hover = b);
        Toggle("Always on top", S.Top, b => S.Top = b);
        Toggle("Auto-hide at top edge", S.Hidden, b => S.Hidden = b);
        Range("Hide after", S.Delay, 1, 20, v => S.Delay = v, " s");
        Range("Top margin", S.Margin, 0, 90, v => S.Margin = v, " px");
        Range("Scale", S.Scale, 75, 135, v => S.Scale = v);
        Pick("Appearance", new[] { "Graphite", "Ocean", "Plum" }, S.IslandColor, v => S.IslandColor = v);
        Pick("Transitions", new[] { "Glide", "Quick", "Instant" }, S.Motion, v => S.Motion = v);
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
class Island
{
    Studio host;
    Scene s;
    Feed f;
    Window win = Ui.Float();
    Border shape;
    Grid inside;
    StackPanel large;
    TextBlock title, clock, artist, track, aux;
    Image cover, small;
    Slider seek;
    bool drag, expanded, pin, sleep, block;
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
        var row = new DockPanel { Margin = new Thickness(17, 7, 17, 7) };
        small = new Image { Width = 28, Height = 28, Margin = new Thickness(0, 0, 10, 0) };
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
        large = new StackPanel { Width = 390, Height = 202, Margin = new Thickness(16, 8, 16, 6),
                                 Visibility = Visibility.Collapsed };
        var grid = new Grid();
        grid.Children.Add(inside);
        grid.Children.Add(large);
        shape = Ui.Box(grid, Art.Ink(new[] { "#111419", "#102338", "#281B35" }[s.IslandColor]), 0, 24);
        shape.ClipToBounds = true;
        win.Content = shape;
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
                Position();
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
        if (open == expanded)
            return;
        expanded = open;
        sleep = false;
        shrink.Stop();
        int ms = s.Motion == 0 ? 220 : s.Motion == 1 ? 125 : 0;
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
            clip.BeginAnimation(
                RectangleGeometry.RectProperty,
                new RectAnimation(open ? a : b, open ? b : a, duration) { EasingFunction = ease });
            shape.Clip = clip;
            var clear = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms + 5) };
            clear.Tick += (o, e) =>
            {
                clear.Stop();
                if (shape.Clip == clip)
                    shape.Clip = null;
            };
            clear.Start();
        }
        else
            shape.Clip = null;
        inside.Visibility = open ? Visibility.Hidden : Visibility.Visible;
        large.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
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
        page = name;
        large.Children.Clear();
        seek = null;
        aux = null;
        drag = false;
        var tabs = Ui.Flow();
        foreach (var p in new[] { "Play", "Lyrics", "Date", "Sky", "Tools", "Files" })
        {
            if (p == "Lyrics" && !s.LyricPage || p == "Date" && !s.Calendar || p == "Sky" && !s.WeatherPage ||
                p == "Tools" && !s.Tools || p == "Files" && !s.Shelf)
                continue;
            tabs.Children.Add(Mini(p, () => Show(p), p == page));
        }
        large.Children.Add(Ui.Row(tabs, Mini("⌄", () => Expand(false))));
        if (name == "Play")
        {
            cover = new Image { Width = 46, Height = 46, Margin = new Thickness(0, 0, 12, 0) };
            var meta = new StackPanel { Width = 314, VerticalAlignment = VerticalAlignment.Center };
            track = Ui.Label("", 16, Ui.White, true);
            artist = Ui.Label("", 12, Ui.Dim);
            meta.Children.Add(track);
            meta.Children.Add(artist);
            large.Children.Add(Ui.Flow(cover, meta));
            if (s.Progress)
            {
                seek = new Slider { Minimum = 0, Maximum = 1, IsMoveToPointEnabled = true,
                                    Margin = new Thickness(0, 9, 0, 6) };
                seek.PreviewMouseLeftButtonDown += (o, e) => drag = true;
                seek.PreviewMouseLeftButtonUp += (o, e) =>
                {
                    if (drag)
                        f.Control(2, seek.Value);
                    drag = false;
                };
                seek.LostMouseCapture += (o, e) =>
                {
                    if (drag && Mouse.LeftButton == MouseButtonState.Released)
                    {
                        f.Control(2, seek.Value);
                        drag = false;
                    }
                };
                seek.KeyUp += (o, e) => f.Control(2, seek.Value);
                large.Children.Add(seek);
            }
            var buttons =
                Ui.Flow(Mini("Previous", () => f.Control(-1)), Mini("Play / pause", () => f.Control(0), true),
                        Mini("Next", () => f.Control(1)));
            buttons.HorizontalAlignment = HorizontalAlignment.Center;
            large.Children.Add(buttons);
        }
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
            aux = Ui.Label("", 14, Ui.Accent, true);
            large.Children.Add(aux);
            large.Children.Add(Ui.Flow(Mini("+ 250 ml",
                                            () =>
                                            {
                                                s.Water += 250;
                                                drink = DateTime.Now;
                                                host.Store();
                                                Update();
                                            }),
                                       Mini("Undo",
                                            () =>
                                            {
                                                s.Water = Math.Max(0, s.Water - 250);
                                                host.Store();
                                                Update();
                                            }),
                                       Mini("25 min", () => until = DateTime.Now.AddMinutes(25)),
                                       Mini("Stop", () => until = DateTime.MinValue)));
            var note = Ui.Field(s.Note);
            note.TextChanged += (o, e) =>
            {
                s.Note = note.Text;
                host.Store();
            };
            note.ToolTip = "Notes";
            large.Children.Add(note);
        }
        else if (name == "Date" || name == "Sky")
        {
            large.Children.Add(new Art(s, new Layer(name == "Date" ? "Calendar" : "Weather"), host.Sound, f,
                                       false) { Height = 150 });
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
        small.Source = s.Album ? f.Cover : null;
        small.Visibility = small.Source == null ? Visibility.Collapsed : Visibility.Visible;
        if (!expanded)
            return;
        if (page == "Play")
        {
            track.Text = f.Title == "" ? "No active player" : f.Title;
            artist.Text = f.AudioError == "" ? f.Artist : f.AudioError;
            cover.Source = small.Source;
            cover.Visibility = small.Visibility;
            if (seek != null)
                seek.IsEnabled = f.Seekable;
        }
        else if (page == "Lyrics")
            aux.Text = f.Lyric(s);
        else if (page == "Tools")
            aux.Text =
                s.Water + " / " + s.Goal + " ml    " + (until > now ? (until - now).ToString(@"mm\:ss") : "");
        else
            foreach (var a in large.Children.OfType<Art>())
                a.InvalidateVisual();
    }
}
}
