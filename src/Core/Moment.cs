using System;

namespace PerchPixies.Core
{
    /// <summary>
    /// Turns what the brain is doing into the mood for one drawing: the mane and clothes lagging behind, blinking, and the fountain rising.
    /// The desktop, the films and the tests all use this, so they show the same pet.
    /// </summary>
    public sealed class Moment
    {
        readonly Brain pet; readonly Random rnd; double blinkAt = 3, swing, speed, lastX, lastGaze, spout; bool begun; string drawn;
        public Moment(Brain pet, Random rnd) { this.pet = pet; this.rnd = rnd; }

        /// <param name="step">seconds since the last drawing</param> <param name="px">screen pixels per art unit</param>
        public Mood Next(double now, double step, double px)
        {
            if (!begun) { begun = true; lastX = pet.X; } drawn = pet.Clip;
            var m = new Mood { Time = now, ClipTime = pet.ClipTime, Lift = pet.ManeLift, Hover = pet.HoverLift, Still = pet.Still, FaceLeft = pet.Facing < 0, Look = pet.Gaze == Gaze.None ? 0 : 1, GazeX = pet.GazeX, GazeY = pet.GazeY, Lean = pet.Lean };
            // the mane lags behind when he moves or turns, swings past, then settles. Both are speeds, so it looks the same however often he is drawn
            double per = Math.Max(.03, step), moving = (pet.X - lastX) / per / px, pull = moving * pet.Facing * .12 + (m.GazeY - lastGaze) / per * 1.35; m.Pull = Clamp(moving, 160); lastX = pet.X; lastGaze = m.GazeY;
            for (double t = 0; t < step; t += .015) { speed += (Clamp(-pull, 40) * 40 - swing * 60 - speed * 6) * .015; swing += speed * .015; } m.HeadSwing = Clamp(swing, 22);
            if (now > blinkAt + .13) blinkAt = now + 1.5 + rnd.NextDouble() * 5; m.Blink = !pet.Still && now >= blinkAt ? 1 : 0;
            Water(m, step); return m;
        }
        void Water(Mood m, double step)
        {
            bool any = pet.Fountain || pet.Clip == "drink"; if (pet.Clip == "sprayed" && pet.ClipTime < .1) spout = 0;
            spout = Math.Max(0, Math.Min(1, spout + (any && !pet.FountainLeaving ? step * 4 : -step * 2)));
            m.FountainUp = spout; m.FountainSide = pet.FountainSide; m.Jet = pet.FountainLeaving || !any ? 0 : pet.Clip == "drink" ? 2 : 1;
        }
        /// <summary>Seconds the last drawing may stay on screen.</summary>
        /// <param name="calm">what the body says it can do with when nothing special goes on</param>
        public double Wait(bool carried, double calm) { return pet.Still ? .25 : pet.Passing || drawn != pet.Clip || carried || pet.Fountain ? .03 : calm; }
        static double Clamp(double v, double most) { return Math.Max(-most, Math.Min(most, v)); }
    }
}
