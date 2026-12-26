using System; using System.Diagnostics; using System.Drawing; using System.Drawing.Imaging; using System.Globalization; using System.IO; using System.Linq; using System.Runtime.InteropServices; using PerchPixies.Core; using PerchPixies.Shell;
/// <summary>Plays clips one after another on a plain background and sends raw frames to ffmpeg. reel.exe character pixels-per-unit fps clip:seconds[:left|:gaze|:drag] ... (drag: carried right, held still, carried left, held still) > frames</summary>
static class Reel
{
    static void Main(string[] a)
    {
        var c = new Character(Path.Combine("characters", a[0])); double s = double.Parse(a[1], CultureInfo.InvariantCulture); int fps = int.Parse(a[2]), k = (int)Math.Ceiling(s); var p = new Painter(c) { Zoom = s / k }; var o = Console.OpenStandardOutput(); double t = 0; var w = new Stopwatch(); int n = 0;
        foreach (var part in a.Skip(3))
        {
            var q = part.Split(':'); double len = double.Parse(q[1], CultureInfo.InvariantCulture); var clip = c.Get(q[0]);
            for (double u = 0; u < len; u += 1.0 / fps, t += 1.0 / fps)
            {
                var m = new Mood { Time = t, ClipTime = u, Blink = t % 3.7 < .1 ? 1 : 0, FaceLeft = q.Contains("left") }; if (q.Contains("gaze")) { m.Look = 1; double g = u / len * Math.PI * 2; m.GazeX = Math.Sin(g) * .9; m.GazeY = -Math.Cos(g) * .9; } if (q.Contains("drag")) { double g = u / len; m.Pull = g < .35 ? 160 : g < .5 ? 0 : g < .85 ? -160 : 0; }
                w.Start(); p.Draw(clip, m, k, true); w.Stop(); n++; int W = p.W & ~1, H = p.H & ~1;
                using (var b = new Bitmap(W, H, PixelFormat.Format32bppRgb)) using (var gr = Graphics.FromImage(b))
                {
                    gr.Clear(Color.FromArgb(0xE9, 0xF0, 0xEC)); using (var ground = new SolidBrush(Color.FromArgb(0xC3, 0xD4, 0xCB))) gr.FillRectangle(ground, 0, p.GroundY * k, W, H);
                    var hd = GCHandle.Alloc(p.Out, GCHandleType.Pinned); using (var f = new Bitmap(p.W, p.H, p.W * 4, PixelFormat.Format32bppPArgb, hd.AddrOfPinnedObject())) gr.DrawImageUnscaled(f, 0, 0); hd.Free();
                    if (clip.WordsAt(u) != null) using (var fo = new Font("Segoe UI", 8.5f * (float)s, FontStyle.Regular, GraphicsUnit.Pixel)) { gr.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; gr.DrawString(clip.WordsAt(u), fo, Brushes.SaddleBrown, new RectangleF(0, 3 * (float)s, W, 30 * (float)s), new StringFormat { Alignment = StringAlignment.Center }); }
                    var d = b.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var by = new byte[W * H * 4]; Marshal.Copy(d.Scan0, by, 0, by.Length); b.UnlockBits(d); o.Write(by, 0, by.Length);
                }
            }
        }
        Console.Error.WriteLine((p.W & ~1) + "x" + (p.H & ~1) + ", " + n + " frames, " + (w.Elapsed.TotalMilliseconds / n).ToString("0.0") + " ms each");
    }
}
