using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
namespace Neo
{
// Keep Slider's range, keyboard commands and automation peer. Handle the entire rail as a drag target.
sealed class Rail : Slider
{
    public Action<double> Commit;
    public bool Scrubbing { get; private set; }
    public Brush Tint = Ui.Accent;
    double before;
    public Rail(string name)
    {
        AutomationProperties.SetName(this, name);
        Template =
            new ControlTemplate(typeof(Slider)) { VisualTree = new FrameworkElementFactory(typeof(Grid)) };
        Height = 28;
        Cursor = Cursors.Hand;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = true;
        ValueChanged += (o, e) => InvalidateVisual();
        IsEnabledChanged += (o, e) => InvalidateVisual();
        IsKeyboardFocusedChanged += (o, e) => InvalidateVisual();
    }
    public static double Fraction(double x, double width)
    {
        return Math.Max(0, Math.Min(1, (x - 8) / Math.Max(1, width - 16)));
    }
    void Move(double x)
    {
        double target = Minimum + Fraction(x, ActualWidth) * (Maximum - Minimum);
        Value = IsSnapToTickEnabled ? Math.Round(target) : target;
    }
    void BeginScrub(double x)
    {
        before = Value;
        Scrubbing = true;
        Move(x);
        InvalidateVisual();
    }
    void EndScrub(bool commit)
    {
        if (!Scrubbing)
            return;
        Scrubbing = false;
        if (!commit)
            Value = before;
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        InvalidateVisual();
        if (commit && Commit != null)
            Commit(Value);
    }
    public static void Check()
    {
        int count = 0;
        double target = 0;
        var r = new Rail("Seek check") { Minimum = 0, Maximum = 1, Value = .25, Width = 216 };
        r.Measure(new Size(216, 28));
        r.Arrange(new Rect(0, 0, 216, 28));
        r.Commit = x =>
        {
            count++;
            target = x;
        };
        r.BeginScrub(108);
        if (Math.Abs(r.Value - .5) > .001)
            throw new Exception("Rail midpoint");
        r.Move(220);
        r.EndScrub(false);
        if (count != 0 || r.Value != .25 || r.Scrubbing)
            throw new Exception("Cancel seek");
        r.BeginScrub(-20);
        if (r.Value != 0)
            throw new Exception("Rail start");
        r.Move(158);
        r.EndScrub(true);
        r.EndScrub(true);
        if (target != .75 || count != 1 || Fraction(500, 216) != 1)
            throw new Exception("Seek commit");
    }
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (!IsEnabled)
            return;
        e.Handled = true;
        Focus();
        if (CaptureMouse())
            BeginScrub(e.GetPosition(this).X);
    }
    protected override void OnPreviewMouseMove(MouseEventArgs e)
    {
        if (Scrubbing)
        {
            Move(e.GetPosition(this).X);
            e.Handled = true;
        }
    }
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!Scrubbing)
            return;
        e.Handled = true;
        Move(e.GetPosition(this).X);
        EndScrub(true);
    }
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        EndScrub(false);
        base.OnLostMouseCapture(e);
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Scrubbing)
        {
            EndScrub(false);
            e.Handled = true;
            return;
        }
        if (!Scrubbing && Commit != null)
        {
            double v = Value;
            switch (e.Key)
            {
            case Key.Home:
                v = Minimum;
                break;
            case Key.End:
                v = Maximum;
                break;
            case Key.Right:
            case Key.Up:
                v += SmallChange;
                break;
            case Key.Left:
            case Key.Down:
                v -= SmallChange;
                break;
            case Key.PageUp:
                v += LargeChange;
                break;
            case Key.PageDown:
                v -= LargeChange;
                break;
            default:
                base.OnPreviewKeyDown(e);
                return;
            }
            Value = Math.Max(Minimum, Math.Min(Maximum, v));
            Commit(Value);
            e.Handled = true;
            return;
        }
        base.OnPreviewKeyDown(e);
    }
    protected override void OnRender(DrawingContext c)
    {
        var w = ActualWidth;
        var y = ActualHeight / 2;
        if (w < 17)
            return;
        c.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, ActualHeight));
        double x = 8 + (w - 16) * (Value - Minimum) / Math.Max(.0001, Maximum - Minimum);
        c.DrawRoundedRectangle(Skin.Mix(Ui.Current.Rule, Ui.Dim, .23), null, new Rect(8, y - 2, w - 16, 4), 2,
                               2);
        c.DrawRoundedRectangle(IsEnabled ? Tint : Ui.Dim, null, new Rect(8, y - 2, x - 8, 4), 2, 2);
        if (IsEnabled)
        {
            if (IsKeyboardFocused || Scrubbing)
            {
                c.PushOpacity(.23);
                c.DrawEllipse(Tint, null, new Point(x, y), 9, 9);
                c.Pop();
            }
            c.DrawEllipse(Brushes.White, new Pen(Tint, 1.4), new Point(x, y), Scrubbing ? 6 : 5,
                          Scrubbing ? 6 : 5);
        }
    }
}
static class Trim
{
    public static Button Switch(string title, bool value, Action click)
    {
        var b = Ui.Btn("", click);
        b.Background = Brushes.Transparent;
        b.Padding = new Thickness(3);
        b.Margin = new Thickness(0);
        AutomationProperties.SetName(b, title + (value ? ", on" : ", off"));
        var thumb = new Ellipse { Height = 16, Width = 16, Fill = value ? Ui.Current.OnKey : Brushes.White,
                                  HorizontalAlignment =
                                      value ? HorizontalAlignment.Right : HorizontalAlignment.Left };
        var track = Ui.Box(thumb, value ? Ui.Accent : Skin.Mix(Ui.Current.Rule, Ui.Dim, .53), 3, 11);
        track.Width = 40;
        track.Height = 22;
        b.Content = track;
        b.ToolTip = value ? "Turn off" : "Turn on";
        return b;
    }
    public static Button Icon(string name, string path, Action click, double d, Brush background, Brush ink,
                              double size)
    {
        var b = Ui.Btn("", click);
        b.Background = background;
        b.ToolTip = name;
        AutomationProperties.SetName(b, name);
        b.Margin = new Thickness(0);
        b.Width = b.Height = d;
        b.Padding = new Thickness(0);
        var glyph = new Path { Data = Geometry.Parse(path),
                               Stretch = Stretch.Uniform,
                               Width = size,
                               Height = size,
                               Fill = ink,
                               VerticalAlignment = VerticalAlignment.Center,
                               HorizontalAlignment = HorizontalAlignment.Center };
        var disk = Ui.Box(glyph, background, 0, (int)d / 2);
        disk.Width = d;
        disk.Height = d;
        b.Content = disk;
        b.Background = Brushes.Transparent;
        return b;
    }
    public static void Scroll(ScrollViewer viewer)
    {
        var style = new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
        var template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
 <Grid Width='10' Background='Transparent'>
 <Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
 <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinHeight='24'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#465261' CornerRadius='3' Margin='2,3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate>".Replace("#465261", Skin.Mix(Ui.Current.Side, Ui.Dim, .48).ToString()));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        viewer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)] = style;
    }
    public static Border Artwork(double side)
    {
        var image = Ui.Box(null, null, 0, side < 40 ? 8 : 15);
        image.Width = image.Height = side;
        image.Margin = new Thickness(0, 0, side < 40 ? 10 : 14, 0);
        return image;
    }
    public static void Cover(Border box, ImageSource source, bool enabled, Brush tint)
    {
        box.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        if (!enabled)
            return;
        if (source != null)
        {
            var previous = box.Background as ImageBrush;
            if (previous == null || previous.ImageSource != source)
            {
                box.Background = new ImageBrush(source) { Stretch = Stretch.UniformToFill };
                box.Child = null;
            }
            return;
        }
        if (box.Child != null)
            return;
        box.Background =
            new LinearGradientBrush(((SolidColorBrush)tint).Color, Color.FromRgb(58, 94, 151), 55);
        var core = new Grid { Width = box.Width * .7, Height = box.Height * .7 };
        core.Children.Add(new Ellipse { Fill = Art.Ink("#C4192537") });
        core.Children.Add(new Ellipse { Stroke = Art.Ink("#50FFFFFF"), StrokeThickness = 1,
                                        Margin = new Thickness(box.Width * .07) });
        core.Children.Add(new Ellipse { Fill = tint, Margin = new Thickness(box.Width * .24) });
        box.Child = core;
    }
}
}
