using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Collections.Generic;
using Forms = System.Windows.Forms;
namespace Neo
{
static class Shell
{
    public static void Bounds(Window window, Forms.Screen screen, double scale, double x, double y,
                              double width, double height)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var parent = GetParent(handle);
        var p =
            new XY { x = screen.Bounds.Left + (int)(x * scale), y = screen.Bounds.Top + (int)(y * scale) };
        if (parent != IntPtr.Zero)
            ScreenToClient(parent, ref p);
        SetWindowPos(handle, IntPtr.Zero, p.x, p.y, (int)Math.Ceiling(width * scale),
                     (int)Math.Ceiling(height * scale), 0x14);
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")]
    static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms,
                                            out IntPtr ret);
    [DllImport("user32.dll")]
    static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr child);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int n);
    [DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr h, int n, int value);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr order, int x, int y, int w, int ht, uint flags);
    [DllImport("user32.dll")]
    static extern bool ScreenToClient(IntPtr hwnd, ref XY pt);
    [StructLayout(LayoutKind.Sequential)]
    struct XY
    {
        public int x, y;
    }
    public static bool Attach(Window w, Forms.Screen screen)
    {
        IntPtr z = IntPtr.Zero, h = new WindowInteropHelper(w).Handle, desk = FindWindow("Progman", null),
               res;
        if (desk == z)
            return false;
        SendMessageTimeout(desk, 0x52C, new IntPtr(13), new IntPtr(1), 2, 600, out res);
        IntPtr target = z, icons = FindWindowEx(desk, z, "SHELLDLL_DefView", null);
        if (icons != z && FindWindowEx(desk, z, "WorkerW", null) != z)
            target = desk;
        for (IntPtr top = FindWindowEx(z, z, null, null); top != z && target == z;
             top = FindWindowEx(z, top, null, null))
        {
            if (FindWindowEx(top, z, "SHELLDLL_DefView", null) != z)
                target = FindWindowEx(z, top, "WorkerW", null);
        }
        SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80000 | 0x20 | 0x8000000 | 0x80);
        var b = screen.Bounds;
        var pt = new XY { x = b.Left, y = b.Top };
        if (target != z)
        {
            int old = GetWindowLong(h, -16);
            SetWindowLong(h, -16, (old & 0x7fffffff) | 0x40000000);
            SetParent(h, target);
            if (GetParent(h) == target)
            {
                ScreenToClient(target, ref pt);
                return SetWindowPos(h, target == desk ? icons : z, pt.x, pt.y, 1, 1, 0x30);
            }
            SetWindowLong(h, -16, old);
        }
        SetWindowPos(h, new IntPtr(1), pt.x, pt.y, 1, 1, 0x30);
        return false;
    }
}
partial class Studio
{
    Window wall;
    Canvas surface;
    List<Art> live = new List<Art>();
    Island pill;
    DateTime next, forecast;
    bool fallback;
    long last;
    public Forms.Screen Screen
    {
        get {
            var ss = Forms.Screen.AllScreens;
            return ss[Math.Min(ss.Length - 1, Math.Max(0, S.Display))];
        }
    }
    public double Dpi
    {
        get {
            var src = PresentationSource.FromVisual(this);
            return src == null ? 1 : src.CompositionTarget.TransformToDevice.M11;
        }
    }
    void Apply()
    {
        Changed();
        live.Clear();
        if (wall != null)
        {
            wall.Close();
            wall = null;
        }
        fallback = false;
        if (S.Layers.Any(l => l.On))
        {
            wall = Ui.Float();
            surface = new Canvas();
            wall.Content = surface;
            wall.Width = 1;
            wall.Height = 1;
            if (S.Wallpaper && S.Layers.Any(l => l.On && Art.Modes.Contains(l.Name)))
                surface.Background = Ui.Current.Wash;
            foreach (var l in S.Layers.Where(l => l.On).OrderBy(l => Art.Modes.Contains(l.Name) ? 0 : 1))
            {
                var art = new Art(S, l, Sound, Music, false);
                surface.Children.Add(art);
                live.Add(art);
            }
            wall.Show();
            fallback = !Shell.Attach(wall, Screen);
        }
        if (pill != null)
        {
            pill.Dispose();
            pill = null;
        }
        if (S.Island)
        {
            pill = new Island(this);
            pill.Open();
        }
        Reflow();
    }
    void Reflow()
    {
        foreach (var art in live)
        {
            Layer l = art.Layer;
            double w = Screen.Bounds.Width / Dpi, h = Screen.Bounds.Height / Dpi;
            bool wide = Art.Modes.Contains(l.Name);
            art.Width = Math.Min(w, w * (wide ? .58 : .32) * l.Size / 100);
            art.Height = Math.Min(h, h * (wide ? .35 : .24) * l.Size / 100);
            if (S.Wallpaper && wide)
            {
                art.Width = w;
                art.Height = h;
            }
            Canvas.SetLeft(art, Math.Max(0, Math.Min(w - art.Width, w * l.X / 100 - art.Width / 2)));
            Canvas.SetTop(art, Math.Max(0, Math.Min(h - art.Height, h * l.Y / 100 - art.Height / 2)));
        }
        if (wall != null && live.Count > 0)
        {
            double x = live.Min(a => Canvas.GetLeft(a)), y = live.Min(a => Canvas.GetTop(a));
            double width = live.Max(a => Canvas.GetLeft(a) + a.Width) - x,
                   height = live.Max(a => Canvas.GetTop(a) + a.Height) - y;
            foreach (var a in live)
            {
                Canvas.SetLeft(a, Canvas.GetLeft(a) - x);
                Canvas.SetTop(a, Canvas.GetTop(a) - y);
            }
            wall.Width = width;
            wall.Height = height;
            Shell.Bounds(wall, Screen, Dpi, x, y, width, height);
        }
        if (pill != null)
            pill.Position();
    }
    void Tick(object sender, EventArgs args)
    {
        var now = DateTime.Now;
        bool second = now >= next;
        if (second)
        {
            next = now.AddSeconds(1);
            if (now >= forecast)
            {
                forecast = now.AddMinutes(30);
                if (S.Weather != "" && Music.Weather != "Updating…")
                    Music.Forecast(S.Weather);
            }
            if (OnScreen || S.Island || live.Any(a => Art.Info.Contains(a.Layer.Name)))
            {
                Music.Refresh();
                Music.Stats();
            }
            status.Text = fallback ? "Desktop fallback" : Sound.Status;
            if (pill != null)
                pill.Update();
            RefreshShowcase();
        }
        bool visible = OnScreen && previews.Any(x => Art.Modes.Contains(x.Layer.Name));
        Sound.Needed = visible || live.Any(x => Art.Modes.Contains(x.Layer.Name));
        timer.Interval = TimeSpan.FromMilliseconds(Sound.Needed                   ? 1000 / S.Tempo
                                                   : OnScreen && heroWave != null ? 50
                                                   : S.Island                     ? 80
                                                                                  : 350);
        if (OnScreen && Art.Time.ElapsedMilliseconds - last >= 65)
        {
            last = Art.Time.ElapsedMilliseconds;
            foreach (var a in previews)
                if (a.IsVisible && a.ActualHeight > 0)
                {
                    var top = a.TranslatePoint(new Point(0, 0), scroll).Y;
                    if (top < scroll.ActualHeight && top > -a.ActualHeight)
                        a.InvalidateVisual();
                }
        }
        foreach (var a in live)
            if (second || Art.Modes.Contains(a.Layer.Name))
                a.InvalidateVisual();
        if (pill != null)
            pill.Pulse();
        DrawShowcase();
    }
}
}
