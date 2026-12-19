using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace Neo
{
partial class Island
{
    Button close;
    Border waterBar;
    TextBlock timerText;
    static Brush Paint(Scene scene)
    {
        var theme = Skin.Find(scene.Theme);
        if (scene.MatchIsland)
            return Skin.Blend(Skin.Mix(theme.Card, theme.Key, theme.Light ? .12 : .09), theme.Base, 58);
        if (theme.Light)
        {
            var tones = new[] { "#BDC6D0", "#8CC6F3", "#D9A4E1" };
            return Skin.Blend(Skin.Mix(theme.Card, Art.Ink(tones[scene.IslandColor]), .48), theme.Card, 65);
        }
        var start = new[] { "#1C292A", "#193049", "#36243E" }[scene.IslandColor];
        var end = new[] { "#0D1013", "#091420", "#17111C" }[scene.IslandColor];
        return new LinearGradientBrush(((SolidColorBrush)Art.Ink(start)).Color,
                                       ((SolidColorBrush)Art.Ink(end)).Color, 65);
    }
    public static Border CompactSample(Scene scene, Feed data)
    {
        var row = new DockPanel { Width = 249, Height = 32 };
        var art = Trim.Artwork(28);
        Trim.Cover(art, data.Cover, scene.Album, Ui.Accent);
        row.Children.Add(art);
        var time =
            Ui.Label(scene.Clock ? DateTime.Now.ToString(scene.ShowSeconds ? "HH:mm:ss" : "HH:mm") : "", 13,
                     Ui.Accent, true);
        DockPanel.SetDock(time, Dock.Right);
        row.Children.Add(time);
        var label = Ui.Label(data.Title == "" ? "Bars Neo" : data.Title, 13, Ui.White, true);
        label.Margin = new Thickness(0, 0, 12, 0);
        row.Children.Add(label);
        var pill = Ui.Box(row, Paint(scene), 0, 24);
        pill.Width = 284;
        pill.Height = 48;
        return pill;
    }
    string[] Pages()
    {
        return new[] { "Play", "Lyrics", "Date", "Sky", "Tools", "Files" }
            .Where(p => p == "Play" || p == "Lyrics" && s.LyricPage || p == "Date" && s.Calendar ||
                        p == "Sky" && s.WeatherPage || p == "Tools" && s.Tools || p == "Files" && s.Shelf)
            .ToArray();
    }
    void Prepare(string name)
    {
        var previous = page;
        page = name;
        large.Children.Clear();
        dots.Children.Clear();
        seek = null;
        aux = null;
        wasPlaying = null;
        var pages = Pages();
        if (pages.Length > 1)
            foreach (var label in pages)
            {
                bool active = page == label;
                var mark = Trim.Icon(label == "Sky"    ? "Weather"
                                     : label == "Date" ? "Calendar"
                                     : label == "Play" ? "Now playing"
                                                       : label,
                                     "M 0 5 A 5 5 0 1 0 10 5 A 5 5 0 1 0 0 5 Z", () => Show(label), 20,
                                     Brushes.Transparent,
                                     active ? Ui.Accent : Skin.Mix(Ui.Panel, Ui.Dim, .62), active ? 7 : 5);
                mark.Margin = new Thickness(3, 0, 3, 0);
                dots.Children.Add(mark);
            }
        if (previous != name && s.PageMotion != 2 && SystemParameters.ClientAreaAnimation)
        {
            var transform = new TranslateTransform();
            large.RenderTransform = transform;
            if (s.PageMotion == 0)
                transform.BeginAnimation(
                    TranslateTransform.YProperty,
                    new DoubleAnimation(
                        Array.IndexOf(pages, name) > Array.IndexOf(pages, previous) ? 12 : -12, 0,
                        TimeSpan.FromMilliseconds(
                            155)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
            large.BeginAnimation(UIElement.OpacityProperty,
                                 new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(145)));
        }
    }
    void Player()
    {
        cover = Trim.Artwork(62);
        var meta = new StackPanel { Width = 253, VerticalAlignment = VerticalAlignment.Center };
        track = Ui.Label("", 17, Ui.White, true);
        artist = Ui.Label("", 13, Ui.Dim);
        artist.Margin = new Thickness(0, 3, 0, 0);
        meta.Children.Add(track);
        meta.Children.Add(artist);
        var header = Ui.Flow(cover, meta);
        header.Margin = new Thickness(2, 7, 0, 6);
        large.Children.Add(header);
        if (s.Progress)
        {
            seek = new Rail("Playback position") { Minimum = 0, Maximum = 1, Width = 251, SmallChange = .02,
                                                   LargeChange = .1 };
            seek.Commit = value => f.Control(2, value);
            elapsed = Ui.Label("0:00", 11, Ui.Dim, true);
            remaining = Ui.Label("0:00", 11, Ui.Dim, true);
            remaining.TextAlignment = TextAlignment.Right;
            remaining.Width = elapsed.Width = 47;
            seek.ValueChanged += (o, e) => Times();
            var timeline = Ui.Flow(elapsed, seek, remaining);
            timeline.Margin = new Thickness(0, 5, 0, 5);
            large.Children.Add(timeline);
        }
        var prev = Trim.Icon("Previous track", "M1 2H4V18H1Z M18 2L5 10L18 18Z", () => f.Control(-1), 36,
                             Skin.Mix(Ui.Panel, Ui.White, .10), Ui.White, 15);
        var next = Trim.Icon("Next track", "M15 2H18V18H15Z M1 2L14 10L1 18Z", () => f.Control(1), 36,
                             Skin.Mix(Ui.Panel, Ui.White, .10), Ui.White, 15);
        play =
            Trim.Icon("Play", "M3 1 L18 10 L3 19 Z", () => f.Control(0), 48, Ui.Accent, Ui.Current.OnKey, 19);
        play.Margin = new Thickness(19, 0, 19, 0);
        var buttons = Ui.Flow(prev, play, next);
        buttons.HorizontalAlignment = HorizontalAlignment.Center;
        buttons.Margin = new Thickness(0, s.Progress ? 6 : 26, 0, 0);
        large.Children.Add(buttons);
    }
    void UpdatePlayer()
    {
        Trim.Cover(cover, f.Cover, s.Album, Ui.Accent);
        if (wasPlaying != f.Playing)
        {
            wasPlaying = f.Playing;
            ((System.Windows.Shapes.Path)((Border)play.Content).Child).Data =
                Geometry.Parse(f.Playing ? "M1 1H7V19H1Z M12 1H18V19H12Z" : "M3 1 L18 10 L3 19 Z");
            play.ToolTip = f.Playing ? "Pause" : "Play";
            System.Windows.Automation.AutomationProperties.SetName(play, (string)play.ToolTip);
        }
        if (seek != null)
        {
            seek.IsEnabled = f.Seekable;
            seek.SmallChange = 5 / Math.Max(5, f.Duration);
            if (!drag)
                seek.Value = f.Position / Math.Max(.001, f.Duration);
            Times();
        }
    }
    static string Duration(double seconds)
    {
        int total = (int)Math.Max(0, Math.Round(seconds));
        return total >= 3600 ? (total / 3600) + ":" + ((total / 60) % 60).ToString("00") + ":" +
                                   (total % 60).ToString("00")
                             : (total / 60) + ":" + (total % 60).ToString("00");
    }
    void Times()
    {
        var a = Duration(seek.Value * f.Duration);
        var b = "−" + Duration((1 - seek.Value) * f.Duration);
        if (elapsed.Text != a)
            elapsed.Text = a;
        if (remaining.Text != b)
            remaining.Text = b;
    }
    void Tools()
    {
        aux = Ui.Label("", 14, Ui.White, true);
        var add = Mini("+ 250 ml",
                       () =>
                       {
                           s.Water += 250;
                           drink = DateTime.Now;
                           Update();
                       },
                       true);
        var undo = Mini("Undo", () =>
                                {
                                    s.Water = Math.Max(0, s.Water - 250);
                                    host.Store();
                                    Update();
                                });
        large.Children.Add(Ui.Row(aux, Ui.Flow(add, undo)));
        waterBar = Ui.Box(null, Ui.Accent, 0, 3);
        waterBar.HorizontalAlignment = HorizontalAlignment.Left;
        var gauge = Ui.Box(waterBar, Ui.Current.Rule, 0, 3);
        gauge.Height = 5;
        gauge.Margin = new Thickness(0, 2, 0, 10);
        large.Children.Add(gauge);
        timerText = Ui.Label("", 13, Ui.Dim, true);
        large.Children.Add(Ui.Row(timerText, Ui.Flow(Mini("25 min",
                                                          () =>
                                                          {
                                                              until = DateTime.Now.AddMinutes(25);
                                                              Update();
                                                          }),
                                                     Mini("Stop", () =>
                                                                  {
                                                                      until = DateTime.MinValue;
                                                                      Update();
                                                                  }))));
        var note = Ui.Field(s.Note);
        note.TextChanged += (o, e) =>
        {
            s.Note = note.Text;
            host.Store();
        };
        note.ToolTip = "Saved to your profile";
        note.Width = 283;
        large.Children.Add(Ui.Row(Ui.Label("Note", 13, Ui.Dim, true), note));
    }
}
}
