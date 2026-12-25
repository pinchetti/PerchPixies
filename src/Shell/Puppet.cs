using System;
using System.Collections.Generic;
using System.Linq;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>A body made of painted pieces, like Johnny's: moves the pieces, ripples the mane, and leads the eyes.</summary>
    public sealed class Puppet : IBody
    {
        readonly Character c; Canvas on; int lidColour; string lastPose, lastName = ""; bool posed, looks; double changed = -9;
        public Puppet(Character c) { this.c = c; }
        public bool Smooth { get { return false; } } public bool Mirrors { get { return true; } }
        public double Now { get; private set; }
        public double LengthOf(Clip clip) { return clip.Length; }
        public double Gap(Clip clip, bool near) { bool calm = clip.Name == "rest" || clip.Name == "asleep" || clip.Name == "work" || clip.Name == "droopy"; return near || !calm ? .03 : clip.Name == "asleep" ? .14 : .083; }

        public void Draw(Clip clip, Mood m, Canvas canvas, Tex card)
        {
            on = canvas; double px = on.Scale; Now = m.ClipTime; lidColour = on.Painted ? c.Skin.LidPainted : c.Skin.Lid;
            var parts = c.PartsFor(clip); double t = m.ClipTime; if (m.Still) t = clip.Length * (clip.Loop ? 0.25 : 0.5);
            var world = new Dictionary<string, Mat>();
            double breath = m.Still ? 0 : Math.Sin(m.Time * 2.1) * m.Breath;
            var root = Mat.Make(on.Ox, on.Oy, 0, px, px) * Mat.Make(clip.At("root.x", t, 0), clip.At("root.y", t, 0), clip.At("root.rot", t, 0), clip.At("root.sx", t, 1) * (1 - breath * 0.004), clip.At("root.sy", t, 1) * (1 + breath * 0.008));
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
                double hx = p.Name == "head" ? m.Seen(m.GazeX, Mirrors) * 1.6 * m.Look : 0;
                world[p.Name] = up * Mat.Make(p.Ax + clip.At(n + "x", t, 0) + hx, p.Ay + clip.At(n + "y", t, 0), rot, p.Sx * clip.At(n + "sx", t, 1), p.Sy * clip.At(n + "sy", t, 1));
            }
            double hole = clip.At("hole", t, 0); bool inside = hole > .02 && clip.At("bury", t, 0) > .5; Mat ground = Mat.Make(on.Ox, on.Oy, 0, px * (.35 + .65 * hole), px * hole);
            if (hole > .02) { if (burrow == null) burrow = CodeDrawn.Burrow(); on.Piece(burrow[0], ground, m, 0); if (inside) { if (under.Length != on.Px.Length) under = new int[on.Px.Length]; Array.Copy(on.Px, under, on.Px.Length); } else on.Piece(burrow[1], ground, m, 0); }
            foreach (var p in parts.OrderBy(q => q.Z))
            {
                if (clip.At(p.Name + ".show", t, 1) < 0.5) continue;
                var w = world[p.Name];
                if (p.Kind == "eye") Eye(p, w, clip, m, t);
                else if (p.Tex != null) on.Piece(p, w, m, clip.At("ripple", t, 1));
            }
            if (card != null) Hold(world, card, clip.Name == "hold_up", m); if (inside) { Bury(px, hole); on.Piece(burrow[1], ground, m, 0); } Dirt(clip.At("dirt", t, 0));
        }
        Part[] burrow; int[] under = new int[0];
        /// <summary>Takes away whatever is below the near edge of the opening.</summary>
        void Bury(double px, double hole)
        {
            double rx = CodeDrawn.HoleX * px * (.35 + .65 * hole), ry = CodeDrawn.HoleR * px * hole, cy = on.Oy + CodeDrawn.HoleY * px * hole;
            for (int x = 0; x < on.W; x++) { double u = (x + .5 - on.Ox) / rx, edge = cy + (Math.Abs(u) < 1 ? ry * Math.Sqrt(1 - u * u) : 0); for (int y = Math.Max(0, (int)Math.Round(edge)); y < on.H; y++) on.Px[y * on.W + x] = under[y * on.W + x]; }
        }
        static readonly int[] Earth = { unchecked((int)0xFF8B6339), unchecked((int)0xFF753E2F), unchecked((int)0xFF9F7F59), unchecked((int)0xFF34281F) };
        /// <summary>Clods thrown out of the hole; u runs 0 to 1 from the kick to the landing.</summary>
        void Dirt(double u)
        {
            if (u <= .01 || u >= .99) return; var r = new Random(4); for (int i = 0; i < 24; i++)
            { double a = r.NextDouble(), b = r.NextDouble(), d = r.NextDouble(), way = i % 2 == 0 ? 1 : -1, x = way * (6 + 30 * d + (8 + 44 * b) * u), up = 45 + 105 * a, y = CodeDrawn.HoleY - up * u + (up + 8) * u * u; on.Dot(x, y, 2.2 + 2.2 * b, Earth[i % 4]); }
        }

        void Hold(Dictionary<string, Mat> world, Tex card, bool both, Mood m)
        {
            Mat far = world.ContainsKey("arm_far") ? world["arm_far"] : world["root"], near = world.ContainsKey("arm_near") ? world["arm_near"] : far;
            Func<Mat, double[], double[]> at = (q, h) => new[] { q.A * h[0] + q.C * h[1] + q.E, q.B * h[0] + q.D * h[1] + q.F }; var a = at(far, c.HandFar);
            if (both) { var b = at(near, c.HandNear); a[0] = (a[0] + b[0]) / 2; a[1] = (a[1] + b[1]) / 2; }
            double k = Math.Sqrt(world["root"].A * world["root"].A + world["root"].B * world["root"].B); var w = Mat.Make(a[0], a[1], both ? 0 : 6, m.Seen(k, Mirrors), k);
            on.Card(card, w, both ? .95 : .8);
        }

        void Eye(Part p, Mat w, Clip clip, Mood m, double t)
        {
            double u = on.Fine ? c.Unit : c.Unit / 2; Tex maskTex = on.Fine ? p.MaskTex : p.MaskTex.Half, pupilTex = on.Fine ? p.PupilTex : p.PupilTex.Half; int x0, y0, x1, y1;
            on.Bounds(w, p.Cx - 16, p.Cy - 16, p.Cx + 16, p.Cy + 16, out x0, out y0, out x1, out y1);
            double gazeX = Canvas.Clamp(m.Seen(m.GazeX, Mirrors) * m.Look + clip.At("gaze.x", t, 0) * (1 - m.Look), -1, 1), gazeY = Canvas.Clamp(m.GazeY * m.Look + clip.At("gaze.y", t, 0) * (1 - m.Look), -1, 1);
            double lookX = gazeX * p.Tx, lookY = gazeY * p.Ty, lid = Math.Max(clip.At("lid", t, 0), m.Blink), happy = clip.At("happy", t, 0); double hy = p.Travel;
            double big = 1 + m.Hover * 0.06 + clip.At("pupil", t, 0);
            var q = w.Inverse();
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    double X = q.A * (x + .5) + q.C * (y + .5) + q.E, Y = q.B * (x + .5) + q.D * (y + .5) + q.F, sx = (X + p.Px) * u - .5, sy = (Y + p.Py) * u - .5;
                    int mask = Canvas.Sample(maskTex, sx, sy); int a = mask >> 24 & 255; if (a == 0) continue;
                    double v = (Y - p.Cy) / hy, h = (X - p.Cx) / (hy * p.Travel / p.Travel); int s;
                    if (happy > 0.5) { double arc = 0.25 - 0.55 * (1 - h * h); s = Math.Abs(v - arc) < 0.13 ? c.Skin.Line : lidColour; }
                    else
                    {
                        double edge = -1.05 + lid * 1.5 - (lid > 0.9 ? 0 : 0.12 * h * h) + (lid > 0.9 ? -0.28 * h * h : 0);
                        if (lid > 0.02 && v < edge) s = v > edge - 0.17 ? c.Skin.Line : lidColour;
                        else if (lid > 0.9) s = lidColour;
                        else
                        {
                            s = mask; int pu = Canvas.Sample(pupilTex, ((X - lookX - p.Cx) / big + p.Cx + p.Px) * u - .5, ((Y - lookY - p.Cy) / big + p.Cy + p.Py) * u - .5); if (pu != 0) s = Canvas.Over(Canvas.Fade(pu, a), mask);
                            on.Px[y * on.W + x] = Canvas.Over(s, on.Px[y * on.W + x]); continue;
                        }
                    }
                    on.Px[y * on.W + x] = Canvas.Over(Canvas.Fade(s, a), on.Px[y * on.W + x]);
                }
        }
    }
}
