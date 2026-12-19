using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Automation;
using System.Linq;
namespace Neo
{
// A fixed number of paths. Swatches paint once, only the large preview is animated.
sealed class Silk : FrameworkElement
{
    readonly Audio sound;
    readonly Pen[] pens;
    public double Phase;
    public Silk(Brush[] colors, Audio source)
    {
        sound = source;
        IsHitTestVisible = false;
        int count = source == null ? 21 : 41;
        pens = new Pen[count];
        for (int j = 0; j < count; j++)
        {
            double v = j / (count - 1.0);

            var brush =
                new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0.3) };
            if (source != null)
            {
                var start = Skin.ColorOf(colors[0]);
                start.A = 0;
                brush.GradientStops.Add(new GradientStop(start, 0));
            }
            brush.GradientStops.Add(new GradientStop(Skin.ColorOf(colors[0]), source == null ? .07 : .22));
            brush.GradientStops.Add(new GradientStop(Skin.ColorOf(colors[1]), .54 + v * .22));
            brush.GradientStops.Add(new GradientStop(Skin.ColorOf(colors[2]), 1));
            brush.Opacity =
                (.2 + .68 * Math.Pow(Math.Sin(Math.PI * (v + .04) * .93), 2)) * (j % 4 == 0 ? 1 : .76);
            var pen = new Pen(brush, source == null ? .86 : 1.12);
            pen.Freeze();
            pens[j] = pen;
        }
    }
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 1 || h < 1)
            return;
        bool small = sound == null;
        double time = Phase;
        int steps = small ? 48 : 100;
        double bass = small ? .25 : Math.Min(.98, sound.Bands[3]);
        double mid = small ? .2 : sound.Bands[27];
        for (int j = 0; j < pens.Length; j++)
        {
            double v = j / (pens.Length - 1.0);
            var path = new StreamGeometry();
            using (var c = path.Open())
            {
                for (int i = 0; i <= steps; i++)
                {
                    double p = (double)i / steps, x = p * w;
                    double z = p * 6.2831853;
                    double envelope = Math.Sin(Math.PI * p);
                    double y =
                        .53 +
                        envelope * ((.18 + .075 * bass) * Math.Sin(1.5 * z - 1.35 + time * .6 + v * 2.8) +
                                    (.15 + .06 * mid) * Math.Sin(z * 1.08 - 1.22 + v * 3.2 - time * .48) +
                                    .05 * Math.Cos(z * 2.6 + time * .3 + v * 3)) +
                        (v - .5) * (.09 + .18 * Math.Cos(z * 1.6 + time * .5)) +
                        .044 * Math.Sin(z * 1.4 + time + v);
                    var point = new Point(x, h * Math.Max(.055, Math.Min(.96, y)));
                    if (i == 0)
                        c.BeginFigure(point, false, false);
                    else
                        c.LineTo(point, true, false);
                }
            }
            path.Freeze();
            dc.DrawGeometry(null, pens[j], path);
        }
    }
}
partial class Studio
{
    Silk heroWave;
    TextBlock heroTitle, heroDetail, heroTag;
    Button heroPlay, heroBack, heroForward;
    bool? heroPlaying;
    bool hold;
    double phase;
    long lastFrame;
    Border Showcase()
    {
        var palette = Skin.Wave(S);
        var grid = new Grid { Height = 165 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(33, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(67, GridUnitType.Star) });
        var copy = new StackPanel { Margin = new Thickness(23, 0, 0, 0),
                                    VerticalAlignment = VerticalAlignment.Center };
        heroTag = Ui.Label("", 10.5, Ui.Accent, true);
        var signal =
            new Ellipse { Width = 6, Height = 6, Fill = Ui.Accent, Margin = new Thickness(0, 1, 7, 0) };
        copy.Children.Add(Ui.Flow(signal, heroTag));
        heroTitle = Ui.Label("", 23, Ui.White, true);
        heroTitle.Margin = new Thickness(0, 5, 0, 1);
        copy.Children.Add(heroTitle);
        heroDetail = Ui.Label("", 13, Ui.Dim);
        copy.Children.Add(heroDetail);
        var bg = Skin.Mix(Ui.Panel, Ui.White, .09);
        heroBack = Trim.Icon("Previous track", "M1 2H4V18H1Z M18 2L5 10L18 18Z", () => Music.Control(-1), 28,
                             bg, Ui.White, 11);
        heroForward = Trim.Icon("Next track", "M15 2H18V18H15Z M1 2L14 10L1 18Z", () => Music.Control(1), 28,
                                bg, Ui.White, 11);
        heroPlay = Trim.Icon("Play", "M3 1L18 10L3 19Z",
                             () =>
                             {
                                 if (Music.Title != "")
                                     Music.Control(0);
                                 else
                                 {
                                     hold = !hold;
                                     RefreshShowcase();
                                 }
                             },
                             34, Ui.Accent, Ui.Current.OnKey, 13);
        heroPlay.Margin = new Thickness(9, 0, 9, 0);
        var controls = Ui.Flow(heroBack, heroPlay, heroForward);
        controls.Margin = new Thickness(0, 13, 0, 0);
        copy.Children.Add(controls);
        grid.Children.Add(copy);
        heroWave = new Silk(palette, Sound) { Phase = phase, Margin = new Thickness(-6, 3, 0, 5) };
        Grid.SetColumn(heroWave, 1);
        grid.Children.Add(heroWave);
        heroPlaying = null;
        RefreshShowcase();
        var hero = Ui.Box(grid, Ui.Current.Wash, 0, 18);
        hero.Margin = new Thickness(0, 13, 0, 19);
        hero.BorderThickness = new Thickness(1);
        hero.BorderBrush = Skin.Mix(Ui.Current.Rule, Ui.Accent, .1);
        return hero;
    }
    void RefreshShowcase()
    {
        if (heroWave == null)
            return;
        bool track = Music.Title != "";
        bool playing = track ? Music.Playing : !hold;
        heroTag.Text = track ? (playing ? "NOW PLAYING" : "PAUSED") : "MOTION PREVIEW";
        heroTitle.Text = track ? Music.Title : Ui.Current.Name;
        heroTitle.ToolTip = heroTitle.Text;
        heroDetail.Text = track ? Music.Artist : "Studio theme";
        heroBack.Visibility = heroForward.Visibility = track ? Visibility.Visible : Visibility.Collapsed;
        heroPlay.Margin = track ? new Thickness(9, 0, 9, 0) : new Thickness(0);
        if (heroPlaying != playing)
        {
            ((Path)((Border)heroPlay.Content).Child).Data =
                Geometry.Parse(playing ? "M1 1H7V19H1Z M12 1H18V19H12Z" : "M3 1L18 10L3 19Z");
            heroPlaying = playing;
        }
        string action = (playing ? "Pause" : "Play") + (track ? " track" : " preview");
        AutomationProperties.SetName(heroPlay, action);
        heroPlay.ToolTip = action;
    }
    void DrawShowcase()
    {
        if (heroWave == null || !OnScreen)
            return;
        var now = Art.Time.ElapsedMilliseconds;
        if (now - lastFrame < 45)
            return;
        double dt = Math.Min(100, now - lastFrame) / 1000.0;
        lastFrame = now;
        if (heroPlaying != true || !SystemParameters.ClientAreaAnimation || scroll.VerticalOffset > 255)
            return;
        phase += dt;
        heroWave.Phase = phase;
        heroWave.InvalidateVisual();
    }
}
}
