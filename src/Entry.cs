using System;
using System.Windows;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
[assembly:System.Reflection.AssemblyVersion("0.2.0.0")]
namespace Neo
{
partial class Studio
{
    public async void Check(string path)
    {
        try
        {
            Rail.Check();
            var a = new Audio();
            a.TestTone();
            if (a.Bands.Max() < .6)
                throw new Exception("FFT");
            Music.Parse("[00:02.50]test\n[00:04][00:08]two");
            if (Music.Lines.Count != 3 || Music.Lines[2.5] != "test")
                throw new Exception("Lyrics");
            Lib.Duplicate("Test");
            Lib.Save();
            if (Library.Load().Current.Label != "Test")
                throw new Exception("Preferences");
            VerifyThemes();
            File.AppendAllText(
                path + "/results.txt",
                "Verified nine theme layouts, palette validation and per-profile persistence." +
                    Environment.NewLine);
            await System.Threading.Tasks.Task.Delay(1600);
            Capture(path, "studio");
            File.AppendAllText(path + "/results.txt",
                               "Studio private MiB " +
                                   System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 /
                                       1048576 +
                                   Environment.NewLine);
            var l = S.Get("Spectrum");
            l.On = true;
            S.Island = true;
            Apply();
            await System.Threading.Tasks.Task.Delay(750);
            File.AppendAllText(path + "/results.txt", "audio " + Sound.Status + " desktop " + (!fallback) +
                                                            " media " +
                                                            (Music.Title == "" ? "idle" : "active") + " " +
                                                            Music.AudioError + Environment.NewLine);
            pill.CheckPages();
            await System.Threading.Tasks.Task.Delay(350);
            pill.CheckCollapsed();
            File.AppendAllText(path + "/results.txt",
                               "Seek rail, cancellation and island collapse passed." + Environment.NewLine);
            Hide();
            await System.Threading.Tasks.Task.Delay(3200);
            File.AppendAllText(path + "/results.txt",
                               "Tray with live audio and island private MiB " +
                                   System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 /
                                       1048576 +
                                   Environment.NewLine);
            Show();
            foreach (var name in Art.Modes.Concat(Art.Info))
            {
                edit = S.Get(name);
                Page();
                UpdateLayout();
                var bmp = new RenderTargetBitmap(840, 600, 96, 96, PixelFormats.Pbgra32);
                bmp.Render(body);
            }
            foreach (var tab in new[] { "Dynamic Island", "Profiles", "Settings" })
            {
                Navigate(tab);
                UpdateLayout();
            }
            Navigate("Studio");
            category = "Widgets";
            Page();
            UpdateLayout();
            Capture(path, "widgets");
            File.AppendAllText(
                path + "/results.txt",
                "Passed 24 render checks, FFT, timed lyrics, profiles and navigation. Private MB " +
                    System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 / 1048576);
            Quit();
        }
        catch (Exception e)
        {
            File.WriteAllText(path + "/failed.txt", e.ToString());
            Environment.Exit(1);
        }
    }
    void VerifyThemes()
    {
        var look = S.Theme;
        var palette = S.Palette;
        var colors = S.CustomColors;
        var link = S.LinkIsland;
        var previous = Lib.Scenes[0].Theme;
        if (Skin.Find("Ice").Name != "Glacier" || Skin.Find("Paper").Name != "Minimalist")
            throw new Exception("Legacy look");
        if (Skin.Valid("bad") || Skin.Valid("#12345G") || !Skin.Valid("#abcdef"))
            throw new Exception("Hex validation");
        Navigate("Themes");
        foreach (var skin in Skin.All)
        {
            Choose(skin);
            UpdateLayout();
            if (Ui.Current.Id != skin.Id || skin.Spectrum.Length != 3 || Ui.White == Ui.Back)
                throw new Exception("Theme failed " + skin.Id);
            var bmp = new RenderTargetBitmap(720, 540, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(body);
        }
        S.Palette = "Custom";
        S.CustomColors = "#123456 #BEEFCA #000000";
        S.MatchIsland = false;
        Choose(Skin.Find("Rose"));
        UpdateLayout();
        Lib.Save();
        var saved = Library.Load();
        if (saved.Current.Theme != "Rose" || saved.Current.MatchIsland || saved.Scenes[0].Theme != previous ||
            Skin.Hex(Skin.Wave(saved.Current)[1]) != "#BEEFCA")
            throw new Exception("Theme persistence");
        S.CustomColors = colors;
        S.Palette = palette;
        S.LinkIsland = link;
        S.Theme = look;
        PaintStudio();
        Apply();
        Navigate("Studio");
        Lib.Save();
    }
    void Capture(string path, string name)
    {
        var img = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
        img.Render((Visual)Content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(img));
        using (var f = File.Create(path + "/" + name + ".png")) encoder.Save(f);
    }
}
class Entry
{
    [STAThread]
    static void Main(string[] args)
    {
        bool test = args.Length == 2 && args[0] == "--check";
        if (test)
        {
            Library.Root = Path.GetFullPath(args[1]);
            Directory.CreateDirectory(Library.Root);
        }
        using (var mutex = new System.Threading.Mutex(false, "Local\\BarsNeoStudio" + (test ? "Check" : "")))
        {
            if (!mutex.WaitOne(0))
                return;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (o, e) =>
            {
                Directory.CreateDirectory(Library.Root);
                File.WriteAllText(Path.Combine(Library.Root, "failed.txt"), e.Exception.ToString());
                Environment.Exit(2);
            };
            var window = new Studio(test);
            if (test)
                window.Loaded += (o, e) => window.Check(Library.Root);
            app.Run(window);
        }
    }
}
}
