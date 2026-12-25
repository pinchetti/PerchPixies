using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using PerchPixies.Core;
using PerchPixies.Shell;

/// Plays a scene with the real brain on a plain background and saves the frames.
/// film.exe folder scene pixelsize [painted [character]]    scenes: glance water walk drop wave note
static class Film
{
    static void Main(string[] a)
    {
        var c = new Character(Path.Combine("characters", a.Length > 4 ? a[4] : "johnny")); var p = new Painter(c); var b = new Brain(new Random(7)) { Length = p.LengthOf, X = 300 }; var mo = new Moment(b, new Random(3)); var i = new BrainIn { CursorDistance = 900, FloorLeft = 90, FloorRight = 510, Hour = 12, Animations = true, WalkSpeed = 34 }; if (c.Idles != null) b.Idles = c.Idles;
        int k = int.Parse(a[2]), W = 600, H = 214, n = 0; string scene = a[1]; bool painted = a.Length > 3; double cx = 560, cy = 20, end = 6; Directory.CreateDirectory(a[0]);
        if (scene == "water") { b.Perform(Nudge.Water); for (double t = 0; t < 297.5; t += .05) b.Tick(.05, i); end = 13; }
        if (scene == "walk") { while (b.Clip != "walk") b.Tick(.05, i); end = 5; }
        for (double t = 0; t < end; t += 1 / 15.0)
        {
            bool cursor = false;
            if (scene == "glance") { cursor = true; cx = 300 + 190 * Math.Cos(t * 1.25); cy = 95 + 70 * Math.Sin(t * 1.9); i.CursorDistance = 60; }
            if (scene == "water" && t > 11 && b.Fountain) b.FountainClicked();
            if (scene == "drop") { i.Dragging = t > .4 && t < 3; i.DragX = 300 + 110 * Math.Sin((t - .4) * 2); i.DragHeight = Math.Min(60, (t - .4) * 90); end = 4.6; }
            if (scene == "wave") { if (n == 8) i.NeedsYou = true; if (n == 62) { i.NeedsYou = false; b.AllDone(); } }
            if (scene == "note") i.NoteOut = t > 1 && t < 5;
            i.CursorX = cx - b.X; i.CursorY = 206 - cy; b.Tick(1 / 15.0, i); var m = mo.Next(t, 1 / 15.0, 1);
            if (scene == "note" && p.Card == null) using (var nb = new Bitmap(138, 90)) { using (var g = Graphics.FromImage(nb)) { g.Clear(Color.FromArgb(249, 236, 214)); using (var f = new Font("Segoe UI", 27, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("water the\nferns", f, Brushes.SaddleBrown, 4, 4); } p.Card = Tex.From(nb); }
            p.Draw(c.Get(b.Clip, b.Look), m, k, painted);
            using (var o = new Bitmap(W * k, H * k)) using (var g = Graphics.FromImage(o))
            {
                g.Clear(Color.FromArgb(0xE4, 0xEE, 0xE8)); using (var ground = new SolidBrush(Color.FromArgb(0xB9, 0xCD, 0xC3))) g.FillRectangle(ground, 0, 206 * k, W * k, 8 * k);
                var h = GCHandle.Alloc(p.Out, GCHandleType.Pinned); using (var f = new Bitmap(p.W, p.H, p.W * 4, PixelFormat.Format32bppPArgb, h.AddrOfPinnedObject())) g.DrawImageUnscaled(f, (int)((b.X - c.GroundX) * k), (int)(-b.Height * k)); h.Free();
                if (cursor) { var at = new[] { new PointF(0, 0), new PointF(0, 17), new PointF(4, 13), new PointF(7, 19), new PointF(10, 18), new PointF(7, 12), new PointF(12, 12) }; for (int q = 0; q < at.Length; q++) at[q] = new PointF((float)(at[q].X + cx) * k, (float)(at[q].Y + cy) * k); g.FillPolygon(Brushes.White, at); g.DrawPolygon(Pens.Black, at); }
                o.Save(Path.Combine(a[0], (n++).ToString("000") + ".png"));
            }
        }
    }
}
