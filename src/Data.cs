using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Storage.Streams;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
namespace Neo
{
public class Layer
{
    public string Name = "Spectrum";
    public bool On;
    public double X = 50, Y = 70, Size = 100, Opacity = 100, Speed = 100, Strength = 100;
    public int Variant;
    public Layer() {}
    public Layer(string id)
    {
        Name = id;
        switch (id)
        {
        case "Clock":
            X = 50;
            Y = 17;
            break;
        case "Calendar":
            X = 82;
            Y = 20;
            break;
        case "Lyrics":
            Y = 48;
            Size = 150;
            break;
        case "System":
        case "Storage":
            X = 18;
            Y = id == "System" ? 16 : 26;
            break;
        case "Weather":
            X = 82;
            Y = 42;
            break;
        case "Now playing":
        case "Track text":
            Y = 88;
            break;
        case "Notes":
            X = 18;
            Y = 45;
            break;
        }
    }
}
public class Scene
{
    public string Label = "Home", Theme = "Mint", Weather = "", LyricFile = "", LyricTrack = "", Note = "";
    public bool Wallpaper = false, Island = false, Clock = true, Hover = true, Hidden = false, Album = true,
                Calendar = true, Tools = false, WeatherPage = false, LyricPage = true, Top = true,
                Progress = true, ShowSeconds = false;
    public int Display, Motion, IslandColor, PageMotion;
    public string Palette = "";
    public string CustomColors = "";
    public bool? LinkIsland;
    [XmlIgnore]
    public bool MatchIsland
    {
        get {
            return LinkIsland ?? (IslandColor == 0);
        }
        set {
            LinkIsland = value;
        }
    }
    public int CloseMotion = -1;
    public bool Shelf, Alerts, Battery, CompactLyrics;
    public List<string> Files = new List<string>();
    public DateTime TimerEnd, LastDrink = DateTime.Now;
    public double Margin = 12, Scale = 100, Offset = 0, Delay = 4, Gain = 100, Tempo = 30, Water = 0,
                  Goal = 2000, Reminder = 0;
    public string Day = "";
    public List<Layer> Layers = new List<Layer>();
    public Layer Get(string name)
    {
        var item = Layers.Find(x => x.Name == name);
        if (item == null)
        {
            item = new Layer(name);
            Layers.Add(item);
        }
        return item;
    }
}
public class Library
{
    public static string Root =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarsNeo");
    public List<Scene> Scenes = new List<Scene>();
    public int Index;
    [XmlIgnore]
    public Scene Current
    {
        get {
            return Scenes[Index];
        }
    }
    public static Library Load()
    {
        var file = Path.Combine(Root, "studio.xml");
        if (File.Exists(file))
            try
            {
                using (var r = File.OpenRead(file))
                {
                    var l = (Library) new XmlSerializer(typeof(Library)).Deserialize(r);
                    if (l.Scenes.Count > 0 && l.Index >= 0 && l.Index < l.Scenes.Count)
                        return l;
                }
            }
            catch
            {
                File.Copy(file, file + "." + DateTime.UtcNow.Ticks + ".bak");
            }
        var fresh = new Library();
        fresh.Scenes.Add(new Scene());
        return fresh;
    }
    public void Save()
    {
        Directory.CreateDirectory(Root);
        string path = Path.Combine(Root, "studio.xml");
        using (var f = File.Create(path + ".tmp")) new XmlSerializer(typeof(Library)).Serialize(f, this);
        if (File.Exists(path))
            File.Replace(path + ".tmp", path, null);
        else
            File.Move(path + ".tmp", path);
    }
    public void Duplicate(string label)
    {
        var x = new XmlSerializer(typeof(Scene));
        using (var m = new MemoryStream())
        {
            x.Serialize(m, Current);
            m.Position = 0;
            var copy = (Scene)x.Deserialize(m);
            copy.Label = label;
            Scenes.Add(copy);
            Index = Scenes.Count - 1;
        }
    }
}
static class Bridge
{
    public static Task<T> AsTask<T>(this Windows.Foundation.IAsyncOperation<T> op)
    {
        var signal = new TaskCompletionSource<T>();
        op.Completed = (sender, status) =>
        {
            try
            {
                signal.TrySetResult(sender.GetResults());
            }
            catch (Exception e)
            {
                signal.TrySetException(e);
            }
        };
        return signal.Task;
    }
}
class Feed
{
    public string Title = "", Artist = "", Weather = "Set coordinates", AudioError = "", LyricsError = "";
    public BitmapSource Cover;
    public bool Playing, Seekable;
    public double Duration;
    double position;
    DateTime sync;
    bool busy;
    public double Position
    {
        get {
            return Math.Max(
                0, Math.Min(Duration, position + (Playing ? (DateTime.UtcNow - sync).TotalSeconds : 0)));
        }
    }
    public string Track
    {
        get {
            return Artist + " / " + Title;
        }
    }
    GlobalSystemMediaTransportControlsSessionManager manager;
    GlobalSystemMediaTransportControlsSession session;
    public async void Refresh()
    {
        if (busy)
            return;
        busy = true;
        try
        {
            if (manager == null)
                manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask();
            var next = manager.GetCurrentSession();
            session = next;
            if (next == null)
            {
                Title = Artist = "";
                Cover = null;
                Playing = Seekable = false;
                Duration = 0;
                return;
            }
            var info = next.GetPlaybackInfo();
            var tl = next.GetTimelineProperties();
            Playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            Duration = tl.EndTime.TotalSeconds;
            Seekable = info.Controls.IsPlaybackPositionEnabled && Duration > 0;
            sync = DateTime.UtcNow;
            position = tl.Position.TotalSeconds +
                       (Playing ? Math.Max(0, (sync - tl.LastUpdatedTime.UtcDateTime).TotalSeconds) : 0);
            var song = await next.TryGetMediaPropertiesAsync().AsTask();
            AudioError = "";
            if (song.Title != Title || song.Artist != Artist)
            {
                Title = song.Title ?? "";
                Artist = song.Artist ?? "";
                Cover = null;
                if (song.Thumbnail != null)
                    try
                    {
                        using (var stream = await song.Thumbnail.OpenReadAsync().AsTask()) using (
                            var reader = new DataReader(stream))
                        {
                            if (stream.Size > 8000000)
                                return;
                            var bytes = new byte[await reader.LoadAsync((uint)stream.Size).AsTask()];
                            reader.ReadBytes(bytes);
                            var input = new MemoryStream(bytes);
                            var img = new BitmapImage();
                            img.BeginInit();
                            img.DecodePixelWidth = 112;
                            img.CacheOption = BitmapCacheOption.OnLoad;
                            img.StreamSource = input;
                            img.EndInit();
                            img.Freeze();
                            Cover = img;
                        }
                    }
                    catch
                    {
                    }
            }
        }
        catch
        {
            manager = null;
            session = null;
            Title = Artist = "";
            Cover = null;
            Duration = 0;
            Playing = Seekable = false;
            AudioError = "Media session unavailable";
        }
        finally
        {
            busy = false;
        }
    }
    public async void Control(int cmd, double fraction = 0)
    {
        var s = session;
        if (s == null)
            return;
        try
        {
            bool ok;
            if (cmd == 0)
                ok = await s.TryTogglePlayPauseAsync().AsTask();
            else if (cmd < 0)
                ok = await s.TrySkipPreviousAsync().AsTask();
            else if (cmd == 1)
                ok = await s.TrySkipNextAsync().AsTask();
            else
            {
                if (!Seekable)
                    return;
                ok = await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(fraction * Duration).Ticks)
                         .AsTask();
                if (ok)
                {
                    position = fraction * Duration;
                    sync = DateTime.UtcNow;
                }
            }
            if (!ok)
                AudioError = "Player declined control";
        }
        catch
        {
            AudioError = "Control unavailable";
        }
    }
    public SortedList<double, string> Lines = new SortedList<double, string>();
    public void Parse(string text)
    {
        Lines.Clear();
        foreach (string row in text.Split('\n'))
        {
            string value = Regex.Replace(row, @"\[[^\]]*\]", "").Trim();
            foreach (Match m in Regex.Matches(row, @"\[(\d+):(\d{1,2}(?:\.\d+)?)\]"))
                Lines[60 * double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) +
                      double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)] = value;
        }
    }
    public void LoadLyrics(Scene s)
    {
        Lines.Clear();
        LyricsError = "";
        if (s.LyricFile == "")
            return;
        try
        {
            Parse(File.ReadAllText(s.LyricFile));
            if (Lines.Count == 0)
                LyricsError = "No timed lines found";
        }
        catch
        {
            LyricsError = "Lyrics file unavailable";
        }
    }
    public string Lyric(Scene s)
    {
        if (Lines.Count == 0)
            return LyricsError == "" ? "Import timed lyrics" : LyricsError;
        if (s.LyricTrack != " / " && Track != s.LyricTrack)
            return "Waiting for linked song";
        double t = Position + s.Offset / 1000;
        for (int i = Lines.Count - 1; i >= 0; i--)
            if (Lines.Keys[i] <= t)
                return Lines.Values[i];
        return "♪";
    }
    public async void Forecast(string coords)
    {
        int id = ++request;
        Weather = "Set coordinates";
        if (string.IsNullOrWhiteSpace(coords))
            return;
        var pair = coords.Split(',');
        double lat, lon;
        var c = CultureInfo.InvariantCulture;
        if (pair.Length != 2 || !double.TryParse(pair[0], NumberStyles.Float, c, out lat) ||
            !double.TryParse(pair[1], NumberStyles.Float, c, out lon) ||
            !(Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180))
        {
            Weather = "Use latitude, longitude";
            return;
        }
        Weather = "Updating…";
        try
        {
            using (var web = new System.Net.WebClient())
            {
                var json = await web.DownloadStringTaskAsync(new Uri(string.Format(
                    c,
                    "https://api.open-meteo.com/v1/" +
                        "forecast?latitude={0}&longitude={1}&current=temperature_2m,wind_speed_10m",
                    lat, lon)));
                dynamic obj =
                    new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(json);
                if (id == request)
                    Weather = obj["current"]["temperature_2m"] + " °C   ·   " +
                              obj["current"]["wind_speed_10m"] + " km/h";
            }
        }
        catch
        {
            if (id == request)
                Weather = "Weather offline";
        }
    }
    int request;
    [DllImport("kernel32")]
    static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
    [DllImport("kernel32")]
    static extern bool GlobalMemoryStatusEx(ref Memory m);
    [StructLayout(LayoutKind.Sequential)]
    struct Memory
    {
        public uint length, load;
        public ulong a, b, c, d, e, f, g;
    }
    ulong old, rest;
    public int Cpu, Ram;
    public string Disk = "";
    public void Stats()
    {
        ulong i, k, u;
        if (GetSystemTimes(out i, out k, out u) && k + u > old)
        {
            Cpu = (int)(100 - 100 * (i - rest) / (k + u - old));
            old = k + u;
            rest = i;
        }
        var m = new Memory { length = 64 };
        if (GlobalMemoryStatusEx(ref m))
            Ram = (int)m.load;
        try
        {
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
            Disk = d.Name.Substring(0, 2) + "    " + d.AvailableFreeSpace / 1073741824 + " GB free";
        }
        catch
        {
            Disk = "Offline";
        }
    }
}
}
