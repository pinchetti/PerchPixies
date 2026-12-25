using System;
using System.Collections.Generic;

namespace PerchPixies.Shell
{
    /// <summary>
    /// Moves a code-drawn character. Whatever she is doing when something new begins, the gap between the two poses closes smoothly,
    /// carrying on at the speed she was already moving. Sitting down and getting up are movements of their own.
    /// </summary>
    public sealed class CodeBody
    {
        const int N = (int)J.Count;
        readonly Character c; public readonly ICodeDrawn Art; readonly Ink ink = new Ink(); readonly Trail trail = new Trail();
        readonly double[] cur, vel = new double[N], off = new double[N], offV = new double[N], goal = new double[N], show = new double[N];
        string name; string stance = "stand", heading = "stand"; Clip bridge; double bridgeT, skipped, last = -1, look, gx, gy, still, clipLast; bool left, begun;
        static readonly double[] Quick = Quickness();
        public CodeBody(Character c, ICodeDrawn art) { this.c = c; Art = art; ease = c.Ease; cur = (double[])ease.Clone(); }
        /// <summary>Still on her way into a pose, so she needs drawing often.</summary>
        public bool Moving { get { return still < .4; } }
        /// <summary>Pictures a second worth drawing: smooth when something moves fast, few when she only breathes.</summary>
        public double Rate
        {
            get
            {
                double v = Math.Abs(trail.HairV[4]) * .5; for (int i = 0; i < N; i++) if (i != (int)J.lid && i != (int)J.hair) v = Math.Max(v, Math.Abs(vel[i]) * (Small[i] ? 45 : 1)); v = Math.Max(v, Math.Max(gazeV, Math.Abs(show[(int)J.lid] - lidWas) * 300));
                return v > 45 ? 32 : v > 14 ? 22 : 11;
            }
        }
        /// <summary>How far into the clip the drawing is. Behind the brain's own clock when getting up came first.</summary>
        public double Now { get; private set; }
        double gazeV, lidWas; static readonly bool[] Small = Smalls();
        /// <summary>Joints that run from 0 to 1 instead of in degrees or art units.</summary>
        static bool[] Smalls() { var b = new bool[N]; foreach (var j in new[] { J.tall, J.rootSx, J.rootSy, J.gazeX, J.gazeY, J.happy, J.wide, J.brow, J.worry, J.smile, J.open, J.reachNear, J.reachFar, J.flare, J.lift, J.behind, J.wheat, J.star, J.scroll, J.quill, J.moon, J.halo, J.veil, J.depth, J.clump, J.part, J.wax, J.wane, J.axe, J.steam, J.axeGrip, J.axeSide, J.dust, J.whet }) b[(int)j] = true; return b; }
        /// <summary>For checks: the pose last drawn.</summary>
        public double[] Shown { get { return show; } }

        static double[] Quickness()
        {   // eyes lead, then the head and hands, then the weight of the body
            var q = new double[N]; for (int i = 0; i < N; i++) q[i] = 9; Action<double, J[]> s = (v, js) => { foreach (var j in js) q[(int)j] = v; };
            s(20, new[] { J.lid, J.happy, J.wide, J.gazeX, J.gazeY, J.open, J.brow }); s(12, new[] { J.headYaw, J.headPitch, J.headTurn, J.smile, J.worry }); s(10, new[] { J.armNear, J.armFar }); s(8.5, new[] { J.elbowNear, J.elbowFar, J.handNear, J.handFar }); s(7.5, new[] { J.hipX, J.hipY, J.lean, J.bend, J.tall });
            s(14, new[] { J.wheat, J.scroll, J.quill, J.star, J.frontFar, J.backNear, J.steam, J.dust, J.whet }); s(9, new[] { J.axe, J.axeTurn, J.axeGrip, J.axeSide }); s(6, new[] { J.moon, J.halo, J.behind, J.blush }); s(4, new[] { J.hair, J.zed }); s(30, new[] { J.veil, J.depth, J.clump, J.part, J.wax, J.wane }); s(16, new[] { J.rootX, J.rootY, J.rootTurn, J.rootSx, J.rootSy }); return q;
        }
        void Aim(Clip k, double t) { var e = ease; for (int i = 0; i < N; i++) goal[i] = e[i]; foreach (var kv in k.Tracks) { int j; if (Joints.Named.TryGetValue(kv.Key, out j)) goal[j] = k.Flow(kv.Key, t); } }
        readonly double[] ease;
        void Rebase() { for (int i = 0; i < N; i++) { off[i] = cur[i] - goal[i]; offV[i] = vel[i]; } still = 0; }

        public Clip Seated(Clip clip) { Clip sat; return stance == "sit" && heading == "sit" && c.Clips.TryGetValue(clip.Name + "_sit", out sat) ? sat : clip; }
        void Step(Clip clip, Mood m)
        {
            double dt = begun ? Math.Max(0, Math.Min(.3, m.Time - last)) : 0; last = m.Time; bool changed = false;
            // some things can be done sitting down
            clip = Seated(clip);
            if (m.Still) { bridge = null; stance = heading = clip.Stance; Aim(clip, clip.Length * (clip.Loop ? .25 : .5)); goal.CopyTo(cur, 0); Array.Clear(off, 0, N); Array.Clear(vel, 0, N); left = m.FaceLeft; begun = true; name = clip.Name; cur.CopyTo(show, 0); still = 1; return; }
            if (begun && m.FaceLeft != left) { Joints.Swap(cur); Joints.Swap(vel); changed = true; } left = m.FaceLeft; Art.Flipped = left;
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
            double far = 0;
            for (int i = 0; i < N; i++)
            {   // the gap closes like a well-damped spring
                double w = Quick[i], x0 = off[i], v0 = offV[i], e = Math.Exp(-w * dt), k = v0 + w * x0; off[i] = (x0 + k * dt) * e; offV[i] = (v0 - w * k * dt) * e;
                double next = goal[i] + off[i]; if (dt > 1e-4) vel[i] = vel[i] * .3 + (next - cur[i]) / dt * .7; cur[i] = next; far = Math.Max(far, Math.Abs(off[i]));
            }
            still = far > .6 || bridge != null ? 0 : still + dt; Trails(m, dt); Alive(clip, m, dt);
        }
        double D(J j) { return vel[(int)j]; }

        /// <summary>Hair and cloth follow late: every link chases the one before it.</summary>
        void Trails(Mood m, double dt)
        {
            double push = -(D(J.rootX) * .10 + D(J.hipX) * .12 + D(J.lean) * .10 + D(J.headYaw) * .05 + D(J.headTurn) * .08 + m.Pull * .22); push = Math.Max(-38, Math.Min(38, push));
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
            double follow = clip.At("follow", m.ClipTime, 1) * (bridge != null ? .4 : 1), soft = 1 - Math.Exp(-dt * 9); look += ((m.Look > 0 ? follow : 0) - look) * soft; if (m.Look > 0) { gx += (m.GazeX - gx) * soft; gy += (m.GazeY - gy) * soft; }
            Action<J, double> toward = (j, v) => show[(int)j] += (v - show[(int)j]) * look; toward(J.headYaw, 6 + gx * 50); toward(J.headPitch, gy < 0 ? -gy * 44 : -gy * 26); toward(J.gazeX, gx * .8); toward(J.gazeY, gy * .9); headWas = show[(int)J.headYaw] + show[(int)J.headPitch]; gazeV = look > .01 && dt > 1e-4 ? Math.Abs(headWas - yawWas) / dt : 0; if (look > .01) { add(J.headTurn, gx * gy * 5 * look); add(J.brow, -gy * .35 * look); }
            add(J.lift, Math.Max(-.5, Math.Min(.9, D(J.rootY) * .006)) + m.Lift * .10); add(J.wide, m.Hover * .3); add(J.smile, m.Hover * .25);
            if (m.Blink > 0) { show[(int)J.lid] = Math.Max(show[(int)J.lid], 1); } show[(int)J.behind] = Math.Max(-1, Math.Min(1, show[(int)J.behind]));
            double lid = show[(int)J.lid]; blink += (lid - blink) * (1 - Math.Exp(-dt * (lid > blink ? 45 : 22))); show[(int)J.lid] = blink;
        }
        double blink = .16, headWas;

        /// <summary>Draws her into the picture; s is screen pixels per art unit.</summary>
        public void Draw(Clip clip, Mood m, int[] buf, int w, int h, double s, double ox, double oy, out int x0, out int y0, out int x1, out int y1)
        { Step(clip, m); ink.Begin(w, h, s, ox, oy); Art.Draw(ink, show, trail, m.Still ? 0 : m.Time); ink.CopyTo(buf); x0 = ink.X0; y0 = ink.Y0; x1 = ink.X1; y1 = ink.Y1; }
    }
}