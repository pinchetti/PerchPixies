using System;
using System.Collections.Generic;
using System.Linq;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>A flat 2D transform: x' = A x + C y + E, y' = B x + D y + F.</summary>
    public struct Mat
    {
        public double A, B, C, D, E, F;
        public static readonly Mat One = new Mat { A = 1, D = 1 };
        public static Mat Make(double x, double y, double deg, double sx, double sy)
        { double r = deg * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r); return new Mat { A = c * sx, B = s * sx, C = -s * sy, D = c * sy, E = x, F = y }; }
        public static Mat operator *(Mat m, Mat n)
        { return new Mat { A = m.A * n.A + m.C * n.B, B = m.B * n.A + m.D * n.B, C = m.A * n.C + m.C * n.D, D = m.B * n.C + m.D * n.D, E = m.A * n.E + m.C * n.F + m.E, F = m.B * n.E + m.D * n.F + m.F }; }
        public Mat Inverse()
        { double k = 1 / (A * D - B * C); return new Mat { A = D * k, B = -B * k, C = -C * k, D = A * k, E = (C * F - D * E) * k, F = (B * E - A * F) * k }; }
    }

    /// <summary>The picture a pet is painted on, before it is finished: feet at Ox, Oy, in premultiplied colour. Remembers which part was touched, and keeps loose drops for last.</summary>
    public sealed class Canvas
    {
        public int[] Px = new int[0]; public int W, H, X0, Y0, X1, Y1; public double Ox, Oy, Scale;
        /// <summary>Picture dots per art unit in the pieces, and whether they are drawn big enough to need their full detail.</summary>
        public double Unit; public bool Fine;
        /// <summary>True for the soft painted look, false on the way to pixel art.</summary>
        public bool Painted;
        public readonly List<double[]> Drops = new List<double[]>();
        /// <param name="scale">canvas pixels per art unit</param>
        public void Begin(int w, int h, double ox, double oy, double scale, bool fine, bool painted)
        {
            W = w; H = h; Ox = ox; Oy = oy; Scale = scale; Fine = fine; Painted = painted; if (Px.Length != w * h) Px = new int[w * h]; else Array.Clear(Px, 0, Px.Length); X0 = w; Y0 = h; X1 = Y1 = 0;
        }
        public void Dot(double x, double y, double r, int colour) { Drops.Add(new[] { x, y, r, colour }); }
        /// <summary>A card held at a spot on the canvas; low is how far down the card the hands are, 0 to 1.</summary>
        public void Card(Tex card, Mat at, double low) { Piece(new Part { Tex = card, Px = card.W / Unit / 2, Py = card.H / Unit * low }, at, new Mood(), 0); }

        static readonly double[] Sine = Enumerable.Range(0, 4096).Select(i => Math.Sin(i * Math.PI / 2048)).ToArray();
        public static double Clamp(double v, double a, double b) { return v < a ? a : v > b ? b : v; }

        public void Bounds(Mat w, double l, double t, double r, double b, out int x0, out int y0, out int x1, out int y1)
        {
            double[] xs = { w.A * l + w.C * t + w.E, w.A * r + w.C * t + w.E, w.A * l + w.C * b + w.E, w.A * r + w.C * b + w.E }, ys = { w.B * l + w.D * t + w.F, w.B * r + w.D * t + w.F, w.B * l + w.D * b + w.F, w.B * r + w.D * b + w.F };
            x0 = (int)Clamp(xs.Min() - 1, 0, W); x1 = (int)Clamp(xs.Max() + 2, 0, W); y0 = (int)Clamp(ys.Min() - 1, 0, H); y1 = (int)Clamp(ys.Max() + 2, 0, H);
            if (x1 > x0 && y1 > y0) { X0 = Math.Min(X0, x0); Y0 = Math.Min(Y0, y0); X1 = Math.Max(X1, x1); Y1 = Math.Max(Y1, y1); }
        }

        public void Piece(Part p, Mat w, Mood m, double ripple)
        {
            var tex = Fine ? p.Tex : p.Tex.Half; double u = Fine ? Unit : Unit / 2, l = -p.Px, t = -p.Py, r = tex.W / u - p.Px, b = tex.H / u - p.Py, pad = p.Amp > 0 ? p.Amp * 1.5 : 0;
            int x0, y0, x1, y1; Bounds(w, l - pad, t - pad, r + pad, b + pad, out x0, out y0, out x1, out y1);
            var q = w.Inverse(); bool flow = p.Amp > 0; double time = m.Still ? 0 : m.Time, amp = p.Amp * ripple, invLen = flow ? 1 / p.Len : 0;
            double dir = p.Dir * Math.PI / 180, dx = Math.Cos(dir), dy = Math.Sin(dir), k = p.Waves * Math.PI * 2, spin = time * 1.7 - p.Phase;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    double X = q.A * (x + .5) + q.C * (y + .5) + q.E, Y = q.B * (x + .5) + q.D * (y + .5) + q.F;
                    if (flow)
                    {   // roots stay fixed; a wave travels outward and grows towards the ends
                        double along = (X * dx + Y * dy) * invLen; if (along < 0) along = 0; else if (along > 1.2) along = 1.2;
                        double across = (-X * dy + Y * dx) * invLen, push = amp * along * along * Sine[(int)((k * along - spin + across * 1.4) * 651.898647) & 4095];
                        X += dy * push; Y -= dx * push;
                    }
                    int s = Sample(tex, (X + p.Px) * u - .5, (Y + p.Py) * u - .5);
                    if (s != 0) Px[y * W + x] = Over(s, Px[y * W + x]);
                }
        }

        public static int Fade(int c, int a)
        { return ((int)((uint)c >> 24) * a / 255) << 24 | ((c >> 16 & 255) * a / 255) << 16 | ((c >> 8 & 255) * a / 255) << 8 | (c & 255) * a / 255; }
        public static int Over(int s, int d)
        {
            int a = 255 - (int)((uint)s >> 24); if (a == 0 || d == 0) return s;
            uint rb = (uint)(d & 0xFF00FF) * (uint)a + 0x800080, ag = ((uint)d >> 8 & 0xFF00FF) * (uint)a + 0x800080;
            rb = (rb + (rb >> 8 & 0xFF00FF)) >> 8 & 0xFF00FF; ag = (ag + (ag >> 8 & 0xFF00FF)) & 0xFF00FF00;
            return s + (int)(rb | ag);
        }
        public static int Sample(Tex t, double x, double y)
        {
            int ix = (int)(x + 1000) - 1000, iy = (int)(y + 1000) - 1000; if (ix < -1 || iy < -1 || ix >= t.W || iy >= t.H) return 0;
            uint a, b, c, d; if (ix >= 0 && iy >= 0 && ix < t.W - 1 && iy < t.H - 1) { int i = iy * t.W + ix; var p = t.Px; a = (uint)p[i]; b = (uint)p[i + 1]; c = (uint)p[i + t.W]; d = (uint)p[i + t.W + 1]; } else { a = At(t, ix, iy); b = At(t, ix + 1, iy); c = At(t, ix, iy + 1); d = At(t, ix + 1, iy + 1); } if ((a | b | c | d) == 0) return 0;
            uint fx = (uint)((x - ix) * 256), fy = (uint)((y - iy) * 256), w1 = (256 - fx) * (256 - fy) >> 8, w2 = fx * (256 - fy) >> 8, w3 = (256 - fx) * fy >> 8, w4 = 256 - w1 - w2 - w3;
            uint rb = ((a & 0xFF00FF) * w1 + (b & 0xFF00FF) * w2 + (c & 0xFF00FF) * w3 + (d & 0xFF00FF) * w4) >> 8 & 0xFF00FF;
            uint ag = (a >> 8 & 0xFF00FF) * w1 + (b >> 8 & 0xFF00FF) * w2 + (c >> 8 & 0xFF00FF) * w3 + (d >> 8 & 0xFF00FF) * w4 & 0xFF00FF00;
            return (int)(rb | ag);
        }
        static uint At(Tex t, int x, int y) { return x < 0 || y < 0 || x >= t.W || y >= t.H ? 0 : (uint)t.Px[y * t.W + x]; }
    }
}
