using System;

namespace PerchPixies.Shell
{
    static class CodeDrawn
    {
        /// <summary>A burrow in the ground: the far lip with the dark opening, and the near lip that hides whoever is inside.</summary>
        public static Part[] Burrow()
        {
            const int u = 3, w = 130, h = 40; Wash earth = new Wash(0x8B6339, 0x5A3526, 0xBB9274), clod = new Wash(0x9F7F59, 0x753E2F, 0xD9B083), grass = new Wash(0x5C8238, 0x3E5C2C, 0x92B85C); var o = new Part[2]; V at = new V(0, 0);
            for (int side = 0; side < 2; side++)
            {
                var k = new Ink { LineColour = 0x4A2A30, Line = .9 }; k.Begin(w * u, h * u, u, 65 * u, 36 * u); var r = new Random(5 + side);
                if (side == 0)
                {
                    k.Fill(earth, at, 0, Ink.Curve(true, 5, new V(-56, 0), new V(-50, -8), new V(-40, -14), new V(-24, -17.5), new V(-6, -19), new V(12, -18), new V(28, -17), new V(42, -13), new V(51, -7), new V(56, 0), new V(0, 1)));
                    k.Flat(Ink.Oval(new V(0, HoleY), HoleX, HoleR, 0, 48), 0x34281F, 1); k.Dab(new V(0, HoleY + 2), 32, 5, 0, 0x141012, .9);
                }
                else
                {
                    var lip = new V[34]; for (int i = 0; i < 17; i++) { double a = Math.PI * i / 16; lip[i] = new V(-Math.Cos(a) * HoleX, HoleY + Math.Sin(a) * HoleR); } for (int i = 0; i < 17; i++) { double q = 1 - i / 16.0 * 2; lip[17 + i] = new V(q * 58, 1 - Math.Pow(Math.Abs(q), 6) * 2 + (Math.Abs(q) > .9 ? 0 : 0)); }
                    k.Fill(earth, at, 0, lip); foreach (var c in new[] { new[] { -41.0, -5, 5 }, new[] { -27.0, -2.5, 4 }, new[] { -9.0, -1.5, 3 }, new[] { 13.0, -2, 4.2 }, new[] { 33.0, -3, 5 }, new[] { 47.0, -3, 3.4 }, new[] { -52.0, -2, 3 } }) { V p = new V(c[0], c[1]); k.Fill(clod.With(3, .8, .6), p, 0, Ink.Curve(true, 4, p + new V(-c[2], 0), p + new V(-c[2] * .5, -c[2] * .8), p + new V(c[2] * .5, -c[2] * .9), p + new V(c[2], -c[2] * .1), p + new V(c[2] * .4, c[2] * .5), p + new V(-c[2] * .5, c[2] * .5))); }
                    foreach (double x in new[] { -58.0, 56 }) for (int i = 0; i < 4; i++) { V a = new V(x + (i - 1.5) * 2.6, 1), t = a + new V((i - 1.5) * 3.4, -9 - r.NextDouble() * 5); k.Fill(grass.With(2, .8, .6), a, 0, Ink.Curve(true, 4, a + new V(-1.6, 0), V.Mix(a, t, .5) + new V(-1.2, 0), t, V.Mix(a, t, .5) + new V(1.2, 0), a + new V(1.6, 0))); }
                }
                var x2 = new Tex { W = w * u, H = h * u, Px = new int[w * u * h * u] }; k.CopyTo(x2.Px); o[side] = new Part { Name = "burrow", Tex = x2, Px = 65, Py = 36 };
            }
            return o;
        }
        /// <summary>The opening: its middle above the ground, half its width, half its depth.</summary>
        public const double HoleY = -10, HoleX = 41, HoleR = 6;
        /// <summary>A little stone basin with a golden rim, drawn once and then used like any picture.</summary>
        public static Part Fountain()
        {
            const int u = 3, w = 60, h = 64; var k = new Ink { LineColour = 0x4A3A34, Line = .8 }; k.Begin(w * u, h * u, u, 30 * u, 60 * u); Wash stone = new Wash(0xD9D2C6, 0x8D8583, 0xF8F3E8), gold = new Wash(0xE3B052, 0x96602A, 0xFFE9A6), water = new Wash(0x7FBCC9, 0x3F7F95, 0xD6F0F2); V at = new V(0, 0);
            k.Fill(stone, at, 0, Ink.Curve(true, 6, new V(-13, 0), new V(-11, -5), new V(-5, -8), new V(-4, -20), new V(-5, -30), new V(5, -30), new V(4, -20), new V(5, -8), new V(11, -5), new V(13, 0), new V(0, 1.5)));
            k.Fill(stone.With(9, .8, .5), at, 0, Ink.Curve(true, 6, new V(-24, -42), new V(-20, -33), new V(-9, -27.5), new V(0, -26.5), new V(9, -27.5), new V(20, -33), new V(24, -42), new V(0, -39)));
            for (int i = -3; i <= 3; i++) k.Stroke(Ink.Curve(false, 5, new V(i * 6.4, -38.5), new V(i * 4.6, -32), new V(i * 2, -28)), .6, 0x8D8583, .7, false, true, 1);
            k.Fill(gold.With(3, .7, .7), at, 0, Ink.Oval(new V(0, -42), 24.5, 5.4, 0, 48)); k.Fill(water.With(5, .7, .8), at, 0, Ink.Oval(new V(0, -42.3), 21, 3.8, 0, 48)); k.Fill(gold.With(2, .7, .7), at, 0, Ink.Oval(new V(0, -47), 2.2, 5));
            var t = new Tex { W = w * u, H = h * u, Px = new int[w * u * h * u] }; k.CopyTo(t.Px); return new Part { Name = "fountain", Tex = t, Ax = 66, Px = 30, Py = 60, Cx = 0, Cy = -52 };
        }
    }
}
