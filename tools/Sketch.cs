using System; using System.Drawing; using System.Drawing.Imaging; using System.Globalization; using System.Linq; using System.Runtime.InteropServices; using PerchPixies.Shell;
/// <summary>Draws code-only poses while designing. Usage: sketch.exe out.png columns scale "joint=value joint=value" ... (set DRAWN=taurus for a character other than Virgo)</summary>
static class Sketch
{
    static ICodeDrawn Drawn() { string n = Environment.GetEnvironmentVariable("DRAWN"); return string.IsNullOrEmpty(n) || n == "virgo" ? new Virgo() : Character.Drawing(n); }
    static void Main(string[] a)
    {
        int cols = int.Parse(a[1]); double s = double.Parse(a[2], CultureInfo.InvariantCulture); int w = (int)(204 * s), h = (int)(175 * s), n = a.Length - 3; var v = Drawn(); var at = new Character("characters\\" + (Environment.GetEnvironmentVariable("DRAWN") ?? "virgo")).Ease; double W0 = double.Parse(Environment.GetEnvironmentVariable("WIDE") ?? "204"), H0 = double.Parse(Environment.GetEnvironmentVariable("TALL") ?? "175"); w = (int)(W0 * s); h = (int)(H0 * s); var ink = new Ink(); var px = new int[w * h];
        using (var b = new Bitmap(w * Math.Min(n, cols), h * ((n + cols - 1) / cols))) using (var g = Graphics.FromImage(b))
        {
            g.Clear(Environment.GetEnvironmentVariable("CLEAR") == null ? Color.White : Color.Transparent); for (int i = 0; i < n; i++)
            {
                var p = (double[])at.Clone(); foreach (var q in a[i + 3].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { var z = q.Split('='); p[Joints.Named[z[0]]] = double.Parse(z[1], CultureInfo.InvariantCulture); }
                ink.Begin(w, h, s, W0 * .54 * s, (H0 - 10) * s); var sw = System.Diagnostics.Stopwatch.StartNew(); v.Draw(ink, p, new Trail(), 1); if (i == n - 1) Console.WriteLine(sw.Elapsed.TotalMilliseconds + " ms"); ink.CopyTo(px);
                var hd = GCHandle.Alloc(px, GCHandleType.Pinned); using (var f = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, hd.AddrOfPinnedObject())) g.DrawImage(f, new Rectangle(i % cols * w, i / cols * h, w, h)); hd.Free();
            }
            b.Save(a[0]);
        }
    }
}
