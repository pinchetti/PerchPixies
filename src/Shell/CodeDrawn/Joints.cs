using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>Everything about a code-drawn body that can move. A pose is one number for each, so any pose can flow into any other. What each one is stands in the table below.</summary>
    public enum J
    {
        rootX, rootY, rootTurn, rootSx, rootSy,
        hipX, hipY, lean, bend, tall,
        headYaw, headPitch, headTurn, headX, headY,
        gazeX, gazeY, lid, happy, wide, brow, worry, smile, open, blush,
        armNear, elbowNear, handNear, reachNear, gripNear, backNear,
        armFar, elbowFar, handFar, reachFar, gripFar, frontFar,
        footNearX, footNearY, footNearTurn, footFarX, footFarY, footFarTurn, knee, flare,
        hair, lift, behind,
        wheat, star, scroll, quill, moon, halo, spark, zed, tick, axe, steam,
        axeTurn, axeGrip, axeSide, dust, whet,
        veil, depth, clump, part, wax, wane,
        Count
    }

    /// <summary>How far a joint runs. One: from 0 to 1 or thereabouts. Wide: degrees or art units, where 1 is hardly a movement.</summary>
    public enum Range { One, Wide }

    /// <summary>What happens to a joint when the pet turns round: near and far change places and forward becomes back, so the turn itself never jumps.</summary>
    public struct Turn
    {
        public J? Twin; public bool Flip;
        public static readonly Turn Stays = new Turn(), Flips = new Turn { Flip = true };
        public static Turn With(J twin, bool flips = false) { return new Turn { Twin = twin, Flip = flips }; }
    }

    /// <summary>One joint: standing at ease, how quickly it follows a new pose (a second's share; higher is quicker), its range, and turning round.</summary>
    public sealed class Joint
    {
        public readonly J Id; public readonly double Ease, Quick; public readonly Range Range; public readonly Turn Turn;
        public Joint(J id, double ease, double quick, Range range, Turn turn) { Id = id; Ease = ease; Quick = quick; Range = range; Turn = turn; }
    }

    /// <summary>
    /// The joints. To add one: a name in J and a row here; the build insists on every fact in the row, and the tests on every row.
    /// Eyes are the quickest, then the head and hands, then the weight of the body.
    /// </summary>
    public static class Joints
    {
        public static readonly Joint[] All = new[]
        {
            // the whole body
            new Joint(J.rootX, 0, 16, Range.Wide, Turn.Flips),
            new Joint(J.rootY, 0, 16, Range.Wide, Turn.Stays),
            new Joint(J.rootTurn, 0, 16, Range.Wide, Turn.Flips),
            new Joint(J.rootSx, 1, 16, Range.One, Turn.Stays),
            new Joint(J.rootSy, 1, 16, Range.One, Turn.Stays),
            // hips and back. hipY: hips above the ground; bend: curve of the back
            new Joint(J.hipX, 0, 7.5, Range.Wide, Turn.Flips),
            new Joint(J.hipY, 50, 7.5, Range.Wide, Turn.Stays),
            new Joint(J.lean, 0, 7.5, Range.Wide, Turn.Flips),
            new Joint(J.bend, 4, 7.5, Range.Wide, Turn.Flips),
            new Joint(J.tall, 1, 7.5, Range.One, Turn.Stays),
            // head. yaw 0 looks at you, 90 is a side view; pitch up is positive
            new Joint(J.headYaw, 21, 12, Range.Wide, Turn.Flips),
            new Joint(J.headPitch, 0, 12, Range.Wide, Turn.Stays),
            new Joint(J.headTurn, 0, 12, Range.Wide, Turn.Flips),
            new Joint(J.headX, 0, 9, Range.Wide, Turn.Flips),
            new Joint(J.headY, 0, 9, Range.Wide, Turn.Stays),
            // face
            new Joint(J.gazeX, 0, 20, Range.One, Turn.Flips),
            new Joint(J.gazeY, 0, 20, Range.One, Turn.Stays),
            new Joint(J.lid, .16, 20, Range.One, Turn.Stays),
            new Joint(J.happy, 0, 20, Range.One, Turn.Stays),
            new Joint(J.wide, 0, 20, Range.One, Turn.Stays),
            new Joint(J.brow, 0, 20, Range.One, Turn.Stays),
            new Joint(J.worry, 0, 12, Range.One, Turn.Stays),
            new Joint(J.smile, .45, 12, Range.One, Turn.Stays),
            new Joint(J.open, 0, 20, Range.One, Turn.Stays),
            new Joint(J.blush, .5, 6, Range.One, Turn.Stays),
            // arms. 0 hangs down, positive swings forward
            new Joint(J.armNear, -16, 10, Range.Wide, Turn.With(J.armFar, flips: true)),
            new Joint(J.elbowNear, 30, 8.5, Range.Wide, Turn.With(J.elbowFar, flips: true)),
            new Joint(J.handNear, 0, 8.5, Range.Wide, Turn.With(J.handFar, flips: true)),
            new Joint(J.reachNear, 1, 9, Range.One, Turn.With(J.reachFar)),
            new Joint(J.gripNear, .1, 9, Range.One, Turn.With(J.gripFar)),
            new Joint(J.backNear, 0, 14, Range.One, Turn.Stays),
            new Joint(J.armFar, 14, 10, Range.Wide, Turn.With(J.armNear, flips: true)),
            new Joint(J.elbowFar, 14, 8.5, Range.Wide, Turn.With(J.elbowNear, flips: true)),
            new Joint(J.handFar, 0, 8.5, Range.Wide, Turn.With(J.handNear, flips: true)),
            new Joint(J.reachFar, 1, 9, Range.One, Turn.With(J.reachNear)),
            new Joint(J.gripFar, .1, 9, Range.One, Turn.With(J.gripNear)),
            new Joint(J.frontFar, 0, 14, Range.One, Turn.Stays),
            // legs
            new Joint(J.footNearX, -4, 9, Range.Wide, Turn.With(J.footFarX, flips: true)),
            new Joint(J.footNearY, 0, 9, Range.Wide, Turn.Stays),
            new Joint(J.footNearTurn, 0, 9, Range.Wide, Turn.Stays),
            new Joint(J.footFarX, 6, 9, Range.Wide, Turn.With(J.footNearX, flips: true)),
            new Joint(J.footFarY, 0, 9, Range.Wide, Turn.Stays),
            new Joint(J.footFarTurn, 0, 9, Range.Wide, Turn.Stays),
            new Joint(J.knee, 0, 9, Range.Wide, Turn.Stays),
            new Joint(J.flare, 1, 9, Range.One, Turn.Stays),
            // hair. behind: which side it falls, 1 at the back
            new Joint(J.hair, 0, 4, Range.Wide, Turn.Flips),
            new Joint(J.lift, 0, 9, Range.One, Turn.Stays),
            new Joint(J.behind, 1, 6, Range.One, Turn.Flips),
            // things held or worn. axe: 0 slung on the back, 1 in the hand; steam: a puff from the nostrils
            new Joint(J.wheat, 0, 14, Range.One, Turn.Stays),
            new Joint(J.star, 0, 14, Range.One, Turn.Stays),
            new Joint(J.scroll, 0, 14, Range.One, Turn.Stays),
            new Joint(J.quill, 0, 14, Range.One, Turn.Stays),
            new Joint(J.moon, 0, 6, Range.One, Turn.Stays),
            new Joint(J.halo, 0, 6, Range.One, Turn.Stays),
            new Joint(J.spark, 0, 9, Range.One, Turn.Stays),
            new Joint(J.zed, 0, 4, Range.One, Turn.Stays),
            new Joint(J.tick, 0, 9, Range.One, Turn.Stays),
            new Joint(J.axe, 0, 9, Range.One, Turn.Stays),
            new Joint(J.steam, 0, 14, Range.One, Turn.Stays),
            // the axe: which way its head points (0 is down), how far up the haft it is held, -1 in the near hand and 1 in the far one; dust: kicked up at the feet; whet: a stone in the far hand
            new Joint(J.axeTurn, 0, 9, Range.Wide, Turn.Flips),
            new Joint(J.axeGrip, 0, 9, Range.One, Turn.Stays),
            new Joint(J.axeSide, -1, 9, Range.One, Turn.Flips),
            new Joint(J.dust, 0, 14, Range.One, Turn.Stays),
            new Joint(J.whet, 0, 14, Range.One, Turn.Stays),
            // coming and going. veil: 1 is out of sight; depth: 0 behind the wheat, 1 in front; wax and wane: how far the full moon has come and gone
            new Joint(J.veil, 0, 30, Range.One, Turn.Stays),
            new Joint(J.depth, 1, 30, Range.One, Turn.Stays),
            new Joint(J.clump, 0, 30, Range.One, Turn.Stays),
            new Joint(J.part, 0, 30, Range.One, Turn.Stays),
            new Joint(J.wax, 0, 30, Range.One, Turn.Stays),
            new Joint(J.wane, 0, 30, Range.One, Turn.Stays),
        }.OrderBy(j => (int)j.Id).ToArray();

        public static readonly Dictionary<string, int> Named = All.ToDictionary(j => j.Id.ToString(), j => (int)j.Id);
        /// <summary>Standing at ease.</summary>
        public static double[] Ease() { return All.Select(j => j.Ease).ToArray(); }
        static readonly J[] Weapon = { J.axeTurn, J.axeSide }, Arms = { J.armNear, J.elbowNear, J.handNear, J.reachNear, J.gripNear, J.armFar, J.elbowFar, J.handFar, J.reachFar, J.gripFar };
        /// <summary>Points a pose to the left for someone whose sides differ: head, lean and feet turn, the arms stay where they are unless they reach that way too, and the weapon never changes hands.</summary>
        public static void Face(double[] v, bool arms) { var was = (double[])v.Clone(); Swap(v); foreach (var j in arms ? Weapon : Weapon.Concat(Arms)) v[(int)j] = was[(int)j]; }
        /// <summary>Turns a pose round, on the spot.</summary>
        public static void Swap(double[] v)
        {
            var was = (double[])v.Clone(); foreach (var j in All) { double x = was[(int)(j.Turn.Twin ?? j.Id)]; v[(int)j.Id] = j.Turn.Flip ? -x : x; }
        }
    }
}
