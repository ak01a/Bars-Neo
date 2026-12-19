using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
namespace Neo
{
class Art : FrameworkElement
{
    public static readonly string[] Modes = { "Spectrum",  "Mirror",  "Tiles",  "Halo",    "Wave",
                                              "Aurora",    "Orbit",   "Vinyl",  "Cascade", "Scope",
                                              "Fireflies", "Horizon", "Meters", "Ribbon",  "Bloom" };
    public static readonly string[] Info = { "Clock",  "Lyrics",  "Now playing", "Calendar",  "Weather",
                                             "System", "Storage", "Notes",       "Track text" };
    static readonly System.Collections.Generic.Dictionary<string, Brush> cache =
        new System.Collections.Generic.Dictionary<string, Brush>();
    public static Brush Ink(string hex)
    {
        Brush cached;
        if (cache.TryGetValue(hex, out cached))
            return cached;
        var b = (SolidColorBrush) new BrushConverter().ConvertFromString(hex);
        b.Freeze();
        cache[hex] = b;
        return b;
    }
    public readonly Layer Layer;
    readonly Scene scene;
    readonly Audio audio;
    readonly Feed data;
    readonly bool demo;
    public Art(Scene s, Layer l, Audio a, Feed f, bool preview)
    {
        scene = s;
        Layer = l;
        audio = a;
        data = f;
        demo = preview;
        ClipToBounds = true;
        var palette = Modes.Contains(l.Name) ? Skin.Wave(s) : Skin.Find(s.Theme).Spectrum;
        blue = palette[0];
        mint = palette[1];
        peach = palette[2];
        gradient = Skin.Blend(mint, peach, 15);
        if (l.Name == "Spectrum" || l.Name == "Mirror" || l.Name == "Tiles")
        {
            int count = l.Variant == 1 ? 28 : l.Variant == 2 ? 88 : 54;
            tones = new Brush[count];
            barPens = new Pen[count];
            for (int i = 0; i < count; i++)
            {
                double amount = i * 2.0 / (count - 1);
                tones[i] = amount < 1 ? Skin.Mix(blue, mint, amount) : Skin.Mix(mint, peach, amount - 1);
            }
        }
        IsHitTestVisible = false;
    }
    const double tau = 2 * Math.PI;
    public static readonly System.Diagnostics.Stopwatch Time = System.Diagnostics.Stopwatch.StartNew();
    DrawingContext g;
    Brush mint, peach, blue, gradient;
    double w, h, t, r;
    float[] bins;
    bool quiet;
    double Level(int i)
    {
        double x = Math.Abs(i % 64);
        double value = bins[(int)x] * scene.Gain / 100;
        if (demo && quiet)
            value = .12 + .63 * Math.Pow(.5 + .5 * Math.Sin(x * .24 + t * 1.8 + Math.Sin(x * .81 - t)), 2) *
                              (.6 + .4 * Math.Cos(x * .07 + t));
        return Math.Min(1, value * Layer.Strength / 100);
    }
    Brush[] tones;
    Pen[] barPens;
    Pen stroke;
    void Line(Brush b, double width, double x, double y, double endX, double endY)
    {
        if (stroke == null || stroke.Brush != b || stroke.Thickness != width)
        {
            stroke = new Pen(b, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            stroke.Freeze();
        }
        g.DrawLine(stroke, new Point(x, y), new Point(endX, endY));
    }
    void Dot(Brush b, double x, double y, double radius)
    {
        g.DrawEllipse(b, null, new Point(x, y), radius, radius);
    }
    void Text(string str, double x, double y, double size, Brush ink, bool bold = false, double max = 0)
    {
        var f = new FormattedText(str ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                                  new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
                                               bold ? FontWeights.SemiBold : FontWeights.Normal,
                                               FontStretches.Normal),
                                  Math.Max(1, size), ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        f.MaxTextWidth = Math.Max(1, max > 0 ? max : w * .96);
        f.MaxLineCount = 1;
        f.Trimming = TextTrimming.CharacterEllipsis;
        f.TextAlignment = TextAlignment.Center;
        g.DrawText(f, new Point(x - f.MaxTextWidth / 2, y - f.Height / 2));
    }
    protected override void OnRender(DrawingContext dc)
    {
        w = ActualWidth;
        h = ActualHeight;
        if (w < 4 || h < 4)
            return;
        g = dc;
        double cx = w / 2, cy = h / 2;
        r = Math.Min(w, h) * .41;
        t = Time.Elapsed.TotalSeconds * Layer.Speed / 100;
        bins = audio.Bands;
        quiet = demo && bins.Max() < .02;
        g.PushOpacity(Layer.Opacity / 100);
        int mode = Array.IndexOf(Modes, Layer.Name), v = Layer.Variant;
        double kick = Level(3);
        if (mode < 0)
            Words(v);
        else if (mode <= 2)
        {
            int n = tones.Length;
            double step = w * .89 / n;
            for (int i = 0; i < n; i++)
            {
                double a = Level(i * 64 / n), x = w * .055 + step * (i + .5), y = h * (.04 + .72 * a);
                var col = tones[i];
                if (mode == 2)
                {
                    for (int j = 0; j < 1 + a * 12; j++)
                        g.DrawRectangle(
                            j > 9 ? peach : col, null,
                            new Rect(x - step * .34, h * .87 - j * h * .058, step * .68, h * .04));
                }
                else
                {
                    double foot = mode == 0 ? h * .86 : cy + y * .5;
                    if (barPens[i] == null || barPens[i].Thickness != step * .61)
                    {
                        var pen = new Pen(col, step * .61) { StartLineCap = PenLineCap.Round,
                                                             EndLineCap = PenLineCap.Round };
                        pen.Freeze();
                        barPens[i] = pen;
                    }
                    g.DrawLine(barPens[i], new Point(x, foot), new Point(x, foot - y));
                }
            }
        }
        else if (mode == 3 || mode == 7 || mode == 14)
        {
            if (mode == 7)
            {
                Dot(Ink("#14161E"), cx, cy, r);
                for (int i = 1; i <= 9; i++)
                    g.DrawEllipse(null, new Pen(Ink("#373945"), .8), new Point(cx, cy), r * i / 10,
                                  r * i / 10);
                Dot(gradient, cx, cy, r * .38);
                Dot(Brushes.Black, cx, cy, r * .06);
                Dot(Brushes.White, cx + r * .24 * Math.Sin(t), cy + r * .24 * Math.Cos(t), r * .03);
            }
            int n = 72 + v * 24;
            for (int i = 0; i < n; i++)
            {
                double a = tau * i / n + t * .18, len = Level(i * 64 / n),
                       d = r * (mode == 7    ? 1
                                : mode == 14 ? .22 + .21 * Math.Pow(Math.Cos(a * 3 + t), 2)
                                             : .6);
                double q = d + r * len * (mode == 7 ? .15 : .48);
                Line(i % 4 == 0 ? peach : mint, Math.Max(.9, r * .021), cx + Math.Cos(a) * d,
                     cy + Math.Sin(a) * d, cx + Math.Cos(a) * q, cy + Math.Sin(a) * q);
            }
        }
        else if (mode == 6 || mode == 10)
        {
            int n = (demo ? 155 : 340) + v * 45;
            for (int i = 0; i < n; i++)
            {
                double a = i * 2.39996 + t * .24, z = 2.0 * i / n - 1, x, y;
                if (mode == 6)
                {
                    var d = Math.Sqrt(1 - z * z);
                    x = d * Math.Cos(a) * r * (1 + kick * .17);
                    y = z * r;
                }
                else
                {
                    double f = (i * .618 + t * .092) % 1;
                    x = Math.Sin(a + f * v) * w * .44 * f;
                    y = Math.Cos(a + f * v) * h * .45 * f;
                }
                Dot(i % 7 == 0   ? peach
                    : i % 3 == 0 ? blue
                                 : mint,
                    cx + x, cy + y, .6 + r * .015 * (1 + Level(i)));
            }
        }
        else if (mode == 11)
        {
            double sun = r * (.43 + kick * .16);
            Dot(gradient, cx, h * .42, sun);
            g.DrawRectangle(Ui.Back, null, new Rect(0, h * .42, w, h * .58));
            for (int i = -10; i <= 10; i++)
                Line(blue, .7, cx + i * w * .014, h * .42, cx + i * w * .075, h);
            for (int i = 0; i < 15; i++)
            {
                double d = (i + t * (1 + v)) % 15 / 15;
                Line(mint, .8, 0, h * (.42 + .58 * d * d), w, h * (.42 + .58 * d * d));
            }
        }
        else if (mode == 12)
        {
            for (int j = 0; j < 2; j++)
            {
                double x = w * (.27 + .46 * j), d = Math.Min(w * .2, h * .61);
                for (int i = -9; i <= 9; i++)
                {
                    double a = i * .118;
                    Line(i > 6 ? peach : blue, 2, x + d * Math.Sin(a) * .93, h * .8 - d * Math.Cos(a) * .93,
                         x + d * Math.Sin(a), h * .8 - d * Math.Cos(a));
                }
                double angle = (Level(j == 0 ? 4 + v * 3 : 39 + v * 8) - .5) * 2.08;
                Line(mint, 3, x, h * .8, x + d * Math.Sin(angle), h * .8 - d * Math.Cos(angle));
                Dot(peach, x, h * .8, 4);
            }
        }
        else
        {
            int m = mode == 4 ? 1 : mode == 5 ? 22 + v * 5 : mode == 8 ? 14 + v * 4 : 7 + v * 3;
            var waveform = audio.Wave;
            for (int j = 0; j < m; j++)
            {
                var path = new StreamGeometry();
                using (var c = path.Open())
                {
                    for (int i = 0; i <= 128; i++)
                    {
                        double u = i / 128.0, a = u * tau, level = Level(i / 2), x = w * (.04 + .92 * u),
                               y = cy;
                        if (mode == 9)
                        {
                            x = cx + r * Math.Sin(a * (2 + v) + t) * (.67 + kick * .34);
                            y = cy + r * Math.Sin(a * 3 + t * .73) * (.62 + level * .36) + j;
                        }
                        else if (mode == 8)
                        {
                            x = cx + (x - cx) * (.52 + .47 * j / m);
                            y = h * (.18 + .72 * j / m) - h * .19 * level * Math.Sin(a * .5);
                        }
                        else if (mode == 4)
                            y += h * (demo ? .26 * Math.Sin(a * (2 + v) + t) * level
                                           : .38 * Math.Tanh(waveform[i * 7] * 4 * Layer.Strength / 100));
                        else
                            y += h * Math.Sin(a * .5) *
                                     (.19 * Math.Sin(a * (1 + v * .5) + t + j * .13) +
                                      .1 * Math.Cos(a * 2 - t) + .15 * level) +
                                 h * .14 * (j * 2.0 / m - 1);
                        var point = new Point(x, y);
                        if (i == 0)
                            c.BeginFigure(point, false, false);
                        else
                            c.LineTo(point, true, false);
                    }
                }
                g.PushOpacity(.2 + .79 * (j + 1) / m);
                g.DrawGeometry(null, new Pen(j < m / 3 ? blue : gradient, mode == 4 ? 2.5 : 1.2), path);
                g.Pop();
            }
        }
        g.Pop();
        g = null;
    }
    void Words(int v)
    {
        var now = DateTime.Now;
        double x = w / 2, y = h / 2, unit = Math.Min(w / 3, h);
        var white = Ui.White;
        switch (Layer.Name)
        {
        case "Clock":
            Text(now.ToString(v == 1   ? "hh:mm tt"
                              : v == 2 ? "HH:mm:ss"
                                       : "HH:mm"),
                 x, y * .85, unit * .54, gradient, true);
            Text(now.ToString("dddd, MMMM d"), x, y * 1.55, unit * .16, white);
            break;
        case "Calendar":
            var first = new DateTime(now.Year, now.Month, 1);
            Text(now.ToString("MMMM  yyyy"), x, h * .1, h * .105, mint, true);
            for (int i = 0; i < 7; i++)
                Text("MTWTFSS" [i].ToString(), w * (.2 + i * .1), h * .24, h * .06, white);
            for (int i = 1; i <= DateTime.DaysInMonth(now.Year, now.Month); i++)
            {
                int idx = ((int)first.DayOfWeek + 6) % 7 + i - 1;
                double dx = w * (.2 + (idx % 7) * .1), dy = h * (.35 + .11 * (idx / 7));
                if (i == now.Day)
                    Dot(mint, dx, dy, h * .055);
                Text(i.ToString(), dx, dy, h * .07, i == now.Day ? Ui.Current.OnKey : white, true);
            }
            break;
        case "Lyrics":
            string lyric = demo && data.Lines.Count == 0 ? "Let the light in" : data.Lyric(scene);
            if (v == 1)
            {
                string[] words = lyric.Split(' ');
                double step = w * .94 / words.Length;
                for (int i = 0; i < words.Length; i++)
                    Text(words[i], w * .03 + (i + .5) * step, y + (i % 2 == 0 ? -1 : 1) * unit * .045,
                         Math.Min(unit * .32, step * 1.5 / Math.Max(2, words[i].Length)) *
                             (i % 3 == 0 ? 1.24 : 1),
                         i % 2 == 0 ? mint : white, i % 3 == 0, step);
            }
            else
                Text(lyric, x, y, unit * (v == 2 ? .17 : .24), v == 2 ? mint : white, true);
            break;
        case "Weather":
            Text(data.Weather, x, y * .88, unit * .21, mint, true);
            Text("Weather by Open-Meteo", x, y * 1.4, unit * .12, white);
            break;
        case "System":
            Text("CPU  " + data.Cpu + "%     RAM  " + data.Ram + "%", x, y, unit * .24, gradient, true);
            break;
        case "Storage":
            Text(data.Disk, x, y, unit * .24, gradient, true);
            break;
        case "Notes":
            Text(scene.Note == "" ? "Your note" : scene.Note, x, y, unit * .22, peach, true);
            break;
        default:
            Text(data.Title == "" ? "No active player" : data.Title, x, y * .76, unit * .26, white, true);
            Text(data.Artist, x, y * 1.22, unit * .16, mint);
            if (Layer.Name == "Now playing")
            {
                Line(blue, 3, w * .22, h * .83, w * .78, h * .83);
                Line(mint, 3, w * .22, h * .83, w * (.22 + .56 * data.Position / Math.Max(1, data.Duration)),
                     h * .83);
            }
            break;
        }
    }
}
}
