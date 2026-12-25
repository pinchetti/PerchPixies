using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>What the moment adds on top of a clip.</summary>
    public sealed class Mood
    {
        public double Time, ClipTime, GazeX, GazeY, Lift, Hover, HeadSwing, Blink, Breath = 1; public double Lean, Pull; public bool Still, FaceLeft; public int Look; // Look: 1 when eyes are led by the moment
    }

    /// <summary>Has the body drawn, adds the water, and finishes it on one even pixel grid. Knows nothing about what kind of body it is.</summary>
    public sealed class Painter
    {
        readonly Character c; readonly IBody body; readonly Canvas on = new Canvas(); Part basin;
        public int W, H; public int[] Out = new int[0];
        public Painter(Character c) { this.c = c; body = Bodies.For(c); on.Unit = c.Unit; Zoom = 1; }
        double zoom; int gridW, gridH, gx, gy, way;
        /// <summary>Below 1 he is drawn on fewer art pixels, so he can be small and still keep whole, even pixels.</summary>
        public double Zoom { get { return zoom; } set { zoom = value; gridW = (int)Math.Ceiling(c.CanvasW * zoom); gridH = (int)Math.Ceiling(c.CanvasH * zoom); gx = (int)Math.Round(c.GroundX * zoom); gy = (int)Math.Round(c.GroundY * zoom); } }
        /// <summary>The spot between his feet, in art pixels of the drawn picture.</summary>
        public int GroundX { get { return gx; } } public int GroundY { get { return gy; } }

        /// <summary>Always drawn smoothly, so there is no pixel look to choose.</summary>
        public bool OneLook { get { return body.Smooth; } }
        /// <summary>How far into the clip the last drawing was.</summary>
        public double Now { get { return body.Now; } }
        /// <summary>How long a movement takes from where he is now: leaving takes longer when he has to get up first.</summary>
        public double LengthOf(string clip) { return body.LengthOf(c.Get(clip)); }
        /// <summary>Seconds the last drawing may stay: short when something moves fast, long when he only breathes.</summary>
        public double Gap(string clip, bool near) { return body.Gap(c.Get(clip), near); }

        // What the scene adds: a fountain at his side, and a card for his hands
        public double FountainUp; public int FountainSide = 1, Jet; public Tex Card;

        /// <param name="scale">screen pixels per art pixel</param>
        /// <param name="painted">true for the soft painted look, false for pixel art</param>
        public void Draw(Clip clip, Mood m, int scale, bool painted)
        {
            bool mirror = m.FaceLeft && body.Mirrors; way = m.FaceLeft && !mirror ? -FountainSide : FountainSide; if (body.Smooth) painted = true; int grid = painted ? scale : 1, ss = body.Smooth || painted && scale > 1 ? 1 : 2;
            on.Begin(gridW * grid * ss, gridH * grid * ss, gx * grid * ss, gy * grid * ss, grid * ss * zoom, grid * ss * zoom > 1.7, painted);
            body.Draw(clip, m, on, clip.Name == "hold_up" || clip.Name == "note_out" ? Card : null); Fountain(m);
            // only the part that was drawn on needs finishing; two spare pixels leave room for the outline
            int gw = gridW * grid, gh = gridH * grid, x0 = Math.Max(0, on.X0 / ss - 2), y0 = Math.Max(0, on.Y0 / ss - 2), x1 = Math.Min(gw, on.X1 / ss + 2), y1 = Math.Min(gh, on.Y1 / ss + 2);
            if (on.Drops.Count > 0) { x0 = y0 = 0; x1 = gw; y1 = gh; }
            var small = ss == 1 ? on.Px : Halve(on.Px, on.W, on.H, x0, y0, x1, y1);
            if (!painted) Pixelate(small, gw, gh, x0, y0, x1, y1);
            if (on.Drops.Count > 0) { Rain(small, gw, gh, grid * zoom, gx * grid, gy * grid); on.Drops.Clear(); }
            W = gridW * scale; H = gridH * scale; if (Out.Length != W * H) Out = new int[W * H]; else Array.Clear(Out, 0, Out.Length);
            int k = painted ? 1 : scale;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int v = small[y * gw + x]; if (v == 0) continue; int tx = mirror ? 2 * gx * grid - 1 - x : x; if (tx < 0 || tx >= gw) continue;
                    if (k == 1) Out[y * W + tx] = v; else for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) Out[(y * k + j) * W + tx * k + i] = v;
                }
        }

        void Fountain(Mood m)
        {
            if (FountainUp <= 0.01) return; var f = basin ?? (basin = c.Fountain ?? CodeDrawn.Fountain()); double px = on.Scale; double grow = 1 - Math.Pow(1 - FountainUp, 3);
            var w = Mat.Make(on.Ox, on.Oy, 0, px * way, px) * Mat.Make(f.Ax, 0, 0, f.Sx, f.Sy * grow); on.Piece(f, w, m, 0);
            if (Jet == 0 || grow < .95) return;
            double sx = f.Ax + f.Cx, sy = f.Cy, tx = Jet == 1 ? 2 : c.Mouth[0], ty = Jet == 1 ? c.Crown : c.Mouth[1], top = Math.Min(sy, ty) - (Jet == 1 ? 26 : 9); int n = Jet == 1 ? 46 : 26;
            for (int i = 0; i < n; i++)
            {
                double u = m.Time * (Jet == 1 ? 1.5 : 1.9) + i / (double)n; u -= Math.Floor(u); double wob = Math.Sin(i * 7.3) * (1.2 + u * 2), x = sx + (tx - sx) * u + wob * .6, y = (1 - u) * (1 - u) * sy + 2 * u * (1 - u) * (2 * top - (sy + ty) / 2) + u * u * ty + wob * .4;
                on.Dot(x * way, y, 1.5 + (i % 3) * .4, i % 4 == 0 ? unchecked((int)0xFFECF6FC) : i % 3 == 0 ? unchecked((int)0xFF4684C4) : unchecked((int)0xFF70B6E6));
            }
            if (Jet == 1 || Jet == 2) for (int i = 0; i < (Jet == 1 ? 34 : 9); i++) // splashes thrown off
                {
                    double u = m.Time * 1.7 + i * .37; u -= Math.Floor(u); double a = i * 2.4, v = Jet == 1 ? 30 : 12, x = tx + Math.Cos(a) * v * u, y = ty - Math.Abs(Math.Sin(a)) * v * .7 * u + 42 * u * u;
                    on.Dot(x * way, y, 1.6 * (1 - u * .5), i % 3 == 0 ? unchecked((int)0xFFECF6FC) : unchecked((int)0xFFB0DCF4));
                }
        }
        /// <summary>Water goes on last, so drops stay light and have no dark outline.</summary>
        void Rain(int[] g, int w, int h, double px, double atX, double atY)
        {
            foreach (var d in on.Drops)
            {
                double X = atX + d[0] * px, Y = atY + d[1] * px, R = Math.Max(.7, d[2] * px * .62);
                for (int j = Math.Max(0, (int)(Y - R)); j < Math.Min(h, Y + R); j++) for (int i = Math.Max(0, (int)(X - R)); i < Math.Min(w, X + R); i++) if ((i + .5 - X) * (i + .5 - X) + (j + .5 - Y) * (j + .5 - Y) <= R * R + .3) g[j * w + i] = (int)d[3];
            }
        }

        int[] half = new int[0];
        int[] Halve(int[] s, int w, int h, int x0, int y0, int x1, int y1)
        {
            int W2 = w / 2, H2 = h / 2; if (half.Length != W2 * H2) half = new int[W2 * H2]; else Array.Clear(half, 0, half.Length);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int i = y * 2 * w + x * 2; uint a = (uint)s[i], b = (uint)s[i + 1], c1 = (uint)s[i + w], d = (uint)s[i + w + 1];
                    if ((a | b | c1 | d) == 0) { half[y * W2 + x] = 0; continue; }
                    uint rb = ((a & 0xFF00FF) + (b & 0xFF00FF) + (c1 & 0xFF00FF) + (d & 0xFF00FF) + 0x20002) >> 2 & 0xFF00FF;
                    uint ag = ((a >> 8 & 0xFF00FF) + (b >> 8 & 0xFF00FF) + (c1 >> 8 & 0xFF00FF) + (d >> 8 & 0xFF00FF) + 0x20002) << 6 & 0xFF00FF00;
                    half[y * W2 + x] = (int)(rb | ag);
                }
            return half;
        }

        int[] solid = new int[0];
        /// <summary>Hard edges, the fixed colours, and a one-pixel dark outline.</summary>
        void Pixelate(int[] g, int w, int h, int x0, int y0, int x1, int y1)
        {
            if (solid.Length != g.Length) solid = new int[g.Length]; else Array.Clear(solid, 0, solid.Length);
            for (int q = y0; q < y1; q++) for (int i = q * w + x0; i < q * w + x1; i++)
            {
                int v = g[i], a = (int)((uint)v >> 24); if (a < 128) { solid[i] = 0; continue; }
                int r = Math.Min(255, (v >> 16 & 255) * 255 / a), gr = Math.Min(255, (v >> 8 & 255) * 255 / a), b = Math.Min(255, (v & 255) * 255 / a);
                solid[i] = c.Palette[c.Nearest[(r >> 3) << 10 | (gr >> 3) << 5 | b >> 3]];
            }
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int i = y * w + x; int v = solid[i];
                    if (v == 0 && ((x > 0 && solid[i - 1] != 0) || (x < w - 1 && solid[i + 1] != 0) || (y > 0 && solid[i - w] != 0) || (y < h - 1 && solid[i + w] != 0))) v = c.Outline;
                    g[i] = v;
                }
        }
    }
}
