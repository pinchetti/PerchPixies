using System;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>Sets the scenery for what the brain is doing.</summary>
    public sealed class Stage
    {
        readonly Brain brain; readonly Painter painter; double spout; public int Side = 1;
        public Stage(Brain b, Painter p) { brain = b; painter = p; }

        /// <summary>The fountain comes up behind him and sprays his head; once he turns round it is in front (REQ-074).</summary>
        public void Water(Mood m, double dt)
        {
            bool any = brain.Fountain || brain.Clip == "drink";
            if (brain.Clip == "sprayed" && brain.ClipTime < .1) { Side = -brain.Facing; spout = 0; }
            else if (brain.Clip == "drink" && !brain.Fountain && brain.ClipTime < .1) Side = brain.Facing;
            if (brain.Clip == "drink" && brain.Fountain || brain.Clip == "turn" && brain.ClipTime > .34) brain.Facing = Side;
            m.FaceLeft = brain.Facing < 0; spout = Math.Max(0, Math.Min(1, spout + (any && !brain.FountainLeaving ? dt * 4 : -dt * 2)));
            painter.FountainUp = spout; painter.FountainSide = Side * brain.Facing; painter.Jet = brain.FountainLeaving || !any ? 0 : brain.Clip == "drink" ? 2 : 1;
        }
    }
}
