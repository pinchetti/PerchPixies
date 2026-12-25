using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using PerchPixies.Shell;

/// Draws clips to files on a plain background: draw.exe out.png columns scale painted|pixel clip[@time[:gx,gy]] ...
static class DrawTool
{
    static Tex Note() { using (var b = new Bitmap(138, 90)) { using (var g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(249, 236, 214)); using (var f = new Font("Segoe UI", 28, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("made-up\nnote", f, Brushes.SaddleBrown, 6, 4); } return Tex.From(b); } }
    static void Main(string[] a)
    {
        var c = new Character(@"characters\johnny"); var p = new Painter(c); int cols = int.Parse(a[1]); var zk = a[2].Split('x'); int k = int.Parse(zk[0]); if (zk.Length > 1) p.Zoom = double.Parse(zk[1]); bool painted = a[3] == "painted";
        int n = a.Length - 4, rows = (n + cols - 1) / cols, w = (int)Math.Ceiling(c.CanvasW * p.Zoom) * k, h = (int)Math.Ceiling(c.CanvasH * p.Zoom) * k;
        using (var b = new Bitmap(w * cols, h * rows, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Color.FromArgb(0xEE, 0xF3, 0xEE));
            for (int i = 0; i < n; i++)
            {
                var plus = a[i + 4].Split('+'); string extra = plus.Length > 1 ? plus[1] : ""; var s = plus[0].Split('@');
                p.FountainUp = extra.Contains("f") ? 1 : 0; p.FountainSide = extra.Contains("b") ? -1 : 1; p.Jet = extra.Contains("1") ? 1 : extra.Contains("2") ? 2 : 0; p.CardSpot = s[0]; p.Card = extra.Contains("c") ? Note() : null; double t = 0.5, gx = 0, gy = 0; int look = 0;
                if (s.Length > 1) { var q = s[1].Split(':'); t = double.Parse(q[0]); if (q.Length > 1) { var z = q[1].Split(','); gx = double.Parse(z[0]); gy = double.Parse(z[1]); look = 1; } }
                p.Draw(c.Get(s[0]), new Mood { Time = t, ClipTime = t, GazeX = gx, GazeY = gy, Look = look }, k, painted);
                var hd = GCHandle.Alloc(p.Out, GCHandleType.Pinned);
                using (var f = new Bitmap(p.W, p.H, p.W * 4, PixelFormat.Format32bppPArgb, hd.AddrOfPinnedObject())) g.DrawImage(f, new Rectangle(i % cols * w, i / cols * h, w, h));
                hd.Free();
            }
            b.Save(a[0]);
        }
    }
}
