using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

class GenIcon
{
    static Bitmap Render(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            float pad = size * 0.04f;
            RectangleF r = new RectangleF(pad, pad, size - pad * 2, size - pad * 2);
            using (GraphicsPath p = Round(r, size * 0.22f))
            {
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(0x62, 0xB0, 0xFF), Color.FromArgb(0x1F, 0x5F, 0xB4), 55f))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255), Math.Max(1f, size * 0.012f)))
                    g.DrawPath(pen, p);
            }
            // inner chart bars
            float bw = size * 0.115f, gap = size * 0.055f;
            float baseY = size * 0.72f;
            float[] hs = new float[] { 0.20f, 0.32f, 0.44f };
            for (int i = 0; i < 3; i++)
            {
                float h = size * hs[i];
                float x = size * 0.20f + i * (bw + gap);
                RectangleF bar = new RectangleF(x, baseY - h, bw, h);
                using (GraphicsPath p = Round(bar, bw * 0.35f))
                using (SolidBrush b = new SolidBrush(i == 2 ? Color.FromArgb(0xFF, 0xD1, 0x6A) : Color.FromArgb(235, 255, 255, 255)))
                    g.FillPath(b, p);
            }
            // baseline
            using (SolidBrush b = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                g.FillRectangle(b, size * 0.18f, baseY + size * 0.02f, size * 0.55f, Math.Max(1f, size * 0.022f));
        }
        return bmp;
    }

    static GraphicsPath Round(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "app.ico";
        int[] sizes = new int[] { 16, 24, 32, 48, 64, 128 };
        Bitmap master = Render(256);

        MemoryStream[] imgs = new MemoryStream[sizes.Length];
        for (int i = 0; i < sizes.Length; i++)
        {
            using (Bitmap small = new Bitmap(sizes[i], sizes[i], PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(master, new Rectangle(0, 0, sizes[i], sizes[i]));
                }
                imgs[i] = new MemoryStream();
                WriteDib(imgs[i], small);
            }
        }

        using (FileStream fs = new FileStream(outPath, FileMode.Create))
        using (BinaryWriter w = new BinaryWriter(fs))
        {
            w.Write((ushort)0);
            w.Write((ushort)1);
            w.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0);
                w.Write((byte)0);
                w.Write((ushort)1);
                w.Write((ushort)32);
                w.Write((int)imgs[i].Length);
                w.Write((int)offset);
                offset += (int)imgs[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++)
            {
                imgs[i].Position = 0;
                imgs[i].CopyTo(fs);
            }
        }
        Console.WriteLine("icon written: " + outPath + " (" + new FileInfo(outPath).Length + " bytes)");
    }

    static void WriteDib(Stream s, Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        BinaryWriter bw = new BinaryWriter(s);
        bw.Write(40);
        bw.Write(w);
        bw.Write(h * 2);
        bw.Write((ushort)1);
        bw.Write((ushort)32);
        bw.Write(0);
        bw.Write(w * h * 4);
        bw.Write(0); bw.Write(0); bw.Write(0); bw.Write(0);
        for (int y = h - 1; y >= 0; y--)
            for (int x = 0; x < w; x++)
            {
                Color c = bmp.GetPixel(x, y);
                bw.Write(c.B); bw.Write(c.G); bw.Write(c.R); bw.Write(c.A);
            }
        int maskBytes = ((w + 31) / 32) * 4;
        for (int y = 0; y < h; y++)
            for (int i = 0; i < maskBytes; i++) bw.Write((byte)0);
        bw.Flush();
    }
}
