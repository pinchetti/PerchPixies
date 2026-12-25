using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>
    /// Moves a code-drawn character. Whatever she is doing when something new begins, the gap between the two poses closes smoothly,
    /// carrying on at the speed she was already moving. Sitting down and getting up are movements of their own.
    /// </summary>
    public sealed class CodeBody : IBody
    {
        const int N = (int)J.Count;
        readonly Character c; readonly ICodeDrawn art; readonly Ink ink = new Ink(); readonly Trail trail = new Trail();
        readonly double[] cur, vel = new double[N], off = new double[N], offV = new double[N], goal = new double[N], show = new double[N];
        string name; string stance = "stand", heading = "stand"; Clip bridge; double bridgeT, skipped, last = -1, look, gx, gy, clipLast; bool left, begun; int way = 1; // -1 when facing left without a mirror
        static readonly double[] Quick = Joints.All.Select(j => j.Quick).ToArray(); static readonly bool[] Small = Joints.All.Select(j => j.Range == Range.One).ToArray();
        public CodeBody(Character c, ICodeDrawn art) { this.c = c; this.art = art; ease = c.Ease; cur = (double[])ease.Clone(); }
        public bool Smooth { get { return true; } } public bool Mirrors { get { return !art.Handed; } }
        public double LengthOf(Clip clip) { return Seated(clip).Length; }
        public double Gap(Clip clip, bool near) { return 1 / Rate; }
        /// <summary>Pictures a second worth drawing: smooth when something moves fast, few when she only breathes.</summary>
        double Rate
        {
            get
            {
                double v = Math.Abs(trail.HairV[4]) * .5; for (int i = 0; i < N; i++) if (i != (int)J.lid && i != (int)J.hair) v = Math.Max(v, Math.Abs(vel[i]) * (Small[i] ? 45 : 1)); v = Math.Max(v, Math.Max(gazeV, Math.Abs(show[(int)J.lid] - lidWas) * 300));
                return v > 45 ? 32 : v > 14 ? 22 : 11;
            }
        }
        /// <summary>How far into the clip the drawing is. Behind the brain's own clock when getting up came first.</summary>
        public double Now { get; private set; }
        double gazeV, lidWas;
        void Aim(Clip k, double t) { var e = ease; for (int i = 0; i < N; i++) goal[i] = e[i]; foreach (var kv in k.Tracks) { int j; if (Joints.Named.TryGetValue(kv.Key, out j)) goal[j] = k.Flow(kv.Key, t); } if (left && art.Handed && k.Turns != Turns.None) Joints.Face(goal, k.Turns == Turns.All); }
        readonly double[] ease;
        void Rebase() { for (int i = 0; i < N; i++) { off[i] = cur[i] - goal[i]; offV[i] = vel[i]; } }

        Clip Seated(Clip clip) { Clip sat; return stance == "sit" && heading == "sit" && c.Clips.TryGetValue(clip.Name + "_sit", out sat) ? sat : clip; }
        /// <summary>Moves on to this moment and gives the pose to draw: one number per joint.</summary>
        public double[] Step(Clip clip, Mood m) { Move(clip, m); return show; }
        void Move(Clip clip, Mood m)
        {
            double dt = begun ? Math.Max(0, Math.Min(.3, m.Time - last)) : 0; last = m.Time; bool changed = false;
            // some things can be done sitting down
            clip = Seated(clip);
            bool turned = begun && m.FaceLeft != left; left = m.FaceLeft; art.Flipped = left && !art.Handed; way = left && art.Handed ? -1 : 1;
            if (m.Still) { bridge = null; stance = heading = clip.Stance; Aim(clip, clip.Length * (clip.Loop ? .25 : .5)); goal.CopyTo(cur, 0); Array.Clear(off, 0, N); Array.Clear(vel, 0, N); begun = true; name = clip.Name; cur.CopyTo(show, 0); return; }
            if (turned) { if (!art.Handed) { Joints.Swap(cur); Joints.Swap(vel); } changed = true; } // mirrored with the picture, or eased round
            if (clip.Name != name || m.ClipTime + .05 < clipLast && !clip.Loop) { name = clip.Name; changed = true; skipped = 0; } clipLast = m.ClipTime;
            if (clip.Stance != heading)
            {
                Clip b; heading = clip.Stance; changed = true;
                if (begun && !clip.Sudden && stance != heading && c.Clips.TryGetValue(stance + "_to_" + heading, out b)) { bridge = b; bridgeT = 0; } else { bridge = null; stance = heading; }
            }
            if (bridge != null) { bridgeT += dt; if (bridgeT >= bridge.Length) { bridge = null; stance = heading; changed = true; skipped = m.ClipTime; } }
            Now = bridge != null ? 0 : Math.Max(0, m.ClipTime - skipped); if (bridge != null) Aim(bridge, bridgeT); else Aim(clip, Now);
            if (clip.Cut && changed) { bridge = null; stance = heading = clip.Stance; begun = false; Array.Clear(off, 0, N); Array.Clear(offV, 0, N); Array.Clear(vel, 0, N); Aim(clip, m.ClipTime); } // she was not on screen, so there is nothing to join on to
            if (!begun) { goal.CopyTo(cur, 0); begun = true; } else if (changed) Rebase();
            for (int i = 0; i < N; i++)
            {   // the gap closes like a well-damped spring
                double w = Quick[i], x0 = off[i], v0 = offV[i], e = Math.Exp(-w * dt), k = v0 + w * x0; off[i] = (x0 + k * dt) * e; offV[i] = (v0 - w * k * dt) * e;
                double next = goal[i] + off[i]; if (dt > 1e-4) vel[i] = vel[i] * .3 + (next - cur[i]) / dt * .7; cur[i] = next;
            }
            Trails(m, dt); Alive(clip, m, dt);
        }
        double D(J j) { return vel[(int)j]; }

        /// <summary>Hair and cloth follow late: every link chases the one before it.</summary>
        void Trails(Mood m, double dt)
        {
            double push = -(D(J.rootX) * .10 + D(J.hipX) * .12 + D(J.lean) * .10 + D(J.headYaw) * .05 + D(J.headTurn) * .08 + m.Pull * way * .22); push = Math.Max(-38, Math.Min(38, push));
            for (double t = dt; t > 1e-6; t -= .012)
            {
                double h = Math.Min(.012, t), lead = push; for (int i = 0; i < 5; i++) { double k = 74 - i * 10; trail.HairV[i] += ((lead * (.3 + i * .22) - trail.Hair[i]) * k - trail.HairV[i] * (6.4 - i * .5)) * h; trail.Hair[i] += trail.HairV[i] * h; lead = lead * .6 + trail.Hair[i] * .4; }
                for (int i = 0; i < 2; i++) { trail.ClothV[i] += ((push * .8 - trail.Cloth[i]) * (90 - i * 35) - trail.ClothV[i] * 7) * h; trail.Cloth[i] += trail.ClothV[i] * h; }
            }
        }
        /// <summary>What never stops: breathing, a slow shift of weight, blinking, and following the cursor.</summary>
        void Alive(Clip clip, Mood m, double dt)
        {
            lidWas = show[(int)J.lid]; double yawWas = headWas; cur.CopyTo(show, 0); double t = m.Time, b = Math.Sin(t * 1.9) * m.Breath; Action<J, double> add = (j, v) => show[(int)j] += v;
            add(J.tall, b * .009); add(J.armNear, -b * 1.1); add(J.armFar, b * 1.1); add(J.headY, -b * .35); add(J.lean, Math.Sin(t * .62) * .8); add(J.headTurn, Math.Sin(t * .47 + 1) * 1.1); add(J.hair, Math.Sin(t * .8) * 2);
            double follow = clip.At("follow", m.ClipTime, 1) * (bridge != null ? .4 : 1), soft = 1 - Math.Exp(-dt * 9); look += ((m.Look > 0 ? follow : 0) - look) * soft; if (m.Look > 0) { gx += (m.GazeX * way - gx) * soft; gy += (m.GazeY - gy) * soft; }
            Action<J, double> toward = (j, v) => show[(int)j] += (v - show[(int)j]) * look; toward(J.headYaw, 6 * way + gx * 50); toward(J.headPitch, gy < 0 ? -gy * 44 : -gy * 26); toward(J.gazeX, gx * .8); toward(J.gazeY, gy * .9); headWas = show[(int)J.headYaw] + show[(int)J.headPitch]; gazeV = look > .01 && dt > 1e-4 ? Math.Abs(headWas - yawWas) / dt : 0; if (look > .01) { add(J.headTurn, gx * gy * 5 * look); add(J.brow, -gy * .35 * look); }
            add(J.lift, Math.Max(-.5, Math.Min(.9, D(J.rootY) * .006)) + m.Lift * .10); add(J.wide, m.Hover * .3); add(J.smile, m.Hover * .25);
            if (m.Blink > 0) { show[(int)J.lid] = Math.Max(show[(int)J.lid], 1); } show[(int)J.behind] = Math.Max(-1, Math.Min(1, show[(int)J.behind]));
            double lid = show[(int)J.lid]; blink += (lid - blink) * (1 - Math.Exp(-dt * (lid > blink ? 45 : 22))); show[(int)J.lid] = blink;
        }
        double blink = .16, headWas;

        public void Draw(Clip clip, Mood m, Canvas on, Tex card)
        {
            Move(clip, m); ink.Begin(on.W, on.H, on.Scale, on.Ox, on.Oy); art.Draw(ink, show, trail, m.Still ? 0 : m.Time); ink.CopyTo(on.Px); on.X0 = ink.X0; on.Y0 = ink.Y0; on.X1 = ink.X1; on.Y1 = ink.Y1;
            if (card == null) return; bool both = clip.Name == "hold_up"; V a = both ? V.Mix(art.FarPaw, art.NearPaw, .5) : art.FarPaw; double px = on.Scale; // between both hands, or beside the raised one
            on.Card(card, Mat.Make(on.Ox + a.X * px, on.Oy + a.Y * px, both ? 0 : 6, left && Mirrors ? -px : px, px), .8);
        }
    }
}
