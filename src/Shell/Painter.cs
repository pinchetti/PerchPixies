using System;
using System.Collections.Generic;
using System.Linq;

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

    /// <summary>What the moment adds on top of a clip.</summary>
    public sealed class Mood
    {
        public double Time, ClipTime, GazeX, GazeY, Lift, Hover, HeadSwing, Blink, Breath = 1; public double Lean, Pull; public bool Still, FaceLeft; public int Look; // Look: 1 when eyes are led by the moment
    }

    /// <summary>Moves the painted pieces, then draws them on one even pixel grid.</summary>
    public sealed class Painter
    {
        readonly Character c; int[] buf = new int[0]; int bw, bh;
        public int W, H; public int[] Out = new int[0];
        public Painter(Character c) { this.c = c; Zoom = 1; }
        double zoom; int gridW, gridH, gx, gy;
        /// <summary>Below 1 he is drawn on fewer art pixels, so he can be small and still keep whole, even pixels.</summary>
        public double Zoom { get { return zoom; } set { zoom = value; gridW = (int)Math.Ceiling(c.CanvasW * zoom); gridH = (int)Math.Ceiling(c.CanvasH * zoom); gx = (int)Math.Round(c.GroundX * zoom); gy = (int)Math.Round(c.GroundY * zoom); } }
        /// <summary>The spot between his feet, in art pixels of the drawn picture.</summary>
        public int GroundX { get { return gx; } } public int GroundY { get { return gy; } }

        /// <param name="scale">screen pixels per art pixel</param>
        /// <param name="painted">true for the soft painted look, false for pixel art</param>
        public void Draw(Clip clip, Mood m, int scale, bool painted)
        {
            if (c.Body != null) painted = true; int grid = painted ? scale : 1, ss = c.Body != null || painted && scale > 1 ? 1 : 2;
            bw = gridW * grid * ss; bh = gridH * grid * ss; ox = gx * grid * ss; oy = gy * grid * ss; fine = grid * ss * zoom > 1.7;
            if (buf.Length != bw * bh) buf = new int[bw * bh]; else Array.Clear(buf, 0, buf.Length);
            lidColour = painted ? c.Skin.LidPainted : c.Skin.Lid; ux0 = bw; uy0 = bh; ux1 = uy1 = 0;
            if (c.Body != null) { c.Body.Draw(clip, m, buf, bw, bh, grid * zoom, ox, oy, out ux0, out uy0, out ux1, out uy1); HoldByHand(clip, grid * zoom); } else Compose(clip, m, grid * ss * zoom); Fountain(m, grid * ss * zoom);
            // only the part that was drawn on needs finishing; two spare pixels leave room for the outline
            int gw = gridW * grid, gh = gridH * grid, x0 = Math.Max(0, ux0 / ss - 2), y0 = Math.Max(0, uy0 / ss - 2), x1 = Math.Min(gw, ux1 / ss + 2), y1 = Math.Min(gh, uy1 / ss + 2);
            if (drops.Count > 0) { x0 = y0 = 0; x1 = gw; y1 = gh; }
            var small = ss == 1 ? buf : Halve(buf, bw, bh, x0, y0, x1, y1);
            if (!painted) Pixelate(small, gw, gh, x0, y0, x1, y1);
            if (drops.Count > 0) { Rain(small, gw, gh, grid * zoom, gx * grid, gy * grid); drops.Clear(); }
            W = gridW * scale; H = gridH * scale; if (Out.Length != W * H) Out = new int[W * H]; else Array.Clear(Out, 0, Out.Length);
            int k = painted ? 1 : scale;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    int v = small[y * gw + x]; if (v == 0) continue; int tx = m.FaceLeft ? 2 * gx * grid - 1 - x : x; if (tx < 0 || tx >= gw) continue;
                    if (k == 1) Out[y * W + tx] = v; else for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) Out[(y * k + j) * W + tx * k + i] = v;
                }
        }
        /// <summary>On the way from one pose to another, so it should be drawn often.</summary>
        public bool Moving { get { return c.Body != null && c.Body.Moving; } }
        /// <summary>Pictures a second a code-drawn character needs right now; 0 for the others.</summary>
        public double Rate { get { return c.Body == null ? 0 : c.Body.Rate; } }
        double ox, oy; bool fine = true; int ux0, uy0, ux1, uy1, lidColour; string lastPose, lastName = ""; bool posed, looks; double changed = -9;

        // What the scene adds: a fountain at his side, and a card in his hands
        public double FountainUp; public int FountainSide = 1, Jet; public Tex Card; public string CardSpot; public bool CardMirrored;

        void Fountain(Mood m, double px)
        {
            var f = c.Fountain; if (f == null || FountainUp <= 0.01) return; double grow = 1 - Math.Pow(1 - FountainUp, 3);
            var w = Mat.Make(ox, oy, 0, px * FountainSide, px) * Mat.Make(f.Ax, 0, 0, f.Sx, f.Sy * grow); Piece(f, w, m, 0);
            if (Jet == 0 || grow < .95) return;
            double sx = f.Ax + f.Cx, sy = f.Cy, tx = Jet == 1 ? 2 : c.Mouth[0], ty = Jet == 1 ? c.Crown : c.Mouth[1], top = Math.Min(sy, ty) - (Jet == 1 ? 26 : 9); int n = Jet == 1 ? 46 : 26;
            for (int i = 0; i < n; i++)
            {
                double u = m.Time * (Jet == 1 ? 1.5 : 1.9) + i / (double)n; u -= Math.Floor(u); double wob = Math.Sin(i * 7.3) * (1.2 + u * 2), x = sx + (tx - sx) * u + wob * .6, y = (1 - u) * (1 - u) * sy + 2 * u * (1 - u) * (2 * top - (sy + ty) / 2) + u * u * ty + wob * .4;
                Dot(px, x * FountainSide, y, 1.5 + (i % 3) * .4, i % 4 == 0 ? unchecked((int)0xFFECF6FC) : i % 3 == 0 ? unchecked((int)0xFF4684C4) : unchecked((int)0xFF70B6E6));
            }
            if (Jet == 1 || Jet == 2) for (int i = 0; i < (Jet == 1 ? 34 : 9); i++) // splashes thrown off
                {
                    double u = m.Time * 1.7 + i * .37; u -= Math.Floor(u); double a = i * 2.4, v = Jet == 1 ? 30 : 12, x = tx + Math.Cos(a) * v * u, y = ty - Math.Abs(Math.Sin(a)) * v * .7 * u + 42 * u * u;
                    Dot(px, x * FountainSide, y, 1.6 * (1 - u * .5), i % 3 == 0 ? unchecked((int)0xFFECF6FC) : unchecked((int)0xFFB0DCF4));
                }
        }
        readonly List<double[]> drops = new List<double[]>();
        void Dot(double px, double x, double y, double r, int colour) { drops.Add(new[] { x, y, r, colour }); }
        /// <summary>Water goes on last, so drops stay light and have no dark outline.</summary>
        void Rain(int[] g, int w, int h, double px, double atX, double atY)
        {
            foreach (var d in drops)
            {
                double X = atX + d[0] * px, Y = atY + d[1] * px, R = Math.Max(.7, d[2] * px * .62);
                for (int j = Math.Max(0, (int)(Y - R)); j < Math.Min(h, Y + R); j++) for (int i = Math.Max(0, (int)(X - R)); i < Math.Min(w, X + R); i++) if ((i + .5 - X) * (i + .5 - X) + (j + .5 - Y) * (j + .5 - Y) <= R * R + .3) g[j * w + i] = (int)d[3];
            }
        }
        /// <summary>The card in a code-drawn hand: beside the raised hand, or between both.</summary>
        void HoldByHand(Clip clip, double px)
        {
            if (Card == null || clip.Name != CardSpot) return; V a = c.Body.Art.FarPaw; double tilt = 6; if (CardSpot == "hold_up") { a = V.Mix(a, c.Body.Art.NearPaw, .5); tilt = 0; } double u = c.Unit;
            Piece(new Part { Tex = Card, Px = Card.W / u / 2, Py = Card.H / u * .8 }, Mat.Make(ox + a.X * px, oy + a.Y * px, tilt, CardMirrored ? -px : px, px), new Mood(), 0);
        }
        void Hold(Dictionary<string, Mat> world, Clip clip)
        {
            if (Card == null || clip.Name != CardSpot) return; Mat far = world.ContainsKey("arm_far") ? world["arm_far"] : world["root"], near = world.ContainsKey("arm_near") ? world["arm_near"] : far;
            Func<Mat, double[], double[]> at = (q, h) => new[] { q.A * h[0] + q.C * h[1] + q.E, q.B * h[0] + q.D * h[1] + q.F }; var a = at(far, c.HandFar); double u = c.Unit;
            if (CardSpot == "hold_up") { var b = at(near, c.HandNear); a[0] = (a[0] + b[0]) / 2; a[1] = (a[1] + b[1]) / 2; }
            double k = Math.Sqrt(world["root"].A * world["root"].A + world["root"].B * world["root"].B); var w = Mat.Make(a[0], a[1], CardSpot == "hold_up" ? 0 : 6, CardMirrored ? -k : k, k);
            Piece(new Part { Tex = Card, Px = Card.W / u / 2, Py = Card.H / u * (CardSpot == "hold_up" ? .95 : .8) }, w, new Mood(), 0);
        }

        void Compose(Clip clip, Mood m, double px)
        {
            var parts = c.PartsFor(clip); double t = m.ClipTime; if (m.Still) t = clip.Length * (clip.Loop ? 0.25 : 0.5);
            var world = new Dictionary<string, Mat>();
            double breath = m.Still ? 0 : Math.Sin(m.Time * 2.1) * m.Breath;
            var root = Mat.Make(ox, oy, 0, px, px) * Mat.Make(clip.At("root.x", t, 0), clip.At("root.y", t, 0), clip.At("root.rot", t, 0), clip.At("root.sx", t, 1) * (1 - breath * 0.004), clip.At("root.sy", t, 1) * (1 + breath * 0.008));
            if (clip.Pose != lastPose) { if (posed) changed = m.Time; looks = (clip.Name + lastName).Contains("look_"); lastPose = clip.Pose; } lastName = clip.Name; posed = true;
            double since = m.Time - changed; if (!m.Still && since >= 0 && since < .24) { double dip = Math.Sin(since / .24 * Math.PI) * (looks ? .035 : .09); root = root * Mat.Make(0, 0, 0, 1 + dip * .6, 1 - dip); } // a quick squash softens the change of painting
            root = root * Mat.Make(0, 0, 0, 1 + m.Hover * 0.02, 1 + m.Hover * 0.035);
            world["root"] = root;
            foreach (var p in parts)
            {
                Mat up; if (p.Parent == null || !world.TryGetValue(p.Parent, out up)) up = root;
                string n = p.Name + ".";
                double lift = m.Lift + clip.At("lift", t, 0), rot = p.Rot + clip.At(n + "rot", t, 0) + lift * p.Lift + m.HeadSwing * p.Lag;
                if (p.Name == "head" && m.Look > 0) rot += m.GazeY * 24;
                if (p.Name == "pose" && m.Look > 0) rot += m.Lean;
                double hx = p.Name == "head" ? m.GazeX * 1.6 * m.Look : 0;
                world[p.Name] = up * Mat.Make(p.Ax + clip.At(n + "x", t, 0) + hx, p.Ay + clip.At(n + "y", t, 0), rot, p.Sx * clip.At(n + "sx", t, 1), p.Sy * clip.At(n + "sy", t, 1));
            }
            double hole = clip.At("hole", t, 0); bool inside = hole > .02 && clip.At("bury", t, 0) > .5; Mat ground = Mat.Make(ox, oy, 0, px * (.35 + .65 * hole), px * hole);
            if (hole > .02) { if (burrow == null) burrow = CodeDrawn.Burrow(); Piece(burrow[0], ground, m, 0); if (inside) { if (under.Length != buf.Length) under = new int[buf.Length]; Array.Copy(buf, under, buf.Length); } else Piece(burrow[1], ground, m, 0); }
            foreach (var p in parts.OrderBy(q => q.Z))
            {
                if (clip.At(p.Name + ".show", t, 1) < 0.5) continue;
                var w = world[p.Name];
                if (p.Kind == "eye") Eye(p, w, clip, m, t);
                else if (p.Tex != null) Piece(p, w, m, clip.At("ripple", t, 1));
            }
            Hold(world, clip); if (inside) { Bury(px, hole); Piece(burrow[1], ground, m, 0); } Dirt(px, clip.At("dirt", t, 0));
        }
        Part[] burrow; int[] under = new int[0];
        /// <summary>Takes away whatever is below the near edge of the opening.</summary>
        void Bury(double px, double hole)
        {
            double rx = CodeDrawn.HoleX * px * (.35 + .65 * hole), ry = CodeDrawn.HoleR * px * hole, cy = oy + CodeDrawn.HoleY * px * hole;
            for (int x = 0; x < bw; x++) { double u = (x + .5 - ox) / rx, edge = cy + (Math.Abs(u) < 1 ? ry * Math.Sqrt(1 - u * u) : 0); for (int y = Math.Max(0, (int)Math.Round(edge)); y < bh; y++) buf[y * bw + x] = under[y * bw + x]; }
        }
        static readonly int[] Earth = { unchecked((int)0xFF8B6339), unchecked((int)0xFF753E2F), unchecked((int)0xFF9F7F59), unchecked((int)0xFF34281F) };
        /// <summary>Clods thrown out of the hole; u runs 0 to 1 from the kick to the landing.</summary>
        void Dirt(double px, double u)
        {
            if (u <= .01 || u >= .99) return; var r = new Random(4); for (int i = 0; i < 24; i++)
            { double a = r.NextDouble(), b = r.NextDouble(), d = r.NextDouble(), way = i % 2 == 0 ? 1 : -1, x = way * (6 + 30 * d + (8 + 44 * b) * u), up = 45 + 105 * a, y = CodeDrawn.HoleY - up * u + (up + 8) * u * u; Dot(px, x, y, 2.2 + 2.2 * b, Earth[i % 4]); }
        }

        static readonly double[] Sine = Enumerable.Range(0, 4096).Select(i => Math.Sin(i * Math.PI / 2048)).ToArray();
        static double Clamp(double v, double a, double b) { return v < a ? a : v > b ? b : v; }

        void Bounds(Mat w, double l, double t, double r, double b, out int x0, out int y0, out int x1, out int y1)
        {
            double[] xs = { w.A * l + w.C * t + w.E, w.A * r + w.C * t + w.E, w.A * l + w.C * b + w.E, w.A * r + w.C * b + w.E }, ys = { w.B * l + w.D * t + w.F, w.B * r + w.D * t + w.F, w.B * l + w.D * b + w.F, w.B * r + w.D * b + w.F };
            x0 = (int)Clamp(xs.Min() - 1, 0, bw); x1 = (int)Clamp(xs.Max() + 2, 0, bw); y0 = (int)Clamp(ys.Min() - 1, 0, bh); y1 = (int)Clamp(ys.Max() + 2, 0, bh);
            if (x1 > x0 && y1 > y0) { ux0 = Math.Min(ux0, x0); uy0 = Math.Min(uy0, y0); ux1 = Math.Max(ux1, x1); uy1 = Math.Max(uy1, y1); }
        }

        void Piece(Part p, Mat w, Mood m, double ripple)
        {
            var tex = fine ? p.Tex : p.Tex.Half; double u = fine ? c.Unit : c.Unit / 2, l = -p.Px, t = -p.Py, r = tex.W / u - p.Px, b = tex.H / u - p.Py, pad = p.Amp > 0 ? p.Amp * 1.5 : 0;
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
                    if (s != 0) buf[y * bw + x] = Over(s, buf[y * bw + x]);
                }
        }

        void Eye(Part p, Mat w, Clip clip, Mood m, double t)
        {
            double u = fine ? c.Unit : c.Unit / 2; Tex maskTex = fine ? p.MaskTex : p.MaskTex.Half, pupilTex = fine ? p.PupilTex : p.PupilTex.Half; int x0, y0, x1, y1;
            Bounds(w, p.Cx - 16, p.Cy - 16, p.Cx + 16, p.Cy + 16, out x0, out y0, out x1, out y1);
            double gazeX = Clamp(m.GazeX * m.Look + clip.At("gaze.x", t, 0) * (1 - m.Look), -1, 1), gazeY = Clamp(m.GazeY * m.Look + clip.At("gaze.y", t, 0) * (1 - m.Look), -1, 1);
            double lookX = gazeX * p.Tx, lookY = gazeY * p.Ty, lid = Math.Max(clip.At("lid", t, 0), m.Blink), happy = clip.At("happy", t, 0); double hy = p.Travel;
            double big = 1 + m.Hover * 0.06 + clip.At("pupil", t, 0);
            var q = w.Inverse();
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    double X = q.A * (x + .5) + q.C * (y + .5) + q.E, Y = q.B * (x + .5) + q.D * (y + .5) + q.F, sx = (X + p.Px) * u - .5, sy = (Y + p.Py) * u - .5;
                    int mask = Sample(maskTex, sx, sy); int a = mask >> 24 & 255; if (a == 0) continue;
                    double v = (Y - p.Cy) / hy, h = (X - p.Cx) / (hy * p.Travel / p.Travel); int s;
                    if (happy > 0.5) { double arc = 0.25 - 0.55 * (1 - h * h); s = Math.Abs(v - arc) < 0.13 ? c.Skin.Line : lidColour; }
                    else
                    {
                        double edge = -1.05 + lid * 1.5 - (lid > 0.9 ? 0 : 0.12 * h * h) + (lid > 0.9 ? -0.28 * h * h : 0);
                        if (lid > 0.02 && v < edge) s = v > edge - 0.17 ? c.Skin.Line : lidColour;
                        else if (lid > 0.9) s = lidColour;
                        else
                        {
                            s = mask; int pu = Sample(pupilTex, ((X - lookX - p.Cx) / big + p.Cx + p.Px) * u - .5, ((Y - lookY - p.Cy) / big + p.Cy + p.Py) * u - .5); if (pu != 0) s = Over(Scale(pu, a), mask);
                            buf[y * bw + x] = Over(s, buf[y * bw + x]); continue;
                        }
                    }
                    buf[y * bw + x] = Over(Scale(s, a), buf[y * bw + x]);
                }
        }

        static int Scale(int c, int a)
        { return ((int)((uint)c >> 24) * a / 255) << 24 | ((c >> 16 & 255) * a / 255) << 16 | ((c >> 8 & 255) * a / 255) << 8 | (c & 255) * a / 255; }
        static int Over(int s, int d)
        {
            int a = 255 - (int)((uint)s >> 24); if (a == 0 || d == 0) return s;
            uint rb = (uint)(d & 0xFF00FF) * (uint)a + 0x800080, ag = ((uint)d >> 8 & 0xFF00FF) * (uint)a + 0x800080;
            rb = (rb + (rb >> 8 & 0xFF00FF)) >> 8 & 0xFF00FF; ag = (ag + (ag >> 8 & 0xFF00FF)) & 0xFF00FF00;
            return s + (int)(rb | ag);
        }
        static int Sample(Tex t, double x, double y)
        {
            int ix = (int)(x + 1000) - 1000, iy = (int)(y + 1000) - 1000; if (ix < -1 || iy < -1 || ix >= t.W || iy >= t.H) return 0;
            uint a, b, c, d; if (ix >= 0 && iy >= 0 && ix < t.W - 1 && iy < t.H - 1) { int i = iy * t.W + ix; var p = t.Px; a = (uint)p[i]; b = (uint)p[i + 1]; c = (uint)p[i + t.W]; d = (uint)p[i + t.W + 1]; } else { a = At(t, ix, iy); b = At(t, ix + 1, iy); c = At(t, ix, iy + 1); d = At(t, ix + 1, iy + 1); } if ((a | b | c | d) == 0) return 0;
            uint fx = (uint)((x - ix) * 256), fy = (uint)((y - iy) * 256), w1 = (256 - fx) * (256 - fy) >> 8, w2 = fx * (256 - fy) >> 8, w3 = (256 - fx) * fy >> 8, w4 = 256 - w1 - w2 - w3;
            uint rb = ((a & 0xFF00FF) * w1 + (b & 0xFF00FF) * w2 + (c & 0xFF00FF) * w3 + (d & 0xFF00FF) * w4) >> 8 & 0xFF00FF;
            uint ag = (a >> 8 & 0xFF00FF) * w1 + (b >> 8 & 0xFF00FF) * w2 + (c >> 8 & 0xFF00FF) * w3 + (d >> 8 & 0xFF00FF) * w4 & 0xFF00FF00;
            return (int)(rb | ag);
        }
        static uint At(Tex t, int x, int y) { return x < 0 || y < 0 || x >= t.W || y >= t.H ? 0 : (uint)t.Px[y * t.W + x]; }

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
