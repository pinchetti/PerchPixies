namespace PerchPixies.Core
{
    /// <summary>What the moment adds on top of a clip. Moment makes one for every drawing.</summary>
    /// <remarks>
    /// Left and right are as on the screen: GazeX, Pull and FountainSide are positive to the right, whichever way he faces.
    /// Whoever draws asks Seen for the direction in his own drawing. Lean and HeadSwing are angles of the head itself, positive the way he faces.
    /// </remarks>
    public sealed class Mood
    {
        public double Time, ClipTime, GazeX, GazeY, Lift, Hover, HeadSwing, Blink, Breath = 1; public double Lean, Pull; public bool Still, FaceLeft; public int Look; // Look: 1 when eyes are led by the moment
        /// <summary>The fountain: how far it has risen, which side of him it stands on, and its jet: 0 off, 1 over his head, 2 to his mouth.</summary>
        public double FountainUp; public int FountainSide = 1, Jet;
        /// <summary>A distance to the right on the screen, as it is in the drawing. That is only different when he faces left and the finished picture is going to be mirrored.</summary>
        public double Seen(double right, bool mirrored) { return FaceLeft && mirrored ? -right : right; }
    }
}
