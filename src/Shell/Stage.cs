using System;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>Sets the scenery for what the brain is doing: the fountain rising, and its jet.</summary>
    public sealed class Stage
    {
        readonly Brain brain; readonly Painter painter; double spout;
        public Stage(Brain b, Painter p) { brain = b; painter = p; }

        public void Water(double dt)
        {
            bool any = brain.Fountain || brain.Clip == "drink"; if (brain.Clip == "sprayed" && brain.ClipTime < .1) spout = 0;
            spout = Math.Max(0, Math.Min(1, spout + (any && !brain.FountainLeaving ? dt * 4 : -dt * 2)));
            painter.FountainUp = spout; painter.FountainSide = brain.FountainSide * brain.Facing; painter.Jet = brain.FountainLeaving || !any ? 0 : brain.Clip == "drink" ? 2 : 1;
        }
    }
}
