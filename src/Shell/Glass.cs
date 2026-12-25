using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>
    /// What a blow against the screen looks like: a small crushed circle with cracks running out of it, and a short jolt (REQ-064).
    /// Nobody's windows move. For a third of a second a picture of the screen is held in front of the real one and shaken; it stays in memory and is then thrown away.
    /// Both windows are scenery: clicks go straight through them.
    /// </summary>
    sealed class Glass : IDisposable
    {
        public const double Shake = .34, Whole = 2.6, Gone = 3.5; const double Spread = .11;
        readonly Layered crack = new Layered(true), photo = new Layered(true); Bitmap pane; Rectangle screen; Point at; double since = -1, reach, shown = -1; int seed; bool shaking;
        /// <summary>How the screen's picture is taken. The tests, which have no screen to photograph, hand in their own.</summary>
        public Func<Layered, Rectangle, bool> Picture = (l, r) => l.Photograph(r);
        public bool Shaking { get { return shaking; } }
        public bool Showing { get { return crack.Visible || photo.Visible; } }
        /// <summary>How far the jolt has moved everything just now.</summary>
        public Point Jolt { get; private set; }

        public void Strike(Point where, double size, Rectangle screen, bool shake, double now)
        {
            Clear(); this.screen = screen; at = where; reach = size; since = now; seed = where.X * 31 + (int)(now * 1000); shown = -1;
            if (shake && Picture(photo, screen)) { photo.Show(); shaking = true; } Tick(now);
        }
        /// <summary>The jolt dies away quickly: strongest at once, still by the end.</summary>
        public static Point JoltAt(double t, double most)
        { if (t < 0 || t >= Shake) return Point.Empty; double left = Math.Pow(1 - t / Shake, 1.6) * most; return new Point((int)Math.Round(Math.Cos(t * 71) * left), (int)Math.Round(Math.Sin(t * 97 + 1.2) * left * .8)); }

        public void Tick(double now)
        {
            if (since < 0) return; double t = now - since; if (t >= Gone || t < 0) { Clear(); return; }
            if (shaking) { if (t >= Shake) { shaking = false; Jolt = Point.Empty; photo.Drop(); } else { Jolt = JoltAt(t, Math.Max(4, reach * .1)); photo.Shift(screen.X + Jolt.X, screen.Y + Jolt.Y); } }
            double grown = Math.Min(1, .35 + t / Spread * .65), alpha = t < Whole ? 1 : 1 - (t - Whole) / (Gone - Whole), key = grown < 1 ? grown : 1 + alpha; if (key == shown && Jolt.IsEmpty) return;
            if (pane == null || grown != Math.Min(1, shown < 0 ? 0 : shown)) { if (pane != null) pane.Dispose(); pane = Draw(reach, grown, seed); } shown = key;
            crack.Put(pane, at.X - pane.Width / 2 + Jolt.X, at.Y - pane.Height / 2 + Jolt.Y, (byte)(255 * alpha)); if (!crack.Visible) crack.Show();
        }
        public void StayOnTop() { crack.StayOnTop(); }
        public void Clear() { since = -1; shaking = false; Jolt = Point.Empty; if (photo.Visible) photo.Drop(); if (crack.Visible) crack.Hide(); if (pane != null) { pane.Dispose(); pane = null; } }
        public void Dispose() { Clear(); crack.Dispose(); photo.Dispose(); }

        /// <summary>One broken pane. grown runs from 0 to 1 as the cracks shoot outwards.</summary>
        public static Bitmap Draw(double reach, double grown, int seed)
        {
            var r = new Random(seed); int n = 2 * (int)Math.Ceiling(reach) + 8; float c = n / 2f, u = (float)Math.Max(.8, reach / 85); const int Rays = 12, Steps = 6; var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb); var rays = new List<PointF[]>(); var twigs = new List<PointF[]>(); double hub = reach * .12;
            for (int i = 0; i < Rays; i++)
            {
                double a = (i + (r.NextDouble() - .5) * .65) * Math.PI * 2 / Rays, len = reach * (i % 3 == 0 && r.NextDouble() < .75 || r.NextDouble() < .15 ? .82 + .18 * r.NextDouble() : .36 + .38 * r.NextDouble()); var p = new PointF[Steps + 1];
                for (int s = 0; s <= Steps; s++) { double d = hub + (len - hub) * s / Steps, w = a + (s == 0 ? 0 : (r.NextDouble() - .5) * .2); p[s] = new PointF((float)(c + Math.Cos(w) * d), (float)(c + Math.Sin(w) * d)); } rays.Add(p);
                for (int k = 0; k < 2; k++) { int s = 2 + r.Next(3); double w = a + (r.Next(2) == 0 ? -1 : 1) * (.45 + .4 * r.NextDouble()), l = len * (.14 + .16 * r.NextDouble()); twigs.Add(new[] { p[s], new PointF((float)(p[s].X + Math.Cos(w) * l), (float)(p[s].Y + Math.Sin(w) * l)) }); }
            }
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; int upTo = Math.Max(1, (int)Math.Round(Steps * grown)); var rings = new List<PointF[]>();
                for (int i = 0; i < Rays; i++)
                {   // splinters between the rays catch the light differently
                    var p = rays[i]; var q = rays[(i + 1) % Rays]; foreach (int s in new[] { 1, 2, 4 }) { double there = r.NextDouble(), dx = r.NextDouble() - .5, dy = r.NextDouble() - .5; var tint = Color.FromArgb(12 + r.Next(46), r.Next(3) == 0 ? Color.Black : Color.White); if (s > upTo || there >= (s == 1 ? 1 : .6)) continue; rings.Add(new[] { p[s], new PointF((p[s].X + q[s].X) / 2 + (float)(dx * reach * .05), (p[s].Y + q[s].Y) / 2 + (float)(dy * reach * .05)), q[s] }); using (var f = new SolidBrush(tint)) g.FillPolygon(f, new[] { p[s - 1], p[s], q[s], q[s - 1] }); }
                }
                using (var dark = new Pen(Color.FromArgb(170, 14, 18, 24), 3.1f * u) { LineJoin = LineJoin.Bevel }) using (var lit = new Pen(Color.FromArgb(240, 246, 250, 255), 1.35f * u) { LineJoin = LineJoin.Bevel }) using (var thin = new Pen(Color.FromArgb(200, 240, 246, 255), .8f * u)) using (var thinDark = new Pen(Color.FromArgb(120, 14, 18, 24), 1.9f * u))
                {   // each crack is a bright edge with a dark one beside it, so it shows on a white page and on a black one
                    var most = rays.Select(p => p.Take(upTo + 1).ToArray()).ToList(); var small = rings.Concat(grown < .9 ? new List<PointF[]>() : twigs).ToList(); foreach (var p in small) g.DrawLines(thinDark, p); foreach (var p in most) g.DrawLines(dark, p); foreach (var p in small) g.DrawLines(thin, p); foreach (var p in most) g.DrawLines(lit, p);
                    float h = (float)hub; using (var frost = new SolidBrush(Color.FromArgb(190, 226, 234, 242))) g.FillEllipse(frost, c - h, c - h, 2 * h, 2 * h); for (int i = 0; i < 14; i++) { double a = r.NextDouble() * 6.3, d = h * r.NextDouble(), e = a + 1 + r.NextDouble() * 3; g.DrawLine(thinDark, (float)(c + Math.Cos(a) * d), (float)(c + Math.Sin(a) * d), (float)(c + Math.Cos(e) * h), (float)(c + Math.Sin(e) * h)); } g.DrawEllipse(dark, c - h, c - h, 2 * h, 2 * h); g.DrawEllipse(lit, c - h, c - h, 2 * h, 2 * h);
                }
            }
            return b;
        }
    }
}
