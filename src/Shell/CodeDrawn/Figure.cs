using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>The proportions of someone on two legs, in art units (Johnny is 144 of them tall).</summary>
    public sealed class Build
    {
        /// <summary>From the hips to the neck, and half the width of the body at seven heights along that.</summary>
        public double Back; public double[] Wide;
        /// <summary>The neck: its length, how much of the back's lean it follows, and how far the head comes forward when it looks sideways.</summary>
        public double Neck, NeckLean = .5, HeadForward;
        /// <summary>How much the head tips along with a leaning and with a bent back.</summary>
        public double TiltLean = .25, TiltBend;
        /// <summary>Which turn of the head counts as fully sideways, as a sine: 1 is a quarter turn, .5 a third of that.</summary>
        public double Sideways = 1;
        /// <summary>Where the arms begin: across the chest (-1 to 1) on the near and far side, how high up the back (0 to 1), and how far outside it.</summary>
        public double ShoulderNear = -1, ShoulderFar = 1, ShoulderHeight = .8, ShoulderOut;
        public double UpperArm, Forearm;
    }

    /// <summary>
    /// The bones of anyone with a back, a head, two arms and two legs: turns the pose numbers into points on the body, so that a new character is only
    /// proportions and drawing. Someone built differently (a spider, an octopus) does without it and implements ICodeDrawn directly.
    /// </summary>
    public abstract class Figure : ICodeDrawn
    {
        /// <summary>One arm: its three points, and which way the hand hangs in degrees.</summary>
        protected struct Limb { public V Shoulder, Elbow, Hand; public double Turn; public V Paw { get { return Hand + V.Down(Turn, 6); } } }

        readonly Build build; readonly Wash[] full, bold; double[] v;
        protected Ink k; protected Trail hang; protected double yaw, pitch, now;
        /// <summary>How far the head is turned sideways: 0 looks at you, positive is forward.</summary>
        protected double side;
        protected V hip, neck, head; protected V[] spine; protected Limb nearArm, farArm;
        /// <summary>1 when so small that only big shapes can be read, 0 when there is room for every detail.</summary>
        protected double small = -1;
        /// <summary>The finished picture will be mirrored. Whatever belongs on the character's own left or right has to change sides now.</summary>
        protected bool flipped;

        /// <param name="full">the paintbox for large sizes</param>
        /// <param name="bold">the same colours for desktop size, where close ones run together</param>
        protected Figure(Build build, Wash[] full, Wash[] bold) { this.build = build; this.full = full; this.bold = bold; }
        /// <summary>The colours for this size, in the order of the paintbox.</summary>
        protected abstract void Mixed(Wash[] w);
        /// <summary>Draws everything. The bones are in place.</summary>
        protected abstract void Paint();
        public virtual bool Handed { get { return false; } }
        public V NearPaw { get { return Root(nearArm.Paw); } } public V FarPaw { get { return Root(farArm.Paw); } }

        public void Draw(Ink ink, double[] pose, Trail trail, double time, bool flipped)
        {
            k = ink; v = pose; hang = trail; now = time; this.flipped = flipped; double to = Math.Max(0, Math.Min(1, (2.3 - k.S) / .8)); if (to != small) { small = to; Mixed(full.Select((f, i) => Wash.Mix(f, bold[i], to)).ToArray()); }
            yaw = this[J.headYaw]; pitch = this[J.headPitch]; side = Math.Sin(Math.Max(-90, Math.Min(90, yaw)) * Math.PI / 180) / build.Sideways; Bones(); Paint();
        }
        protected double this[J j] { get { return v[(int)j]; } }
        protected int Tone(int full, int bold) { return Ink.Mix(full, bold, small); } protected bool Tiny { get { return small > .5; } }

        void Bones()
        {
            hip = new V(this[J.hipX], -this[J.hipY]); double len = build.Back * this[J.tall], a = this[J.lean], b = this[J.bend]; spine = new V[7]; spine[0] = hip;
            for (int i = 1; i < 7; i++) { double t = (i - .5) / 6, d = a + b * (t * 2 - .7); spine[i] = spine[i - 1] - V.Down(-d, len / 6); }
            neck = spine[6]; double top = a + b * 1.3; head = neck - V.Down(-(top * build.NeckLean + this[J.headTurn] * .35), build.Neck) + new V(this[J.headX] + side * build.HeadForward, this[J.headY]);
            nearArm = Arm(build.ShoulderNear, -build.ShoulderOut, this[J.armNear], this[J.elbowNear], this[J.handNear], this[J.reachNear]); farArm = Arm(build.ShoulderFar, build.ShoulderOut, this[J.armFar], this[J.elbowFar], this[J.handFar], this[J.reachFar]);
        }
        Limb Arm(double across, double away, double arm, double elbow, double hand, double reach)
        { V s = On(across, build.ShoulderHeight) + new V(away, 0), e = s + V.Down(arm, build.UpperArm * reach); return new Limb { Shoulder = s, Elbow = e, Hand = e + V.Down(arm + elbow, build.Forearm * reach), Turn = arm + elbow + hand }; }
        /// <summary>Where the knee goes, given the hip and the foot. It never lets the two be further apart than the leg is long, nor nearer than closest.</summary>
        /// <param name="way">1 or -1: which side it bends to</param> <param name="angle">how far it is bent, in degrees</param>
        protected static V Knee(V from, V to, double thigh, double shin, double closest, int way, out double angle)
        {
            V d = to - from; double l = Math.Max(closest, Math.Min(thigh + shin - .2, d.Len)); angle = Math.Acos(Math.Max(-1, Math.Min(1, (thigh * thigh + l * l - shin * shin) / (2 * thigh * l)))) * 180 / Math.PI;
            return from + d.Unit.Turn(way * angle) * thigh;
        }

        // ---- from the body to the picture ----
        /// <summary>Every point goes through here last: the whole body moving, turning and stretching.</summary>
        protected V Root(V p) { return new V(p.X * this[J.rootSx], p.Y * this[J.rootSy]).Turn(this[J.rootTurn]) + new V(this[J.rootX], this[J.rootY]); }
        protected V[] R(params V[] p) { var o = new V[p.Length]; for (int i = 0; i < p.Length; i++) o[i] = Root(p[i]); return o; }
        /// <summary>Across the back at a height from hips (0) to neck (1), and the middle of it there.</summary>
        protected V Side(double h) { double x = h * 6; int i = Math.Max(0, Math.Min(5, (int)x)); return (spine[i + 1] - spine[i]).Unit.Side; }
        protected V Mid(double h) { double x = Math.Max(0, Math.Min(1, h)) * 6; int i = Math.Min(5, (int)x); return V.Mix(spine[i], spine[i + 1], x - i); }
        protected double Wide(double h) { return Ink.Lerp(build.Wide, h); }
        /// <summary>How far the chest turns along with the head, in radians.</summary>
        protected abstract double Twist { get; }
        /// <summary>A spot on the front of the body: u across from -1 to 1, h from hips to neck 0 to 1.</summary>
        protected V On(double u, double h) { double turn = Math.Asin(Math.Max(-1, Math.Min(1, u * .9))) + Twist; return Mid(h) + Side(h) * (Math.Sin(turn) * Wide(h)); }
        /// <summary>The same for a row of spots (u, h, u, h, ...), as they come in the picture.</summary>
        protected V[] Patch(params double[] uh) { var p = new V[uh.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = Root(On(uh[i * 2], uh[i * 2 + 1])); return p; }
        /// <summary>Cloth swings round the place it is fastened to, so it keeps its length. Degrees are positive to the right, as in Trail.</summary>
        protected static V Swing(V from, V p, double deg) { return from + (p - from).Turn(-deg); }
        /// <summary>Follows small numbers as they are and never goes past most, however hard he is pulled along.</summary>
        protected static double Soft(double deg, double most) { return most * Math.Tanh(deg / most); }
        /// <summary>Degrees the back leans over, and the head is tipped.</summary>
        protected double Lean() { V d = spine[6] - spine[0]; return Math.Atan2(d.X, -d.Y) * 180 / Math.PI; }
        protected double Tilt() { return this[J.headTurn] + this[J.lean] * build.TiltLean + this[J.bend] * build.TiltBend; }
    }
}
