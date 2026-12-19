using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace Neo
{
// A surface palette and an independent three-stop spectrum for each profile.
sealed class Skin
{
    public readonly string Id, Name;
    public readonly Brush Base, Side, Card, Control, Rule, Text, Muted, Key, OnKey;
    public readonly Brush[] Spectrum;
    public readonly bool Light;
    public Skin(string id, string name, string values, bool light = false)
    {
        Id = id;
        Name = name;
        Light = light;
        var c = values.Split(' ').Select(x => Art.Ink("#" + x)).ToArray();
        Base = c[0];
        Side = c[1];
        Card = c[2];
        Control = c[3];
        Rule = c[4];
        Text = c[5];
        Muted = c[6];
        Key = c[7];
        OnKey = c[8];
        Spectrum = c.Skip(9).ToArray();
    }
    public static readonly Skin[] All = {
        new Skin("Mint", "Mint",
                 "0E1318 11191F 172128 223138 2C3C43 F1F8F6 9FB3B8 70E4C1 08231E 56A5E6 6EE7C6 DBF9A4"),
        new Skin("Iris", "Iris",
                 "13111E 191625 211E31 302B44 39334D F6F3FF B1ACC9 C5AAFF 26183F 7886FF C6A0FF FF93CB"),
        new Skin("Ember", "Ember",
                 "191314 201819 2A1F20 392A2B 463334 FFF5EB C7ADAA FFA579 351508 E95478 FF9869 FFE4A2"),
        new Skin("Ice", "Glacier",
                 "0A1220 0E192B 152338 213450 294060 ECF7FF A6BED6 83CDFF 07243C 6089FF 6DD1FF A2FFE8"),
        new Skin("Paper", "Minimalist",
                 "101010 161616 1C1C1C 2A2A2A 343434 FAFAFA ADADAD F2F2F2 141414 848484 D8D8D8 FFFFFF"),
        new Skin("Dusk", "Dusk",
                 "100E20 18152A 211D35 302847 403557 FBF4FF C5B7D8 F7B1EA 35172D 7552FF F895DE FFB273"),
        new Skin("Linen", "Linen",
                 "F6F4EE EDEBE2 FFFEF9 EAE7DC DBD7C9 232A26 61675C 166657 FFFFFF 266485 167B65 AD752F", true),
        new Skin("Rose", "Rose",
                 "FBF5F7 F4EAF0 FFFDFE F4E6ED E6D4DE 391D31 74596D 9C3266 FFFFFF 8651BE BD417B C45B31", true),
        new Skin("Cloud", "Cloud",
                 "F2F6FB E9EFF7 FFFFFF E5EDF8 D3DEED 15243E 516580 265DB9 FFFFFF 5C49C7 2873CA 038A85", true)
    };
    public static Skin Find(string id)
    {
        return Array.Find(All, x => x.Id == id) ?? All[0];
    }
    public static Color ColorOf(Brush b)
    {
        return ((SolidColorBrush)b).Color;
    }
    public static SolidColorBrush Mix(Brush from, Brush to, double amount)
    {
        var x = ColorOf(from);
        var y = ColorOf(to);
        var b = new SolidColorBrush(Color.FromRgb((byte)(x.R + (y.R - x.R) * amount),
                                                  (byte)(x.G + (y.G - x.G) * amount),
                                                  (byte)(x.B + (y.B - x.B) * amount)));
        b.Freeze();
        return b;
    }
    public static LinearGradientBrush Blend(Brush from, Brush to, double angle = 0)
    {
        var b = new LinearGradientBrush(ColorOf(from), ColorOf(to), angle);
        b.Freeze();
        return b;
    }
    public Brush Wash
    {
        get {
            return Blend(Mix(Card, Spectrum[0], Light? .11: .18), Mix(Card, Spectrum[1], Light? .12: .13),
                         -22);
        }
    }
    public Brush Preview
    {
        get {
            return Blend(Mix(Card, Spectrum[0], Light? .045: .07), Mix(Card, Spectrum[1], Light? .025: .04),
                         35);
        }
    }
    public static string Hex(Brush b)
    {
        return "#" + ColorOf(b).ToString().Substring(3);
    }
    public static bool Valid(string value)
    {
        return value != null && value.Length == 7 &&
               System.Text.RegularExpressions.Regex.IsMatch(value, @"^#[0-9A-Fa-f]{6}$");
    }
    public static Brush[] Wave(Scene scene)
    {
        if (scene.Palette == "Custom")
        {
            var parts = (scene.CustomColors ?? "").Split(' ');
            if (parts.Length == 3 && parts.All(Valid))
                return parts
                    .Select(x => (Brush) new SolidColorBrush((Color)ColorConverter.ConvertFromString(x)))
                    .ToArray();
        }
        return Find(string.IsNullOrEmpty(scene.Palette) || scene.Palette == "Custom" ? scene.Theme
                                                                                     : scene.Palette)
            .Spectrum;
    }
}
partial class Studio
{
    DockPanel layout, rail;
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int value, int length);
    void PaintStudio()
    {
        var skin = Skin.Find(S.Theme);
        Ui.Current = skin;
        Ui.Back = skin.Base;
        Ui.Panel = skin.Card;
        Ui.Tile = skin.Control;
        Ui.Dim = skin.Muted;
        Ui.White = skin.Text;
        Ui.Accent = skin.Key;
        layout.Background = Background = skin.Base;
        Foreground = skin.Text;
        rail.Background = skin.Side;
        status.Foreground = skin.Muted;
        int dark = skin.Light ? 0 : 1;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
            DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
        Trim.Scroll(scroll);
    }
    void Choose(Skin skin)
    {
        S.Theme = skin.Id;
        PaintStudio();
        Apply();
        Page();
    }
    static StackPanel Swatches(Skin skin, double size)
    {
        var dots = Ui.Flow();
        foreach (var tint in skin.Spectrum)
            dots.Children.Add(
                new Ellipse { Width = size, Height = size, Fill = tint, Margin = new Thickness(0, 0, 4, 0) });
        return dots;
    }
    Button ThemeLink()
    {
        var b = Ui.Btn("", () => Navigate("Themes"));
        var label = Ui.Label(Ui.Current.Name, 13, Ui.White, true);
        label.Margin = new Thickness(6, 0, 4, 0);
        b.Content = Ui.Flow(Swatches(Ui.Current, 10), label);
        b.ToolTip = "Change theme";
        AutomationProperties.SetName(b, "Change theme");
        return b;
    }
    void EditSpectrum()
    {
        var parts = (S.CustomColors ?? "").Split(' ');
        if (parts.Length != 3 || !parts.All(Skin.Valid))
            parts = Skin.Wave(S).Select(Skin.Hex).ToArray();
        var panel = new StackPanel();
        var label = Ui.Label(S.Palette == "Custom" ? "Custom palette   ·   Active" : "Custom palette", 15,
                             Ui.White, true);
        panel.Children.Add(label);
        var fill = Ui.Box(null, null, 0, 4);
        fill.Height = 8;
        fill.Margin = new Thickness(0, 12, 0, 12);
        panel.Children.Add(fill);
        var row = new WrapPanel();
        var fields = new TextBox[3];
        var chips = new Button[3];
        var invalid = Ui.Label("Enter three six-digit hex colors, such as #58A6FF.", 12, Ui.Dim);
        var saveColor = Ui.Btn("Use colors",
                               () =>
                               {
                                   S.CustomColors =
                                       string.Join(" ", fields.Select(f => f.Text.Trim().ToUpperInvariant()));
                                   S.Palette = "Custom";
                                   Apply();
                                   Page();
                               },
                               true);
        Action refresh = () =>
        {
            var values = fields.Select(f => f.Text.Trim()).ToArray();
            bool valid = values.All(Skin.Valid);
            saveColor.IsEnabled = valid;
            saveColor.Opacity = valid ? 1 : .45;
            invalid.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
            if (!valid)
                return;
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            for (int i = 0; i < 3; i++)
            {
                var color = (Color)ColorConverter.ConvertFromString(values[i]);
                chips[i].Background = new SolidColorBrush(color);
                brush.GradientStops.Add(new GradientStop(color, i * .5));
            }
            fill.Background = brush;
        };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var field = Ui.Field(parts[i]);
            fields[i] = field;
            field.Width = 91;
            field.MinWidth = 80;
            field.MaxLength = 7;
            field.FontSize = 13;
            var name = new[] { "Start", "Middle", "End" }[i];
            AutomationProperties.SetName(field, name + " hex color");
            var chip = Ui.Btn("", () =>
                                  {
                                      using (var dialog = new System.Windows.Forms.ColorDialog())
                                      {
                                          dialog.FullOpen = true;
                                          dialog.Color = System.Drawing.ColorTranslator.FromHtml(
                                              Skin.Valid(field.Text) ? field.Text : parts[index]);
                                          if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                                              field.Text =
                                                  String.Format("#{0:X2}{1:X2}{2:X2}", dialog.Color.R,
                                                                dialog.Color.G, dialog.Color.B);
                                      }
                                  });
            chip.ToolTip = name + " color";
            AutomationProperties.SetName(chip, name + " color picker");
            chip.Padding = new Thickness(0);
            chip.Width = chip.Height = 26;
            chips[i] = chip;
            row.Children.Add(Ui.Flow(chip, field));
            field.TextChanged += (o, e) => refresh();
        }
        row.Children.Add(saveColor);
        panel.Children.Add(row);
        panel.Children.Add(invalid);
        refresh();
        var card = Ui.Box(panel, Ui.Panel);
        card.Margin = new Thickness(0, 12, 0, 2);
        body.Children.Add(card);
    }
    void Themes()
    {
        Hint("Choose a look for " + S.Label + ". Your profile remembers the selection.");
        var grid = new UniformGrid { Columns = 3, Margin = new Thickness(-5, 9, -5, 0) };
        grid.SizeChanged += (o, e) => grid.Columns = Math.Max(2, Math.Min(5, (int)(grid.ActualWidth / 210)));
        foreach (var skin in Skin.All)
        {
            bool on = skin == Ui.Current;
            var stages = new StackPanel();
            var sample = new Grid { Height = 85, ClipToBounds = true };
            var line = new Silk(skin.Spectrum, null) { Phase = Array.IndexOf(Skin.All, skin) * .66 };
            sample.Children.Add(line);
            var bar = Ui.Row(Ui.Label(skin.Name, 14, skin.Text, true), Swatches(skin, 10));
            bar.Margin = new Thickness(14, 5, 11, 13);
            stages.Children.Add(sample);
            stages.Children.Add(bar);
            var frame = Ui.Box(stages, skin.Card, 0, 15);
            frame.BorderBrush = on ? Ui.Accent : Ui.Current.Rule;
            frame.BorderThickness = new Thickness(on ? 2 : 1);
            var b = Ui.Btn("", () => Choose(skin));
            b.Background = Brushes.Transparent;
            b.Margin = new Thickness(5);
            b.Padding = new Thickness(0);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            frame.SetBinding(WidthProperty, new System.Windows.Data.Binding("ActualWidth") { Source = b });
            if (on)
            {
                var check = Ui.Box(Ui.Label("✓", 12, skin.OnKey, true), skin.Key, 0, 12);
                check.Width = check.Height = 23;
                ((TextBlock)check.Child).TextAlignment = TextAlignment.Center;
                check.HorizontalAlignment = HorizontalAlignment.Right;
                check.VerticalAlignment = VerticalAlignment.Top;
                check.Margin = new Thickness(9);
                sample.Children.Add(check);
            }
            b.Content = frame;
            AutomationProperties.SetName(b, skin.Name + (on ? ", selected" : ""));
            grid.Children.Add(b);
        }
        body.Children.Add(grid);
        Heading("Visualizer colors");
        Toggle("Follow the studio theme", string.IsNullOrEmpty(S.Palette),
               link => S.Palette = link ? "" : S.Theme);
        if (!string.IsNullOrEmpty(S.Palette))
        {
            var options = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var skin in Skin.All)
            {
                var button = Ui.Btn("", () =>
                                        {
                                            S.Palette = skin.Id;
                                            Apply();
                                            Page();
                                        });
                button.Content = Ui.Flow(Swatches(skin, 12), Ui.Label("  " + skin.Name, 13, Ui.White));
                button.Background = skin.Id == S.Palette ? Skin.Mix(Ui.Panel, Ui.Accent, .22) : Ui.Tile;
                AutomationProperties.SetName(button, skin.Name + " visualizer palette");
                options.Children.Add(button);
            }
            body.Children.Add(options);
            EditSpectrum();
        }
        Heading("Dynamic Island");
        Toggle("Match studio colors", S.MatchIsland, v => S.MatchIsland = v);
        if (!S.MatchIsland)
            Pick("Island finish", new[] { "Graphite", "Ocean", "Plum" }, S.IslandColor,
                 i => S.IslandColor = i);
    }
}
}
