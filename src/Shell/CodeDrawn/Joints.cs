using System;
using System.Collections.Generic;

namespace PerchPixies.Shell
{
    /// <summary>Everything about a code-drawn body that can move. A pose is one number for each, so any pose can flow into any other.</summary>
    public enum J
    {
        rootX, rootY, rootTurn, rootSx, rootSy,
        hipX, hipY, lean, bend, tall,                           // hipY: hips above the ground; bend: curve of the back
        headYaw, headPitch, headTurn, headX, headY,             // yaw 0 looks at you, 90 is a side view; pitch up is positive
        gazeX, gazeY, lid, happy, wide, brow, worry, smile, open, blush,
        armNear, elbowNear, handNear, reachNear, gripNear, backNear, // arms: 0 hangs down, positive swings forward
        armFar, elbowFar, handFar, reachFar, gripFar, frontFar,
        footNearX, footNearY, footNearTurn, footFarX, footFarY, footFarTurn, knee, flare,
        hair, lift, behind,                                     // behind: which side the hair falls, 1 at the back
        wheat, star, scroll, quill, moon, halo, spark, zed, tick, axe, steam, // axe: 0 slung on the back, 1 in the hand; steam: a puff from the nostrils
        axeTurn, axeGrip, axeSide, dust, whet,                  // the axe: which way its head points (0 is down), how far up the haft it is held, -1 in the near hand and 1 in the far one; dust: kicked up at the feet; whet: a stone in the far hand
        veil, depth, clump, part, wax, wane,                    // coming and going. veil: 1 is out of sight; depth: 0 behind the wheat, 1 in front; wax and wane: how far the full moon has come and gone
        Count
    }

    public static class Joints
    {
        public static readonly Dictionary<string, int> Named = Names();
        static Dictionary<string, int> Names() { var d = new Dictionary<string, int>(); for (int i = 0; i < (int)J.Count; i++) d[((J)i).ToString()] = i; return d; }
        /// <summary>Standing at ease.</summary>
        public static double[] Ease()
        {
            var v = new double[(int)J.Count]; Action<J, double> s = (j, x) => v[(int)j] = x;
            s(J.rootSx, 1); s(J.rootSy, 1); s(J.hipY, 50); s(J.tall, 1); s(J.lean, 0); s(J.bend, 4); s(J.headYaw, 21); s(J.smile, .45); s(J.blush, .5); s(J.lid, .16); s(J.flare, 1);
            s(J.armNear, -16); s(J.elbowNear, 30); s(J.armFar, 14); s(J.elbowFar, 14); s(J.reachNear, 1); s(J.reachFar, 1); s(J.gripNear, .1); s(J.gripFar, .1);
            s(J.footNearX, -4); s(J.footFarX, 6); s(J.behind, 1); s(J.depth, 1); s(J.axeSide, -1); return v;
        }
        /// <summary>Near and far change places when the pet turns round, so the turn itself never jumps.</summary>
        public static void Swap(double[] v)
        {
            Action<J, J> x = (a, b) => { double t = v[(int)a]; v[(int)a] = v[(int)b]; v[(int)b] = t; }; Action<J> minus = j => v[(int)j] *= -1;
            x(J.armNear, J.armFar); x(J.elbowNear, J.elbowFar); x(J.handNear, J.handFar); x(J.reachNear, J.reachFar); x(J.gripNear, J.gripFar); x(J.footNearX, J.footFarX);
            foreach (var j in new[] { J.armNear, J.armFar, J.elbowNear, J.elbowFar, J.handNear, J.handFar, J.footNearX, J.footFarX, J.rootX, J.rootTurn, J.hipX, J.lean, J.bend, J.headX, J.headYaw, J.headTurn, J.gazeX, J.hair, J.behind, J.axeTurn, J.axeSide }) minus(j);
        }
    }
}