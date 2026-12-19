using System;
using System.Threading;
using System.Runtime.InteropServices;
namespace Neo
{
// Shared-mode render endpoint. Windows delivers the mix at its native sample rate.
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class Endpoints
{
}
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
interface Devices
{
    void Enumerate();
    void Default(int flow, int role, out Endpoint device);
}
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("D666063F-1587-4E43-81F1-B948E807363F")]
interface Endpoint
{
    void Activate(ref Guid type, int context, IntPtr options,
                  [MarshalAs(UnmanagedType.IUnknown)] out object client);
    void Store();
    void Id([MarshalAs(UnmanagedType.LPWStr)] out string id);
}
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
interface Client
{
    void Initialize(int mode, int flags, long duration, long period, IntPtr format, IntPtr session);
    void Size();
    void Latency();
    void Padding();
    void Supports();
    void Format(out IntPtr format);
    void Period();
    void Start();
    void Stop();
    void Reset();
    void Event();
    void Service(ref Guid type, [MarshalAs(UnmanagedType.IUnknown)] out object capture);
}
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
interface Capture
{
    void Read(out IntPtr data, out uint frames, out int flags, IntPtr pos, IntPtr time);
    void Release(uint frames);
    void Available(out uint frames);
}
class Audio
{
    public volatile bool Needed, Exit;
    public volatile string Status = "Standby";
    public volatile float[] Bands = new float[64], Wave = new float[1024];
    const int N = 1024;
    readonly float[] ring = new float[N], real = new float[N], imag = new float[N];
    int cursor;
    public void Run()
    {
        new Thread(Loop) { IsBackground = true, Name = "Neo output mix" }.Start();
    }
    void Loop()
    {
        while (!Exit)
        {
            if (!Needed)
            {
                Status = "Standby";
                Thread.Sleep(250);
                continue;
            }
            try
            {
                Listen();
            }
            catch (Exception e)
            {
                Status = "Retrying audio " + e.HResult.ToString("X");
                Thread.Sleep(1600);
            }
            Bands = new float[64];
            Wave = new float[N];
            Array.Clear(ring, 0, N);
        }
    }
    static void Drop(object o)
    {
        if (o != null)
            Marshal.ReleaseComObject(o);
    }
    void Listen()
    {
        Devices list = (Devices) new Endpoints();
        Endpoint device = null;
        Client client = null;
        Capture capture = null;
        IntPtr fmt = IntPtr.Zero;
        try
        {
            list.Default(0, 1, out device);
            string id;
            device.Id(out id);
            Guid type = typeof(Client).GUID;
            object instance;
            device.Activate(ref type, 23, IntPtr.Zero, out instance);
            client = (Client)instance;
            client.Format(out fmt);
            int channels = Marshal.ReadInt16(fmt, 2), stride = Marshal.ReadInt16(fmt, 12),
                bits = Marshal.ReadInt16(fmt, 14);
            int tag = (ushort)Marshal.ReadInt16(fmt);
            if (tag == 65534)
                tag = Marshal.ReadInt32(fmt, 24);
            if (!(tag == 3 && bits == 32 || tag == 1 && (bits == 16 || bits == 24 || bits == 32)))
                throw new NotSupportedException();
            client.Initialize(0, 0x20000, 1000000, 0, fmt, IntPtr.Zero);
            type = typeof(Capture).GUID;
            client.Service(ref type, out instance);
            capture = (Capture)instance;
            client.Start();
            Status = "System output";
            var buffer = new byte[8192];
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            long check = 0, draw = 0, last = 0;
            while (Needed && !Exit)
            {
                uint frames;
                capture.Available(out frames);
                while (frames > 0)
                {
                    IntPtr data;
                    int flags;
                    capture.Read(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero);
                    try
                    {
                        int count = checked((int)frames * stride);
                        if (buffer.Length < count)
                            buffer = new byte[count];
                        if ((flags & 2) == 0)
                            Marshal.Copy(data, buffer, 0, count);
                        for (int i = 0; i < count; i += stride)
                        {
                            float sample = 0;
                            if ((flags & 2) == 0)
                                for (int j = 0; j < Math.Min(2, channels); j++)
                                {
                                    int k = i + j * bits / 8;
                                    sample += tag == 3     ? BitConverter.ToSingle(buffer, k)
                                              : bits == 16 ? BitConverter.ToInt16(buffer, k) / 32768f
                                              : bits == 32 ? BitConverter.ToInt32(buffer, k) / 2147483648f
                                                           : ((buffer[k] << 8) | (buffer[k + 1] << 16) |
                                                              (buffer[k + 2] << 24)) /
                                                                 2147483648f;
                                }
                            ring[cursor++ & (N - 1)] = sample / Math.Min(2, channels);
                        }
                    }
                    finally
                    {
                        capture.Release(frames);
                    }
                    last = elapsed.ElapsedMilliseconds;
                    capture.Available(out frames);
                }
                long t = elapsed.ElapsedMilliseconds;
                if (t >= draw)
                {
                    if (t - last > 90)
                        Array.Clear(ring, 0, N);
                    Analyze();
                    draw = t + 30;
                }
                if (t >= check)
                {
                    Endpoint now;
                    list.Default(0, 1, out now);
                    string next;
                    try
                    {
                        now.Id(out next);
                    }
                    finally
                    {
                        Drop(now);
                    }
                    if (id != next)
                        break;
                    check = t + 2000;
                }
                Thread.Sleep(10);
            }
            client.Stop();
        }
        finally
        {
            if (fmt != IntPtr.Zero)
                Marshal.FreeCoTaskMem(fmt);
            Drop(capture);
            Drop(client);
            Drop(device);
            Drop(list);
        }
    }
    public void TestTone()
    {
        for (int i = 0; i < N; i++)
            ring[i] = (float)Math.Sin(i * 2 * Math.PI * 16 / N);
        Analyze();
    }
    void Analyze()
    {
        float[] wave = new float[N];
        for (int i = 0, j = 0; i < N; i++)
        {
            wave[i] = ring[(cursor + i) & (N - 1)];
            real[j] = wave[i] * (float)(.5 - .5 * Math.Cos(2 * Math.PI * i / N));
            imag[j] = 0;
            int mask = N / 2;
            while (mask > 0 && (j & mask) != 0)
            {
                j ^= mask;
                mask >>= 1;
            }
            j |= mask;
        }
        for (int step = 2; step <= N; step *= 2)
            for (int b = 0; b < step / 2; b++)
            {
                double a = -2 * Math.PI * b / step;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                for (int i = b; i < N; i += step)
                {
                    int k = i + step / 2;
                    float x = real[k] * c - imag[k] * s, y = real[k] * s + imag[k] * c;
                    real[k] = real[i] - x;
                    imag[k] = imag[i] - y;
                    real[i] += x;
                    imag[i] += y;
                }
            }
        var bins = new float[64];
        for (int i = 0; i < 64; i++)
        {
            int lo = (int)Math.Pow(450, i / 64.0), hi = (int)Math.Pow(450, (i + 1) / 64.0);
            double power = 0;
            for (int k = lo; k < Math.Max(lo + 1, hi); k++)
                power = Math.Max(power, real[k] * real[k] + imag[k] * imag[k]);
            bins[i] =
                (float)Math.Max(Bands[i] * .83, Math.Min(1, Math.Log(1 + Math.Sqrt(power) * .45) / 3.8));
        }
        Wave = wave;
        Bands = bins;
    }
}
}
