using System;

namespace PerchPixies.Core
{
    public struct Box { public int L, T, W, H; public Box(int l, int t, int w, int h) { L = l; T = t; W = w; H = h; } }

    public struct Spot { public double X, Y; public Spot(double x, double y) { X = x; Y = y; } }

    /// <summary>
    /// Where the pet is on screen. Holds the taskbar's edge and the scale, so nobody else has to do that sum. "Art units" are measured
    /// from between his feet, across to the right and up; screen pixels run down, as Windows has them.
    /// </summary>
    public sealed class Place
    {
        readonly Brain pet; Box screen; int top; double gripX, gripY;
        public Place(Brain pet) { this.pet = pet; Cell = 1; Zoom = Px = 1; }
        /// <summary>Screen pixels per art pixel, how much smaller he is drawn than his art, and the two together: screen pixels per art unit.</summary>
        public int Cell { get; private set; } public double Zoom { get; private set; } public double Px { get; private set; }
        /// <param name="top">the edge he stands on</param>
        public void Measure(Box screen, int top, int dpi, int chosen, int artHeight) { this.screen = screen; this.top = top; double z; Cell = PixelSize(dpi, chosen, artHeight, out z); Zoom = z; Px = Cell * z; }
        /// <summary>How far he may go to either side, and where he starts the first time.</summary>
        public double Left { get { return screen.L + 70 * Px; } } public double Right { get { return screen.L + screen.W - 70 * Px; } } public double Usual { get { return screen.L + screen.W * .7; } }

        // ---- from him to the screen ----
        public Spot At(double across, double up) { return new Spot(pet.X + across * Px, top - pet.Height - up * Px); }
        /// <summary>The same, measured the way he faces.</summary>
        public Spot Ahead(double forward, double up) { return At(forward * pet.Facing, up); }
        /// <summary>Top left of his picture, given the spot between his feet in it (in art pixels).</summary>
        public Spot Corner(int groundX, int groundY) { return new Spot((int)Math.Round(pet.X) - groundX * Cell, (int)Math.Round(top - pet.Height) - groundY * Cell); }
        /// <summary>The space his head and hands take, for other windows to keep clear of.</summary>
        public Box Reach { get { var a = At(-62, 190); return new Box((int)a.X, (int)a.Y, (int)(124 * Px), (int)(150 * Px)); } }

        // ---- from the screen to him ----
        public Spot Units(double x, double y) { return new Spot((x - pet.X) / Px, (top - pet.Height - y) / Px); }
        /// <summary>Screen pixels from a point to the edge of him, roughly; 0 on top of him.</summary>
        public double Away(int x, int y) { var c = At(0, 62); double dx = x - c.X, dy = y - c.Y; return Math.Max(0, Math.Sqrt(dx * dx + dy * dy) - 55 * Px); }
        /// <summary>Whether a point is on a pixel that is really drawn. The picture is w by h screen pixels.</summary>
        public bool OnPicture(int x, int y, int[] picture, int w, int h, int groundX, int groundY)
        { var c = Corner(groundX, groundY); int i = x - (int)c.X, j = y - (int)c.Y; return i >= 0 && j >= 0 && i < w && j < h && picture.Length > j * w + i && picture[j * w + i] != 0; }
        public bool OnFountain(int x) { return pet.Fountain && (x - pet.X) * pet.FountainSide > 42 * Px; }

        // ---- being carried ----
        public void Grab(int x, int y) { gripX = x - (int)pet.X; gripY = y - (int)(top - pet.Height); }
        /// <summary>Where the cursor is carrying him: X on screen, and Y as height above the edge.</summary>
        public Spot Carried(int x, int y) { return new Spot(x - gripX, top - (y - gripY)); }

        // ---- sums that need no pet ----
        /// <summary>His heights to choose from, in pixels at 100% scaling. The first is the usual one.</summary>
        public static readonly int[] Heights = { 66, 44, 99, 176 };
        /// <summary>Screen pixels per art pixel: always whole, so the pixel grid stays even. Zoom then draws him on fewer art pixels to reach the wanted height.</summary>
        public static int PixelSize(int dpi, int chosen, int artHeight, out double zoom)
        {
            double want = Heights[Math.Max(0, Math.Min(Heights.Length - 1, chosen))] * dpi / 96.0; int p = Math.Max(1, (int)Math.Floor(want / artHeight + 0.5));
            zoom = Math.Min(1.5, want / p / artHeight); return p;
        }
        public static Box Near(int x, int y, int w, int h, Box screen)
        {
            int l = Math.Max(screen.L, Math.Min(screen.L + screen.W - w, x - w / 2)), t = y - h - 12;
            if (t < screen.T) t = y + 16;
            return new Box(l, Math.Max(screen.T, Math.Min(screen.T + screen.H - h, t)), w, h);
        }
        public static bool Covers(Box w, Box m) { return w.L <= m.L && w.T <= m.T && w.L + w.W >= m.L + m.W && w.T + w.H >= m.T + m.H; }
    }
}
