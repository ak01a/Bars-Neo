using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class IconMaker
{
    static void Main()
    {
        using (var file = new BinaryWriter(File.Create("build/Neo.ico")))
        {
            int[] sizes = { 16, 32, 48, 64, 128, 256 };
            int offset = 6 + 16 * sizes.Length;
            file.Write((short)0);
            file.Write((short)1);
            file.Write((short)sizes.Length);
            foreach (int s in sizes)
                using (var b = new Bitmap(s, s)) using (var g = Graphics.FromImage(b)) using (
                    var data = new MemoryStream())
                {
                    g.ScaleTransform(s / 100f, s / 100f);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = new GraphicsPath())
                    {
                        for (int i = 0; i < 4; i++)
                            path.AddArc(new[] { 2, 56, 56, 2 }[i], new[] { 2, 2, 56, 56 }[i], 42, 42,
                                        180 + i * 90, 90);
                        path.CloseFigure();
                        g.FillPath(new SolidBrush(Color.FromArgb(19, 26, 36)), path);
                    }
                    for (int i = 0; i < 4; i++)
                        using (var p = new Pen(ColorTranslator.FromHtml(
                                                   new[] { "#55D6C1", "#A3F5C8", "#E9FCAC", "#F2B77B" }[i]),
                                               11))
                        {
                            p.StartCap = p.EndCap = LineCap.Round;
                            int x = 23 + i * 18;
                            g.DrawLine(p, x, new[] { 46, 27, 39, 24 }[i], x, new[] { 69, 57, 74, 53 }[i]);
                        }
                    b.Save(data, ImageFormat.Png);
                    file.Write((byte)s);
                    file.Write((byte)s);
                    file.Write((short)0);
                    file.Write((short)1);
                    file.Write((short)32);
                    file.Write((int)data.Length);
                    file.Write(offset);
                    long pos = file.BaseStream.Position;
                    file.BaseStream.Position = offset;
                    file.Write(data.ToArray());
                    offset += (int)data.Length;
                    file.BaseStream.Position = pos;
                }
        }
    }
}
