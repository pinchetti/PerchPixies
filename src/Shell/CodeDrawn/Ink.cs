using System;
using System.Collections.Generic;

namespace PerchPixies.Shell
{
    public struct V
    {
        public double X, Y; public V(double x, double y) { X = x; Y = y; }
        public static V operator +(V a, V b) { return new V(a.X + b.X, a.Y + b.Y); }
        public static V operator -(V a, V b) { return new V(a.X - b.X, a.Y - b.Y); }
        public static V operator *(V a, double k) { return new V(a.X * k, a.Y * k); }
        public double Len { get { return Math.Sqrt(X * X + Y * Y); } }
        public V Unit { get { double l = Len; return l < 1e-9 ? new V(0, 1) : new V(X / l, Y / l); } }
        /// <summary>A quarter turn: from "along" to "across".</summary>
        public V Side { get { return new V(-Y, X); } }
        public V Turn(double deg) { double r = deg * Math.PI / 180, c = Math.Cos(r), s = Math.Sin(r); return new V(X * c - Y * s, X * s + Y * c); }
        /// <summary>0 hangs straight down, positive swings towards the way the pet faces.</summary>
        public static V Down(double deg, double len = 1) { double r = deg * Math.PI / 180; return new V(Math.Sin(r) * len, Math.Cos(r) * len); }
        public static V Mix(V a, V b, double t) { return new V(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t); }
    }

    /// <summary>One watercolour: the wash, the colour it pools to in shadow, and the colour where light falls.</summary>
    public sealed class Wash
    {
        public int Base, Shade, Light; public double Form = 7, Depth = .75, Glow = .55, Mottle = .055, Pool = .22, Alpha = 1, Cut = 0; // Cut: 0 a soft wash, 1 hard-edged shadows as in a woodcut
        public Wash(int b, int s, int l) { Base = b; Shade = s; Light = l; }
        public Wash With(double form, double depth, double glow) { return new Wash(Base, Shade, Light) { Form = form, Depth = depth, Glow = glow, Mottle = Mottle, Pool = Pool, Alpha = Alpha, Cut = Cut }; }
        public static Wash Mix(Wash a, Wash b, double t) { return new Wash(Ink.Mix(a.Base, b.Base, t), Ink.Mix(a.Shade, b.Shade, t), Ink.Mix(a.Light, b.Light, t)) { Form = a.Form, Depth = a.Depth, Glow = a.Glow, Mottle = a.Mottle, Pool = a.Pool, Cut = a.Cut }; }
    }

    /// <summary>
    /// Paints shapes the way the painted characters look: a soft wash with shadow on the side away from the light,
    /// pigment that pools at the edges, paper grain, and a pencil line that swells and thins. No pictures involved.
    /// </summary>
    public sealed class Ink
    {
        public int W, H; public float[] C = new float[0]; public double S = 1, Ox, Oy;
        public int LineColour = 0x5A3A2C; public double Line = 1.0, Gain = 1; // Gain thickens every outline at once
        // the last filled shape; marks made with clip = true stay inside it
        float[] mask = new float[0], acc = new float[0], soft = new float[0], tmp = new float[0], line = new float[0]; int mx, my, mw, mh;
        // on each row, where the shape being covered starts and ends, and the same for everything covered so far: most marks are thin
        int[] rowL = new int[0], rowR = new int[0], allL = new int[0], allR = new int[0];
        public int X0, Y0, X1, Y1;

        public void Begin(int w, int h, double scale, double ox, double oy)
        { W = w; H = h; S = scale; Ox = ox; Oy = oy; if (C.Length != w * h * 4) C = new float[w * h * 4]; else Array.Clear(C, 0, C.Length); X0 = w; Y0 = h; X1 = Y1 = 0; }

        // ---- layers: something drawn on a sheet of its own, then laid over the rest ----
        float[] spare = new float[0]; int[] kept; bool lifted;
        public void Lift() { if (lifted) return; lifted = true; var t = C; if (spare.Length != C.Length) spare = new float[C.Length]; else Array.Clear(spare, 0, spare.Length); C = spare; spare = t; kept = new[] { X0, Y0, X1, Y1 }; X0 = W; Y0 = H; X1 = Y1 = 0; }
        public void Lower(double alpha)
        {
            if (!lifted) return; lifted = false; var top = C; C = spare; spare = top; float a = (float)Math.Max(0, Math.Min(1, alpha));
            if (a > 0) for (int y = Y0; y < Y1; y++) for (int x = X0, i = (y * W + x) * 4; x < X1; x++, i += 4) { float k = top[i + 3] * a; if (k <= 0) continue; k = 1 - k; C[i] = C[i] * k + top[i] * a; C[i + 1] = C[i + 1] * k + top[i + 1] * a; C[i + 2] = C[i + 2] * k + top[i + 2] * a; C[i + 3] = C[i + 3] * k + top[i + 3] * a; }
            X0 = Math.Min(X0, kept[0]); Y0 = Math.Min(Y0, kept[1]); X1 = Math.Max(X1, kept[2]); Y1 = Math.Max(Y1, kept[3]);
        }

        /// <summary>Keeps only what is inside the shape on the lifted sheet, and lets darkness fall over it: someone standing in a doorway.</summary>
        public void Doorway(V[] shape, double hard, double dark)
        {
            if (!lifted || X1 <= X0 || Y1 <= Y0) return; int w = W, h = H; Room(ref line, w * h); Cover(new[] { shape }, line, 0, 0, w, h); float shut = (float)hard, d = 1 - (float)dark;
            for (int y = Y0; y < Y1; y++) for (int x = X0, i = (y * W + x) * 4; x < X1; x++, i += 4) { float k = 1 - shut * (1 - line[y * w + x]); C[i] *= k * d; C[i + 1] *= k * d; C[i + 2] *= k * d; C[i + 3] *= k; }
        }

        // ---- colours ----
        public static int Mix(int a, int b, double t)
        { t = t < 0 ? 0 : t > 1 ? 1 : t; int r = 0; for (int s = 0; s <= 16; s += 8) { int p = a >> s & 255, q = b >> s & 255; r |= (int)(p + (q - p) * t + .5) << s; } return r; }

        // ---- noise: one tile of soft pigment blotches, one of paper grain ----
        const int N = 256; static readonly float[] blot = Blotches(), grain = Grain();
        static float[] Grain() { var r = new Random(7); var g = new float[N * N]; for (int i = 0; i < g.Length; i++) g[i] = (float)(r.NextDouble() * 2 - 1); return Smooth(g, 1); }
        static float[] Blotches()
        {
            var r = new Random(3); var o = new float[N * N];
            foreach (int rad in new[] { 22, 9, 4 }) { var g = new float[N * N]; for (int i = 0; i < g.Length; i++) g[i] = (float)(r.NextDouble() * 2 - 1); g = Smooth(Smooth(g, rad), rad); float m = 0; foreach (var v in g) m = Math.Max(m, Math.Abs(v)); for (int i = 0; i < g.Length; i++) o[i] += g[i] / m * (rad > 10 ? .6f : rad > 5 ? .35f : .25f); }
            return o;
        }
        static float[] Smooth(float[] g, int rad)
        {
            var a = new float[N * N]; var b = new float[N * N]; int k = 2 * rad + 1;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float s = 0; for (int i = -rad; i <= rad; i++) s += g[y * N + (x + i & N - 1)]; a[y * N + x] = s / k; }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float s = 0; for (int i = -rad; i <= rad; i++) s += a[(y + i & N - 1) * N + x]; b[y * N + x] = s / k; }
            return b;
        }
        static float Tile(float[] t, double x, double y) // smooth lookup
        {
            x += 65536; y += 65536; int fx = (int)x, fy = (int)y, ix = fx & N - 1, iy = fy & N - 1, // the tile repeats, so a large shift only avoids negatives
                jx = ix + 1 & N - 1, jy = iy + 1 & N - 1; float u = (float)(x - fx), v = (float)(y - fy);
            float a = t[iy * N + ix], b = t[iy * N + jx], c = t[jy * N + ix], d = t[jy * N + jx]; return a + (b - a) * u + (c - a + (a - b - c + d) * u) * v;
        }
        public static double Wobble(double x) { return Tile(blot, x * 3, 17.3); }

        // ---- outlines to coverage ----
        bool Box(IEnumerable<V[]> shapes, out int x0, out int y0, out int x1, out int y1)
        {
            double a = 1e9, b = 1e9, c = -1e9, d = -1e9; foreach (var s in shapes) foreach (var p in s) { double x = p.X * S + Ox, y = p.Y * S + Oy; if (x < a) a = x; if (x > c) c = x; if (y < b) b = y; if (y > d) d = y; }
            x0 = (int)Math.Max(0, Math.Floor(a)); y0 = (int)Math.Max(0, Math.Floor(b)); x1 = (int)Math.Min(W, Math.Ceiling(c)); y1 = (int)Math.Min(H, Math.Ceiling(d)); return x1 > x0 && y1 > y0;
        }
        static void Room(ref float[] a, int n) { if (a.Length < n) a = new float[n + n / 2]; }
        /// <summary>Exact-area coverage of each shape; where shapes overlap the larger value counts, so they join without a seam.</summary>
        void Cover(IEnumerable<V[]> shapes, float[] into, int x0, int y0, int w, int h)
        {
            Array.Clear(into, 0, w * h); int sw = w + 2; if (acc.Length < sw * h) acc = new float[sw * h * 3 / 2]; // always left empty again
            if (allL.Length < h) { rowL = new int[h * 2]; rowR = new int[h * 2]; allL = new int[h * 2]; allR = new int[h * 2]; } for (int y = 0; y < h; y++) { rowL[y] = allL[y] = int.MaxValue; rowR[y] = allR[y] = -1; }
            foreach (var s in shapes)
            {
                int n = s.Length; double px = s[n - 1].X * S + Ox - x0, py = s[n - 1].Y * S + Oy - y0;
                for (int i = 0; i < n; i++) { double qx = s[i].X * S + Ox - x0, qy = s[i].Y * S + Oy - y0; Edge(px, py, qx, qy, sw, w, h); px = qx; py = qy; }
                for (int y = 0; y < h; y++)
                {
                    int l = rowL[y], r = rowR[y]; if (r < 0) continue; rowL[y] = int.MaxValue; rowR[y] = -1; float a = 0; int o = y * sw, t = y * w, end = Math.Min(w - 1, r);
                    for (int x = l; x <= end; x++) { a += acc[o + x]; float v = a < 0 ? -a : a; if (v > 1) v = 1; if (v > into[t + x]) into[t + x] = v; }
                    Array.Clear(acc, o + l, Math.Min(sw - 1, r) - l + 1); if (l < allL[y]) allL[y] = l; if (end > allR[y]) allR[y] = end;
                }
            }
        }
        void Edge(double ax, double ay, double bx, double by, int sw, int w, int h)
        {
            if (ay == by) return; double dir = 1; if (ay > by) { double t = ax; ax = bx; bx = t; t = ay; ay = by; by = t; dir = -1; } if (by <= 0 || ay >= h) return;
            double k = (bx - ax) / (by - ay), x = ax; if (ay < 0) { x -= ay * k; ay = 0; } int y1 = (int)Math.Min(h, Math.Ceiling(by));
            for (int y = (int)ay; y < y1; y++)
            {
                double dy = Math.Min(y + 1, by) - Math.Max(y, ay); if (dy <= 0) continue; double nx = x + k * dy, d = dy * dir, l = Math.Min(x, nx), r = Math.Max(x, nx); x = nx; int o = y * sw;
                l = l < 0 ? 0 : l > w ? w : l; r = r < 0 ? 0 : r > w ? w : r; int li = (int)l, ri = (int)Math.Ceiling(r); if (li < rowL[y]) rowL[y] = li; if (li + 1 > rowR[y]) rowR[y] = li + 1; if (ri > rowR[y]) rowR[y] = ri;
                if (ri <= li + 1) { double m = (l + r) / 2 - li; acc[o + li] += (float)(d - d * m); acc[o + li + 1] += (float)(d * m); }
                else
                {
                    double s = 1 / (r - l), lf = l - li, a0 = .5 * s * (1 - lf) * (1 - lf), rf = r - ri + 1, am = .5 * s * rf * rf; acc[o + li] += (float)(d * a0);
                    if (ri == li + 2) acc[o + li + 1] += (float)(d * (1 - a0 - am));
                    else { double a1 = s * (1.5 - lf); acc[o + li + 1] += (float)(d * (a1 - a0)); for (int i = li + 2; i < ri - 1; i++) acc[o + i] += (float)(d * s); double a2 = a1 + (ri - li - 3) * s; acc[o + ri - 1] += (float)(d * (1 - a2 - am)); }
                    acc[o + ri] += (float)(d * am);
                }
            }
        }
        /// <summary>Two passes of a running average: close to a soft brush, and equally quick at any width.</summary>
        void Blur(float[] src, float[] dst, int w, int h, int r)
        {
            Room(ref tmp, w * h); Array.Copy(src, dst, w * h); float k = 1f / (2 * r + 1);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < h; y++) { int o = y * w; float s = 0; for (int x = 0; x < r && x < w; x++) s += dst[o + x]; for (int x = 0; x < w; x++) { if (x + r < w) s += dst[o + x + r]; if (x - r - 1 >= 0) s -= dst[o + x - r - 1]; tmp[o + x] = s * k; } }
                Room(ref col, w); Array.Clear(col, 0, w); for (int y = 0; y < r && y < h; y++) for (int x = 0; x < w; x++) col[x] += tmp[y * w + x];
                for (int y = 0; y < h; y++) { if (y + r < h) { int a = (y + r) * w; for (int x = 0; x < w; x++) col[x] += tmp[a + x]; } if (y - r - 1 >= 0) { int a = (y - r - 1) * w; for (int x = 0; x < w; x++) col[x] -= tmp[a + x]; } int o = y * w; for (int x = 0; x < w; x++) dst[o + x] = col[x] * k; }
            }
        }
        float[] col = new float[0];

        // ---- painting ----
        public void Fill(Wash p, V at, double turn, params V[][] shapes) { Fill(p, at, turn, true, shapes); }
        /// <param name="at">a point that moves with the shape, so its paper grain moves along with it</param>
        /// <param name="outline">draw the pencil line first, so joined shapes get one line around the whole</param>
        public void Fill(Wash p, V at, double turn, bool outline, V[][] shapes)
        {
            if (outline) foreach (var s in shapes) Stroke(s, Line * Gain * 2, LineColour, .92, true, false, 0);
            int x0, y0, x1, y1; if (!Box(shapes, out x0, out y0, out x1, out y1)) { mw = mh = 0; return; }
            int pad = (int)(p.Form * S * .55) + 2; x0 = Math.Max(0, x0 - pad); y0 = Math.Max(0, y0 - pad); x1 = Math.Min(W, x1 + pad); y1 = Math.Min(H, y1 + pad); mx = x0; my = y0; mw = x1 - x0; mh = y1 - y0; Grow(x0, y0, x1, y1); Room(ref mask, mw * mh); Cover(shapes, mask, x0, y0, mw, mh);
            int r = Math.Max(1, (int)Math.Round(p.Form * S * .5)); Room(ref soft, mw * mh); Blur(mask, soft, mw, mh, r);
            int lx = (int)Math.Round(p.Form * S * .42), ly = (int)Math.Round(p.Form * S * .5); double a = -turn * Math.PI / 180, ca = Math.Cos(a) / S, sa = Math.Sin(a) / S, ax = at.X * S + Ox, ay = at.Y * S + Oy;
            float br = p.Base >> 16 & 255, bg = p.Base >> 8 & 255, bb = p.Base & 255, sr = p.Shade >> 16 & 255, sg = p.Shade >> 8 & 255, sb = p.Shade & 255, hr = p.Light >> 16 & 255, hg = p.Light >> 8 & 255, hb = p.Light & 255;
            bool hatch = S > 3; float depth = (float)p.Depth, glow = (float)p.Glow, mott = (float)p.Mottle, pool = (float)p.Pool, alpha = (float)p.Alpha, cut = (float)p.Cut;
            float[] cover = mask, blur = soft, into = C; int wide = mw, tall = mh, shift = ly * wide + lx;
            for (int y = 0; y < tall; y++) for (int x = 0; x < wide; x++)
                {
                    int at0 = y * wide + x; float m = cover[at0]; if (m <= 0) continue; bool inside = x >= lx && y >= ly && x + lx < wide && y + ly < tall;
                    float here = blur[at0], dark = 1 - (inside ? blur[at0 + shift] : At(x + lx, y + ly)), lit = 1 - (inside ? blur[at0 - shift] : At(x - lx, y - ly));
                    double wx = x + x0 - ax, wy = y + y0 - ay, u = wx * ca - wy * sa, v = wx * sa + wy * ca; float b = Tile(blot, u * 2.2 + 90, v * 2.2 + 40), g = Tile(grain, u * 5, v * 5);
                    float edge = 1 - here; edge = edge * edge; // pigment pools at the rim
                    float sh = (dark * 1.15f - .12f) * depth * (1 + b * .5f) + edge * pool; if (sh < 0) sh = 0; else if (sh > 1) sh = 1;
                    float li = (lit * 1.1f - .15f - dark * .9f) * glow; if (li < 0) li = 0; else if (li > 1) li = 1;
                    if (cut > 0)
                    {
                        float q = (sh - .3f) * 7 + .5f, e = (li - .2f) * 9 + .5f; q = q < 0 ? 0 : q > 1 ? 1 : q; e = e < 0 ? 0 : e > 1 ? 1 : e; float deep = (sh - .62f) * 6; deep = deep < 0 ? 0 : deep > 1 ? 1 : deep;
                        sh += (q * .62f + deep * .3f - sh) * cut; li += (e * .6f * glow - li) * cut;
                    }
                    if (hatch && sh > .3f) { double q = (u * .8 + v * .6) * 1.15 + b * .8; q -= Math.Floor(q); float f = (float)Math.Abs(q - .5) * 2; if (f < .3f) sh += (sh - .3f) * .35f * (1 - f / .3f); if (sh > 1) sh = 1; }
                    float k = 1 + b * mott * 1.6f + g * mott * .8f, R = br + (sr - br) * sh, G = bg + (sg - bg) * sh, B = bb + (sb - bb) * sh; R += (hr - R) * li; G += (hg - G) * li; B += (hb - B) * li;
                    R *= k; G *= k; B *= k; m *= alpha; int i = ((y + y0) * W + x + x0) * 4; float w = 1 - m; into[i] = into[i] * w + (R > 255 ? 255 : R) * m; into[i + 1] = into[i + 1] * w + (G > 255 ? 255 : G) * m; into[i + 2] = into[i + 2] * w + (B > 255 ? 255 : B) * m; into[i + 3] = into[i + 3] * w + m;
                }
        }
        float At(int x, int y) { return x < 0 || y < 0 || x >= mw || y >= mh ? 0 : soft[y * mw + x]; }
        void Grow(int a, int b, int c, int d) { if (a < X0) X0 = a; if (b < Y0) Y0 = b; if (c > X1) X1 = c; if (d > Y1) Y1 = d; }
        void Put(int i, float r, float g, float b, float a)
        { i *= 4; float k = 1 - a; C[i] = C[i] * k + (r > 255 ? 255 : r) * a; C[i + 1] = C[i + 1] * k + (g > 255 ? 255 : g) * a; C[i + 2] = C[i + 2] * k + (b > 255 ? 255 : b) * a; C[i + 3] = C[i + 3] * k + a; }

        /// <summary>A soft dab of colour inside the last filled shape: blush, a belly, a shadow falling from above.</summary>
        public void Dab(V c, double rx, double ry, double turn, int colour, double alpha, double hard = 0, bool clip = true)
        {
            double R = Math.Max(rx, ry) * S, X = c.X * S + Ox, Y = c.Y * S + Oy; int x0 = Math.Max(clip ? mx : 0, (int)(X - R)), y0 = Math.Max(clip ? my : 0, (int)(Y - R)), x1 = Math.Min(clip ? mx + mw : W, (int)(X + R) + 2), y1 = Math.Min(clip ? my + mh : H, (int)(Y + R) + 2);
            double a = -turn * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a); rx *= S; ry *= S; float r = colour >> 16 & 255, g = colour >> 8 & 255, b = colour & 255; if (!clip) Grow(x0, y0, x1, y1);
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    float m = clip ? mask[(y - my) * mw + x - mx] : 1; if (m <= 0) continue; double dx = x + .5 - X, dy = y + .5 - Y, u = (dx * ca - dy * sa) / rx, v = (dx * sa + dy * ca) / ry, d = u * u + v * v; if (d >= 1) continue;
                    double f = (1 - Math.Sqrt(d)) / (1 - hard + 1e-6); f = f >= 1 ? 1 : f * f * (3 - 2 * f); Put(y * W + x, r, g, b, (float)(f * alpha) * m);
                }
        }
        /// <summary>Short soft pencil strokes over the last filled shape, so fur reads as fur. Only worth drawing large.</summary>
        public void Hairs(V at, double turn, double w, double h, int count, double len, int dark, int light, double alpha, int seed)
        {
            if (S < 2.2) return; var r = new Random(seed); for (int i = 0; i < count; i++)
            { double x = (r.NextDouble() * 2 - 1) * w, y = (r.NextDouble() * 2 - 1) * h, a = (r.NextDouble() - .5) * 26 + x / w * -22, l = len * (.6 + r.NextDouble() * .7); V p = at + new V(x, y).Turn(turn), d = new V(0, l).Turn(turn + a); Stroke(new[] { p, p + d * .5 + d.Side * .06, p + d }, .55, i % 3 == 0 ? light : dark, alpha * (i % 3 == 0 ? 1.3 : 1), false, true, 1); }
        }
        /// <summary>A flat shape inside the last filled one, leaving that one as the clip.</summary>
        public void Flat(V[] s, int colour, double alpha, bool clip = true)
        {
            int x0, y0, x1, y1; var one = new[] { s }; if (!Box(one, out x0, out y0, out x1, out y1)) return; int w = x1 - x0, h = y1 - y0; Room(ref line, w * h); Cover(one, line, x0, y0, w, h); Lay(x0, y0, w, h, colour, alpha, clip, false);
        }
        void Lay(int x0, int y0, int w, int h, int colour, double alpha, bool clip, bool pencil)
        {
            float r = colour >> 16 & 255, g = colour >> 8 & 255, b = colour & 255, A = (float)alpha; if (!clip) Grow(x0, y0, x0 + w, y0 + h); bool rough = pencil && S > 1.6;
            for (int y = 0; y < h; y++) for (int x = allL[y]; x <= allR[y]; x++)
                {
                    float m = line[y * w + x] * A; if (m <= 0) continue; int X = x + x0, Y = y + y0;
                    if (clip) { int i = X - mx, j = Y - my; if (i < 0 || j < 0 || i >= mw || j >= mh) continue; m *= mask[j * mw + i]; if (m <= 0) continue; }
                    if (rough) { m *= .95f + .16f * Tile(blot, X * .9 / S * 2 + 11, Y * .9 / S * 2) + .1f * Tile(grain, X * 1.6 / S * 2, Y * 1.6 / S * 2); if (m > 1) m = 1; }
                    Put(Y * W + X, r, g, b, m);
                }
        }
        /// <summary>A pencil line that swells and thins. taper 1 fades both ends to a point, 2 only the far end.</summary>
        public void Stroke(V[] p, double width, int colour, double alpha, bool closed = false, bool clip = false, int taper = 1)
        {
            int n = p.Length; if (n < 2) return; var l = new V[n]; var r = new V[n];
            for (int i = 0; i < n; i++)
            {
                V a = closed ? p[(i + n - 1) % n] : p[Math.Max(0, i - 1)], b = closed ? p[(i + 1) % n] : p[Math.Min(n - 1, i + 1)], t = (b - a).Unit, s = t.Side; double u = i / (double)(n - 1), k = .5 * width;
                k *= closed ? .86 + .16 * (s.X * .5 + s.Y * -.6) + .22 * Tile(blot, p[i].X * 1.7 + 60, p[i].Y * 1.7) : 1;
                if (taper == 1) k *= .25 + .75 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, Math.Max(0, u))), .6); else if (taper == 2) k *= 1 - .85 * u * u; k = Math.Max(k, .32 / S); l[i] = p[i] + s * k; r[i] = p[i] - s * k;
            }
            // pieces joined by "larger value counts", so tight curves never leave holes
            int x0, y0, x1, y1; if (!Box(new[] { l, r }, out x0, out y0, out x1, out y1)) return; int w = x1 - x0, h = y1 - y0; Room(ref line, w * h);
            if (closed) { Cover(new[] { Quilt(l, r, true) }, line, x0, y0, w, h); } else { var q = new V[n * 2]; for (int i = 0; i < n; i++) { q[i] = l[i]; q[2 * n - 1 - i] = r[i]; } Cover(new[] { q }, line, x0, y0, w, h); }
            Lay(x0, y0, w, h, colour, alpha, clip, true);
        }
        static V[] Quilt(V[] l, V[] r, bool closed) { int n = l.Length; var q = new V[2 * n + 2]; for (int i = 0; i <= n; i++) { q[i] = l[i % n]; q[2 * n + 1 - i] = r[i % n]; } return q; }

        /// <summary>A pale edge about a pixel and a half wide, laid under everything drawn so far.</summary>
        public void Rim(int colour, double alpha)
        {
            int x0 = Math.Max(2, X0 - 2), y0 = Math.Max(2, Y0 - 2), x1 = Math.Min(W - 2, X1 + 2), y1 = Math.Min(H - 2, Y1 + 2); if (x1 <= x0 || y1 <= y0) return; Room(ref tmp, W * H); float r = colour >> 16 & 255, g = colour >> 8 & 255, b = colour & 255, A = (float)alpha; float[] a = tmp;
            for (int y = Math.Max(0, y0 - 2); y < Math.Min(H, y1 + 2); y++) for (int x = Math.Max(0, x0 - 2), i = y * W + x; x < Math.Min(W, x1 + 2); x++, i++) { float v = (C[i * 4 + 3] - .55f) * 2.5f; a[i] = v < 0 ? 0 : v > 1 ? 1 : v; } // glows are left alone
            for (int y = y0; y < y1; y++) for (int x = x0, i = y * W + x; x < x1; x++, i++)
                {
                    float own = C[i * 4 + 3]; if (own > .99f) continue; float m = Math.Max(Math.Max(a[i], Math.Max(a[i - 1], a[i + 1])), Math.Max(a[i - W], a[i + W])), d = Math.Max(Math.Max(a[i - W - 1], a[i - W + 1]), Math.Max(a[i + W - 1], a[i + W + 1])) * .75f, f = Math.Max(Math.Max(a[i - 2], a[i + 2]), Math.Max(a[i - 2 * W], a[i + 2 * W])) * .4f;
                    m = Math.Max(m, Math.Max(d, f)) * A * (1 - own); if (m <= 0) continue; int j = i * 4; C[j] += r * m; C[j + 1] += g * m; C[j + 2] += b * m; C[j + 3] += m;
                }
            X0 = Math.Min(X0, x0); Y0 = Math.Min(Y0, y0); X1 = Math.Max(X1, x1); Y1 = Math.Max(Y1, y1);
        }

        // ---- shapes ----
        /// <summary>A smooth curve through points.</summary>
        public static V[] Curve(bool closed, int seg, params V[] p)
        {
            int n = p.Length; var o = new List<V>(n * seg + 1); int spans = closed ? n : n - 1;
            for (int i = 0; i < spans; i++)
            {
                V a = closed ? p[(i + n - 1) % n] : p[Math.Max(0, i - 1)], b = p[i], c = p[(i + 1) % n], d = closed ? p[(i + 2) % n] : p[Math.Min(n - 1, i + 2)];
                for (int k = 0; k < seg; k++) { double t = k / (double)seg, t2 = t * t, t3 = t2 * t; o.Add(a * (-.5 * t3 + t2 - .5 * t) + b * (1.5 * t3 - 2.5 * t2 + 1) + c * (-1.5 * t3 + 2 * t2 + .5 * t) + d * (.5 * t3 - .5 * t2)); }
            }
            if (!closed) o.Add(p[n - 1]); return o.ToArray();
        }
        public static V[] Oval(V c, double rx, double ry, double turn = 0, int n = 28)
        { var o = new V[n]; for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; o[i] = c + new V(Math.Cos(a) * rx, Math.Sin(a) * ry).Turn(turn); } return o; }
        /// <summary>A limb: a line with a thickness at each point and round ends.</summary>
        public static V[] Tube(V[] p, double[] rad)
        {
            int n = p.Length; var l = new List<V>(n * 2 + 14); var r = new List<V>(n);
            for (int i = 0; i < n; i++) { V t = (p[Math.Min(n - 1, i + 1)] - p[Math.Max(0, i - 1)]).Unit; double k = Lerp(rad, i / (double)(n - 1)); l.Add(p[i] + t.Side * k); r.Add(p[i] - t.Side * k); }
            V e = (p[n - 1] - p[n - 2]).Unit, b = (p[0] - p[1]).Unit; double re = rad[rad.Length - 1], rb = rad[0];
            int cap = Math.Max(re, rb) > 7 ? 16 : 7; for (int i = 1; i < cap; i++) l.Add(p[n - 1] + e.Side.Turn(-i * 180.0 / cap) * re); for (int i = n - 1; i >= 0; i--) l.Add(r[i]); for (int i = 1; i < cap; i++) l.Add(p[0] + b.Side.Turn(-i * 180.0 / cap) * rb); return l.ToArray();
        }
        public static double Lerp(double[] a, double u) { double x = Math.Max(0, Math.Min(1, u)) * (a.Length - 1); int i = Math.Min(a.Length - 2, (int)x); double f = x - i, p = a[Math.Max(0, i - 1)], b = a[i], c = a[i + 1], d = a[Math.Min(a.Length - 1, i + 2)]; return b + .5 * f * (c - p + f * (2 * p - 5 * b + 4 * c - d + f * (3 * (b - c) + d - p))); }

        /// <summary>The finished picture as premultiplied pixels.</summary>
        public void CopyTo(int[] o)
        {
            for (int i = 0, j = 0; i < W * H; i++, j += 4)
            { float a = C[j + 3]; if (a <= .03f) { o[i] = 0; continue; } int A = (int)(a * 255 + .5f); o[i] = A << 24 | Math.Min(A, (int)(C[j] + .5f)) << 16 | Math.Min(A, (int)(C[j + 1] + .5f)) << 8 | Math.Min(A, (int)(C[j + 2] + .5f)); }
        }
    }
}
