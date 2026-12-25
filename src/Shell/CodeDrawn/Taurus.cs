using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>
    /// Taurus, the minotaur who broke his chain: ash-brown hide, a shaggy black mane, a snapped horn, an iron ring, ember eyes under a heavy brow,
    /// and a double-bitted battleaxe he never puts down. Hard-edged shadows and torn outlines, where Virgo and Johnny are soft.
    /// His head is a solid thing in three directions, so the muzzle swings round when he turns it. Every line is drawn from the pose numbers.
    /// </summary>
    public sealed class Taurus : ICodeDrawn
    {
        // two paintboxes: the full one, and a bolder one for desktop size, where close browns run together
        static readonly Wash[] Full = { new Wash(0x7A5A48, 0x2A1916, 0xB8917A), new Wash(0x553C32, 0x1D110F, 0x84614F), new Wash(0x9C7F6C, 0x46302A, 0xD2B7A0), new Wash(0x2B2220, 0x0B0807, 0x5E4D48), new Wash(0xC9B996, 0x5F4E3B, 0xF6ECD2), new Wash(0x737A82, 0x23272D, 0xD3DBE2), new Wash(0x5B3A25, 0x22130C, 0x94663F), new Wash(0x7E1F1C, 0x360B0C, 0xB8443A), new Wash(0x26201F, 0x070505, 0x6B5F5C), new Wash(0x5A5A62, 0x1F1F26, 0x94949C), new Wash(0x3E3E46, 0x141419, 0x6A6A74) };
        static readonly Wash[] Bold = { new Wash(0x96694F, 0x2C1713, 0xE0AE88), new Wash(0x633F31, 0x1C0E0B, 0x9A6B52), new Wash(0xC19C80, 0x54362B, 0xF3D6B6), new Wash(0x1F1716, 0x040303, 0x665250), new Wash(0xEADBB2, 0x6E583C, 0xFFFBEA), new Wash(0x8F99A4, 0x1E2329, 0xF4FAFF), new Wash(0x70442A, 0x210F08, 0xBD8048), new Wash(0xA32320, 0x3A0809, 0xE4574A), new Wash(0x171212, 0x020101, 0x776A68), new Wash(0x6C6C78, 0x1C1C24, 0xB4B4C0), new Wash(0x474752, 0x111117, 0x7C7C8A) };
        Wash Hide, HideFar, Pale, Fur, Bone, Iron, Leather, Cloth, Hoof, Stone, StoneFar; double small = -1;
        /// <summary>1 when he is so small that only big shapes can be read, 0 when there is room for every detail.</summary>
        void Mix(double to)
        {
            if (to == small) return; small = to; var w = Full.Select((f, i) => { var m = Wash.Mix(f, Bold[i], to); m.Cut = .8; m.Mottle = .1; return m; }).ToArray();
            Hide = w[0]; HideFar = w[1]; Pale = w[2]; Fur = w[3]; Bone = w[4]; Iron = w[5]; Leather = w[6]; Cloth = w[7]; Hoof = w[8]; Stone = w[9]; StoneFar = w[10];
        }
        int Tone(int full, int bold) { return Ink.Mix(full, bold, small); } bool Tiny { get { return small > .5; } }
        const int Line = 0x120B0A, Ember = 0xFF5A14, EmberCore = 0xFFD27A, Scar = 0xD9A48C;

        Ink k; double[] v; double yaw, pitch, side, now; V hip, neck, head; V[] spine; Trail hang; V nearHand, farHand;
        double this[J j] { get { return v[(int)j]; } }
        public bool Handed { get { return true; } } public bool Flipped { get; set; } public V FarPaw { get { return Root(farHand); } } public V NearPaw { get { return Root(nearHand); } }
        /// <summary>1 when his back is to the left, -1 to the right, and in between on the way round. "Near" is always his right side: the lit arm, with the iron and the axe.</summary>
        double Behind { get { return this[J.behind]; } }

        public void Draw(Ink ink, double[] pose, Trail trail, double time)
        {
            k = ink; v = pose; hang = trail; now = time; Mix(Math.Max(0, Math.Min(1, (2.3 - k.S) / .8))); k.LineColour = Line; k.Line = .95; k.Gain = 1 + .35 * small; yaw = this[J.headYaw]; pitch = this[J.headPitch]; if (pitch > 16) pitch = 16 + (pitch - 16) * .3; /* a bull's neck: past this the muzzle would hide his eyes */ side = Math.Sin(Math.Max(-90, Math.Min(90, yaw)) * Math.PI / 180); Skeleton();
            bool away = Math.Abs(yaw) > 110, sits = this[J.moon] > .5; double gate = this[J.clump], depth = this[J.depth], veil = this[J.veil];
            if (gate > .01) Gate(gate); if (this[J.dust] > .03) Dust(false); Throne(); bool sheet = veil > .004 || depth < .995; if (sheet) k.Lift(); if (veil > .996) { k.Lower(0); Last(); return; }
            bool axeFar = this[J.axeSide] > 0, slung = this[J.axe] < .5; axeInFar = axeFar; Limbs();
            if (away)
            {
                Tail(); if (!slung) Axe(); FarArm(); NearArm(); Legs(); HeadBack(); Torso(true); Kilt(true); Mane(true); if (slung) Axe();
            }
            else
            {
                Tail(); if (slung) Axe(); if (this[J.frontFar] < .5) FarArm(); Mane(false); if (!sits) Legs(); Torso(false); if (sits) Legs(); Kilt(false); bool behind = this[J.backNear] > .5 || yaw < -4; if (behind) NearArm(); // looking over that shoulder, his face is in front of it
                Head(); if (this[J.frontFar] >= .5) FarArm(); if (!behind) NearArm();
            }
            Extras(); if (sheet) { if (depth < .995) { double inside = 1 - depth; k.Doorway(DoorShape(gate), Math.Max(0, Math.Min(1, (inside - .35) / .25)), Math.Min(.97, inside * 1.25)); if (!away) Smoulder(Math.Min(1, inside * 1.6)); } k.Lower(1 - veil); }
            Last();
        }
        void Last() { if (this[J.dust] > .03) Dust(true); k.Gain = 1; if (small > 0) k.Rim(0xE8D8C4, .5 * small); }

        // ---- the frame ----
        V Root(V p) { return new V(p.X * this[J.rootSx], p.Y * this[J.rootSy]).Turn(this[J.rootTurn]) + new V(this[J.rootX], this[J.rootY]); }
        V[] R(params V[] p) { var o = new V[p.Length]; for (int i = 0; i < p.Length; i++) o[i] = Root(p[i]); return o; }
        void Skeleton()
        {
            hip = new V(this[J.hipX], -this[J.hipY]); double len = 45 * this[J.tall], a = this[J.lean], b = this[J.bend]; spine = new V[7]; spine[0] = hip;
            for (int i = 1; i < 7; i++) { double t = (i - .5) / 6, d = a + b * (t * 2 - .7); spine[i] = spine[i - 1] - V.Down(-d, len / 6); }
            neck = spine[6]; double top = a + b * 1.3; head = neck - V.Down(-(top * .5 + this[J.headTurn] * .35), 10) + new V(this[J.headX] + side * 9, this[J.headY]); // slung low, in front of the shoulders
        }
        static readonly double[] Wide = { 16.5, 15.5, 19.5, 27, 33, 31, 19 };
        V Side(double h) { double x = h * 6; int i = Math.Max(0, Math.Min(5, (int)x)); return (spine[i + 1] - spine[i]).Unit.Side; }
        V Mid(double h) { double x = Math.Max(0, Math.Min(1, h)) * 6; int i = Math.Min(5, (int)x); return V.Mix(spine[i], spine[i + 1], x - i); }
        /// <summary>A spot on the front of the body: u across from -1 to 1, h from hips to neck 0 to 1.</summary>
        V On(double u, double h) { double turn = Math.Asin(Math.Max(-1, Math.Min(1, u * .9))) + Math.Max(-.45, Math.Min(.45, side * .5)) * .6; return Mid(h) + Side(h) * (Math.Sin(turn) * Ink.Lerp(Wide, h)); }
        V[] Patch(params double[] uh) { var p = new V[uh.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = Root(On(uh[i * 2], uh[i * 2 + 1])); return p; }
        double Lean() { V d = spine[6] - spine[0]; return Math.Atan2(d.X, -d.Y) * 180 / Math.PI; }
        static double Frac(double x) { return x - Math.Floor(x); }
        static double Chance(int i) { return Frac(Math.Sin(i * 127.1 + 11.7) * 43758.5453); }

        /// <summary>A torn, hairy edge: teeth all along the outline, leaning the way the fur is combed.</summary>
        static V[] Shag(V[] s, int teeth, double len, V comb, int seed)
        {
            int n = s.Length; var at = new double[n + 1]; double area = 0; for (int i = 0; i < n; i++) { V a = s[i], b = s[(i + 1) % n]; at[i + 1] = at[i] + (b - a).Len; area += a.X * b.Y - b.X * a.Y; } double way = area > 0 ? -1 : 1, L = at[n]; var o = new List<V>(teeth * 3); int q = 0;
            Func<double, V> spot = d => { if (d >= L) d -= L; if (d < at[q]) q = 0; while (q < n - 1 && at[q + 1] < d) q++; return V.Mix(s[q], s[(q + 1) % n], (d - at[q]) / Math.Max(1e-6, at[q + 1] - at[q])); };
            for (int i = 0; i < teeth; i++)
            {
                double d = i * L / teeth, step = L / teeth; V a = spot(d), m = spot(d + step * .55), e = spot(d + step * .98), nrm = (e - a).Unit.Side * way; double along = nrm.X * comb.X + nrm.Y * comb.Y, l = len * (.55 + .75 * Chance(seed + i)); V dir = (nrm * .55 + comb).Unit; if (along < -.75) l *= .15; // fur does not grow inwards
                o.Add(a); o.Add(m + dir * l);
            }
            return o.ToArray();
        }
        void Scratch(V a, V b, double w, int colour, double alpha) { V m = V.Mix(a, b, .5) + (b - a).Side * .06; k.Stroke(new[] { a, m, b }, w, colour, alpha, false, true, 1); }

        // ---- body ----
        void Torso(bool away)
        {
            var l = new List<V>(); var r = new List<V>(); for (int i = 0; i <= 14; i++) { double h = i / 14.0; V m = Mid(h), s = Side(h); double w = Ink.Lerp(Wide, h); l.Add(m - s * w); r.Add(m + s * w); }
            r.Reverse(); double t = Lean(); k.Fill((away ? HideFar : Hide).With(10, .95, .6), Root(spine[4]), t, R(l.Concat(r).ToArray()));
            if (away)
            {
                k.Stroke(Ink.Curve(false, 5, Patch(0, .95, .02, .6, 0, .3, 0, 0)), 2.2, Line, .8, false, true, 0); foreach (int q in new[] { -1, 1 }) { k.Stroke(Ink.Curve(false, 5, Patch(q * .2, .86, q * .5, .7, q * .42, .5, q * .16, .46)), 1.8, Line, .7, false, true, 1); k.Stroke(Ink.Curve(false, 4, Patch(q * .72, .5, q * .44, .3, q * .2, .2)), 1.4, Line, .55, false, true, 1); }
                foreach (var q in new[] { new[] { -.5, .8, .1, .36 }, new[] { -.3, .84, .3, .42 }, new[] { .5, .66, .06, .3 } }) Scratch(Patch(q[0], q[1])[0], Patch(q[2], q[3])[0], 1.5, Scar, .75); // the lash
                Strap(true); return;
            }
            // slabs of chest and belly, paler, cut apart by black
            k.Flat(Ink.Curve(true, 4, Patch(-.76, .84, -.3, .9, 0, .84, .3, .9, .78, .84, .8, .66, .5, .54, .06, .56, 0, .6, -.06, .56, -.5, .54, -.78, .66)), Pale.Base, .8); k.Flat(Ink.Curve(true, 4, Patch(-.36, .5, 0, .53, .36, .5, .36, .24, .22, .04, 0, 0, -.22, .04, -.36, .24)), Pale.Base, .55);
            foreach (int q in new[] { -1, 1 })
            {
                k.Flat(Ink.Curve(true, 4, Patch(q * .06, .66, q * .3, .6, q * .6, .62, q * .8, .74, q * .76, .6, q * .46, .5, q * .06, .55)), Hide.Shade, .85); // the shadow under each slab
                k.Flat(Ink.Curve(true, 4, Patch(q * .14, .82, q * .36, .87, q * .62, .82, q * .4, .78)), Pale.Light, .55);
                for (int i = 0; i < 3; i++) k.Stroke(Ink.Curve(false, 3, Patch(q * .04, .44 - i * .13, q * .2, .42 - i * .13, q * .34, .46 - i * .14)), 1.5, Hide.Shade, .9, false, true, 1);
                for (int i = 0; i < (Tiny ? 2 : 4); i++) k.Stroke(Patch(q * .86, .56 - i * .09, q * .5, .47 - i * .09), 1.5, Hide.Shade, .8, false, true, 1); // ribs
            }
            k.Stroke(Ink.Curve(false, 5, Patch(0, .92, .02, .7, 0, .45, 0, .05)), 1.8, Hide.Shade, .95, false, true, 1);
            // old wounds: three claw marks across the chest, one badly stitched cut on the belly
            const int m1 = 1; for (int i = 0; i < 3; i++) { V a = Patch(m1 * (.18 + i * .17), .88)[0], b = Patch(m1 * (.34 + i * .15), .6 + i * .02)[0]; Scratch(a + new V(.7, .5), b + new V(.7, .5), 2.2, Hide.Shade, .8); Scratch(a, b, 1.3 + .4 * small, Scar, 1); }
            V c0 = Patch(-m1 * .3, .36)[0], c1 = Patch(m1 * .06, .22)[0]; k.Stroke(new[] { c0, c1 }, 1.3, 0x4A1614, .95, false, true, 0); if (!Tiny) for (int i = 0; i < 4; i++) { V p = V.Mix(c0, c1, .15 + i * .23), n = (c1 - c0).Unit.Side; k.Stroke(new[] { p - n * 1.8, p + n * 1.8 }, .7, Line, .9, false, true, 0); }
            Strap(false);
        }
        /// <summary>The belt that carries the axe, over one shoulder.</summary>
        void Strap(bool away)
        {
            int q = away ? 1 : -1; var top = Patch(q * .5, 1.0, q * .3, .72, 0, .42, -q * .5, .16); var c = Ink.Curve(false, 6, top); k.Stroke(c, 6.4, Line, 1, false, true, 0); k.Stroke(c, 4.6, Leather.Base, 1, false, true, 0); k.Stroke(c.Select(p => p + new V(-1, -1)).ToArray(), 1, Leather.Light, .8, false, true, 0);
            for (int i = 3; i < c.Length - 2; i += 4) k.Dab(c[i], 1.4, 1.4, 0, Iron.Light, 1, .6); if (away) return; V b = c[10], d = (c[11] - c[9]).Unit, n = d.Side; k.Stroke(new[] { b - d * 3 - n * 3.6, b + d * 3 - n * 3.6, b + d * 3 + n * 3.6, b - d * 3 + n * 3.6 }, 1.7, Iron.Light, 1, true, false, 0);
        }
        /// <summary>A yoke of black fur over the shoulders. It rises when he is angry.</summary>
        void Mane(bool away)
        {
            double up = this[J.lift] * 4 + this[J.brow] * 2, sw = hang.Hair[2] * .2, t = Lean() * .6; V c = neck + new V(-5 * side, -2); Func<double, double, V> f = (x, y) => c + new V(x + sw * y * -.03, y).Turn(t);
            var yoke = Ink.Curve(true, 7, R(f(-34, 14), f(-31, -1), f(-20, -13 - up), f(-4, -21 - up), f(12, -18 - up), f(25, -8), f(33, 4), f(33, 15), f(18, 17), f(0, away ? 21 : 16), f(-18, 18))); k.Fill(Fur.With(8, .9, .55), Root(c), t, Shag(yoke, 46, 8 + up * .5, new V(-.55 - .3 * side, .35).Turn(t), 5));
            for (int i = 0; i < (Tiny ? 8 : 26); i++) { double u = Chance(i + 60) * 2 - 1, w = Chance(i + 90); V p = Root(f(u * 28, -12 + w * 18 + Math.Abs(u) * 10)), d = new V(-3 - 3 * w + u * 3, 6 + 3 * w).Turn(t); k.Stroke(Ink.Curve(false, 3, p, p + d * .5 + new V(-.6, 0), p + d), 1 + .5 * small, i % 3 == 0 ? Fur.Light : Line, .75, false, true, 2); }
            // from behind there is nothing but mane, so it hangs in locks, each row over the one below
            if (away) for (int row = 3; row >= 0; row--) for (int i = 0; i < 6; i++) { double x = -27 + i * 10.6 + (row % 2) * 5 + Chance(i + row * 9) * 4, y = -14 + row * 8 + Math.Abs(x) * .2, l = 11 + 5 * Chance(i + row * 7 + 40), w = 4.2; V a = f(x, y); k.Fill(Fur.With(4, .9, .7), Root(a), t, Ink.Curve(true, 3, R(f(x - w, y), f(x, y - 2), f(x + w, y), f(x + w * .4 - 1, y + l * .6), f(x - 2.5, y + l), f(x - w * .9, y + l * .55)))); if (!Tiny) k.Stroke(new[] { Root(f(x + .5, y + 1)), Root(f(x - 1, y + l * .7)) }, .9, Fur.Light, .7, false, true, 2); }
        }
        void Tail()
        {
            V a = hip + new V((-10 - 6 * Math.Abs(side)) * Behind, 2); if (this[J.moon] > .5) return; double sw = hang.Cloth[1] * .9 + Math.Sin(now * 1.3) * 5 + this[J.hair]; V p1 = a + V.Down(-58 * Behind + sw * .3, 16), p2 = p1 + V.Down(-22 * Behind + sw, 17), p3 = p2 + V.Down(-34 * Behind + sw * 1.6, 11);
            var c = Ink.Curve(false, 6, R(a, p1, p2, p3)); k.Fill(HideFar.With(3, .8, .4), Root(a), 0, Ink.Tube(c, new[] { 3.4, 2.4, 1.8, 1.5 })); V e = c[c.Length - 1], d = (e - c[c.Length - 3]).Unit; k.Fill(Fur.With(3, .8, .5), e, 0, Shag(Ink.Curve(true, 4, e - d * 3 + d.Side * 2, e + d * 5 + d.Side * 4, e + d * 13, e + d * 5 - d.Side * 4, e - d * 3 - d.Side * 2), 13, 4, d, 40));
        }

        // ---- the rag, the belt and what hangs from it ----
        void Kilt(bool away)
        {
            double t = Lean(), sw = hang.Cloth[0] * .5 + this[J.lean] * -.25, sw2 = hang.Cloth[1] * .8, sit = Math.Max(0, Math.Min(1, this[J.moon])), drop = 1 - .3 * sit; Func<double, double, V> f = (x, y) => Root(On(x, .08) + new V((sw + sw2 * y / 30) * y / 22, y * drop));
            // leather straps at the hips
            foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { double x = q * (.98 - i * .3), w = .13; k.Fill(Leather.With(3, .9, .6), f(x, 0), 0, new[] { f(x - w, -2), f(x + w, -2), f(x + w * 1.15 + q * .1, 16 - i), f(x + q * .1, 19 - i), f(x - w * 1.15 + q * .1, 16 - i) }); k.Dab(f(x + q * .07, 13 - i), 1.5, 1.5, 0, Iron.Light, 1, .6); }
            // one long torn cloth
            var rag = new List<V> { f(-.52, -2), f(.52, -2), f(.58, 14), f(.6, 27), f(.46, 24), f(.4, 33), f(.24, 27), f(.12, 37), f(-.02, 30), f(-.14, 40), f(-.28, 29), f(-.4, 34), f(-.5, 23), f(-.62, 28), f(-.58, 12) };
            k.Fill(Cloth.With(7, .95, .6), Root(hip), t, rag.ToArray()); foreach (var q in new[] { -.3, .02, .3 }) k.Stroke(new[] { f(q, 1), f(q * 1.1 + .03, 14), f(q * 1.15, 28) }, 1.6, Cloth.Shade, .9, false, true, 2); if (!Tiny) { k.Flat(Ink.Oval(f(.26, 17), 1.6, 2.4), Line, .9); k.Flat(Ink.Oval(f(-.3, 21), 1.1, 1.8), Line, .9); }
            // the belt, and a buckle like a skull
            var low = Patch(-1.1, .0, -.5, -.045, 0, -.06, .5, -.045, 1.1, .0); var high = Patch(-1.1, .17, -.5, .125, 0, .11, .5, .125, 1.1, .17); k.Fill(Leather.With(4, .9, .6), Root(hip), t, Ink.Curve(false, 5, low).Concat(Ink.Curve(false, 5, high).Reverse()).ToArray());
            if (away) return; for (int i = 0; i < 6; i++) { double x = -.9 + i * .36; if (Math.Abs(x) < .3) continue; k.Dab(Patch(x, .055)[0], 1.7, 1.7, 0, Iron.Light, 1, .6); }
            V b = Patch(0, .04)[0]; Func<double, double, V> g = (x, y) => b + new V(x, y).Turn(t); k.Fill(Bone.With(3, .9, .7), b, t, Ink.Curve(true, 3, g(-6.5, -5), g(0, -6.5), g(6.5, -5), g(6, 1), g(3, 3), g(2.6, 8), g(-2.6, 8), g(-3, 3), g(-6, 1))); foreach (int q in new[] { -1, 1 }) { k.Flat(Ink.Oval(g(q * 2.9, -1), 1.8, 1.7), Line, 1); k.Stroke(Ink.Curve(false, 3, g(q * 6, -4), g(q * 10, -5), g(q * 10.5, -9)), 2.6, Line, 1, false, false, 2); k.Stroke(Ink.Curve(false, 3, g(q * 6, -4), g(q * 10, -5), g(q * 10.5, -9)), 1.6, Bone.Light, 1, false, false, 2); } k.Stroke(new[] { g(0, 3), g(0, 7) }, .9, Line, .9, false, true, 0);
        }

        // ---- legs: thigh, shin, and the long bone above the hoof ----
        void Legs() { Leg(false); Leg(true); }
        void Leg(bool near)
        {
            double turn = this[near ? J.footNearTurn : J.footFarTurn], sit = Math.Max(0, Math.Min(1, this[J.moon])); int o = near ? -1 : 1; V H = hip + new V(o * 9.5, 1), A = new V(this[near ? J.footNearX : J.footFarX], -this[near ? J.footNearY : J.footFarY]), hock = A + new V(-3.5 * Behind - o * 1.5, -22).Turn(turn * .7), d = hock - H;
            const double La = 23, Lb = 21; double l = Math.Max(4, Math.Min(La + Lb - .2, d.Len)), a = Math.Acos(Math.Max(-1, Math.Min(1, (La * La + l * l - Lb * Lb) / (2 * La * l)))) * 180 / Math.PI; V kn = H + d.Unit.Turn(near ? a : -a) * La + new V(this[J.knee], 0); kn = V.Mix(kn, new V(A.X + o * 2, hip.Y + 3), sit); // sitting, the thighs come towards you
            var w = near ? Hide : HideFar; var f = near ? Fur : Wash.Mix(Fur, HideFar, .15); f.Cut = .8; V down = new V(0, 1);
            var thigh = R(Ink.Tube(Ink.Curve(false, 5, H, V.Mix(H, kn, .5) + new V(o * 2.5, 0), kn), new[] { 13.5, 13.5, 9.6 + 2 * sit })); var shin = R(Ink.Tube(Ink.Curve(false, 5, kn, V.Mix(kn, hock, .45) + new V(o * 1.5, 0), hock), new[] { 9.6 + 1.5 * sit, 8.4, 5.4 })); var cannon = R(Ink.Tube(new[] { hock, V.Mix(hock, A, .5), A + new V(0, -6).Turn(turn) }, new[] { 5.4, 4.9, 6 }));
            V u = (A - hock).Unit; k.Fill(f.With(5, .9, .5), Root(hock), 0, Shag(shin, 26, 5.5, down, near ? 11 : 31), Shag(cannon, 18, 4, down, 17)); k.Fill(w.With(8, .95, .6), Root(H), 0, Shag(thigh, 26, 3.6, new V(o * .4, .9), near ? 71 : 81));
            k.Stroke(Ink.Curve(false, 4, R(V.Mix(H, kn, .25) + new V(o * -4, 0), V.Mix(H, kn, .7) + new V(o * -2, 1), kn + new V(o * -4, 3))), 1.7, w.Shade, .9, false, true, 1); if (!Tiny) for (int i = 0; i < 9; i++) { V p = Root(V.Mix(H, kn, Chance(i + 5)) + new V((Chance(i + 25) - .5) * 17, 0)); k.Stroke(new[] { p, p + new V(o * .8, 4) }, .8, i % 3 == 0 ? w.Light : w.Shade, .8, false, true, 2); }
            // the hoof, split, and the ragged fur over it
            Func<double, double, V> g = (x, y) => Root(A + new V(x - 1 + Behind, y).Turn(turn)); k.Fill(Hoof.With(3, .9, .8), Root(A), turn, new[] { g(-6, -11), g(6.4, -11), g(10.6, -.6), g(10.2, 0), g(2.8, 0), g(1.4, -4), g(.2, 0), g(-8.2, 0), g(-8.6, -.8) }); k.Stroke(new[] { g(1.3, -7.6), g(1.4, -2.6) }, 1.2, Line, 1, false, true, 0); k.Stroke(new[] { g(-5.6, -4.6), g(-6.4, -1.2) }, 1, Hoof.Light, .9, false, true, 1); k.Stroke(new[] { g(4.6, -5.6), g(6.6, -1.6) }, 1, Hoof.Light, .9, false, true, 1);
            k.Fill(f.With(3, .9, .5), Root(A), turn, Shag(Ink.Curve(true, 4, g(-6, -15), g(0, -16.5), g(6, -15), g(7, -11.5), g(0, -10.5), g(-6.6, -11.5)), 15, 3.4, new V(0, 1).Turn(turn), 23));
        }

        // ---- arms ----
        V ns, ne, nh, fs, fe, fh; double nang, fang; bool axeInFar;
        void Limbs() { Limb(true, out ns, out ne, out nh, out nang); Limb(false, out fs, out fe, out fh, out fang); nearHand = nh + V.Down(nang, 6); farHand = fh + V.Down(fang, 6); }
        void Limb(bool near, out V s, out V e, out V h, out double ang)
        { double a = this[near ? J.armNear : J.armFar], b = this[near ? J.elbowNear : J.elbowFar], len = this[near ? J.reachNear : J.reachFar]; s = On(near ? -1 : .98, .84) + new V(near ? -1 : 1, 0); e = s + V.Down(a, 23 * len); h = e + V.Down(a + b, 20.5 * len); ang = a + b + this[near ? J.handNear : J.handFar]; }
        void NearArm() { Arm(true); } void FarArm() { Arm(false); }
        void Arm(bool near)
        {
            V s = near ? ns : fs, e = near ? ne : fe, h = near ? nh : fh; double ang = near ? nang : fang, grip = Math.Max(0, Math.Min(1, this[near ? J.gripNear : J.gripFar])); int o = near ? -1 : 1; var w = near ? Hide : HideFar; bool iron = near, holds = this[J.axe] >= .5 && near != axeInFar; V up = (e - s).Unit, lo = (h - e).Unit;
            var upper = R(Ink.Tube(Ink.Curve(false, 5, s, V.Mix(s, e, .5) + up.Side * (o * -1.8), e), new[] { 11.5, 11.2, 8 })); var fore = R(Ink.Tube(Ink.Curve(false, 5, e, V.Mix(e, h, .35) + lo.Side * (o * -1.4), h), new[] { 8, 9.6, 5.8 }));
            k.Fill(w.With(7.5, .95, .65), Root(s), 0, R(Ink.Oval(s + new V(-o * 1, -1), 13, 12.4, 0, 30)), upper, fore);
            // cords of muscle, and hair along the forearm
            k.Stroke(Ink.Curve(false, 4, R(s + up * 7 + up.Side * 8, s + up * 11.5, s + up * 9 - up.Side * 8)), 1.8, w.Shade, .95, false, true, 1); k.Stroke(Ink.Curve(false, 4, R(V.Mix(s, e, .55) + up.Side * 2, V.Mix(s, e, .85) + up.Side * 3.5, e + lo * 3 + lo.Side * 1)), 1.5, w.Shade, .9, false, true, 1); if (!Tiny) { k.Stroke(Ink.Curve(false, 5, R(V.Mix(s, e, .4) - up.Side * 4, V.Mix(s, e, .7) - up.Side * 1, e - up.Side * 3, V.Mix(e, h, .3) - lo.Side * 2)), .9, w.Light, .6, false, true, 1); }
            for (int i = 0; i < 5; i++) { V p = Root(V.Mix(e, h, .02 + i * .1) - lo.Side * (o * -8)), q = p + (lo * 4 + lo.Side * (o * 3.4)); k.Fill(Fur.With(1, .6, .4), p, 0, new[] { p - lo * 2.2, q, p + lo * 2 }); }
            if (iron) Bracer(e, h, lo); else Shackle(e, h, lo, o);
            if (iron) Pauldron(s, up, o); if (holds) Axe(); Fist(h, ang, grip, near, w);
        }
        void Bracer(V e, V h, V d)
        {
            V n = d.Side; Func<double, double, V> f = (u, x) => Root(V.Mix(e, h, u) + n * x); k.Fill(Leather.With(4, .95, .7), f(.6, 0), 0, Ink.Curve(true, 3, f(.3, 9.6), f(.6, 9.4), f(.98, 7), f(1.0, 0), f(.98, -7), f(.6, -9.4), f(.3, -9.6), f(.26, 0)));
            foreach (double u in new[] { .4, .88 }) { k.Stroke(new[] { f(u, 9.6 - u * 3), f(u + .03, 0), f(u, -9.6 + u * 3) }, 2.8, Line, 1, false, true, 0); k.Stroke(new[] { f(u, 9.6 - u * 3), f(u + .03, 0), f(u, -9.6 + u * 3) }, 1.6, Iron.Light, 1, false, true, 0); } for (int i = -1; i <= 1; i++) k.Dab(f(.64, i * 4.4), 1.6, 1.6, 0, Iron.Light, 1, .6);
        }
        /// <summary>The shackle he never got off, and the links that broke.</summary>
        void Shackle(V e, V h, V d, int o)
        {
            V n = d.Side; Func<double, double, V> f = (u, x) => Root(V.Mix(e, h, u) + n * x); k.Fill(Iron.With(3, 1, .9), f(.86, 0), 0, new[] { f(.74, 8), f(1, 7.4), f(1, -7.4), f(.74, -8) }); k.Stroke(new[] { f(.87, 7), f(.87, -7) }, .9, Line, .8, false, true, 0);
            V p = V.Mix(e, h, .88) + new V(o * 3, 6), at = p; double sw = hang.Cloth[1] * 1.2 + Math.Sin(now * 1.7) * 4; for (int i = 0; i < 4; i++) { double a = sw * (.4 + i * .3); V q = at + V.Down(a, 2.7); var link = i % 2 == 0 ? Ink.Oval(Root(q), 2.1, 3.3, -a, 14) : Ink.Oval(Root(q), .9, 3.3, -a, 12); if (i == 3) link = link.Take(10).ToArray(); k.Stroke(link, 2.4, Line, 1, i < 3, false, 0); k.Stroke(link, 1.2, Iron.Light, 1, i < 3, false, 0); at = at + V.Down(a, 5); }
        }
        void Pauldron(V s, V up, int o)
        {
            double t = Math.Atan2(-up.X, up.Y) * 180 / Math.PI * .45; Func<double, double, V> f = (x, y) => Root(s + new V(x * -o, y).Turn(t)); // x runs towards the neck
            foreach (var q in new[] { new[] { -11.0, -8, -19, -17 }, new[] { -2.0, -13.5, -5, -25 }, new[] { 7.0, -13, 9, -23 } }) k.Fill(Iron.With(2, 1, 1), f(q[0], q[1]), 0, new[] { f(q[0] - 3.4, q[1] + 2.5), f(q[2], q[3]), f(q[0] + 3.4, q[1] - .5) });
            foreach (int i in new[] { 1, 0 }) k.Fill(Iron.With(5, 1, .9), f(0, 0), t, Ink.Curve(true, 4, f(-15.5 - i, 5 + i * 6), f(-13.5, -8 + i * 5), f(-3, -15 + i * 5), f(9, -13 + i * 5), f(14, -3 + i * 5), f(12, 3 + i * 6), f(-2, .5 + i * 6.5)));
            k.Stroke(Ink.Curve(false, 5, f(-14, 2.6), f(-2, -2.2), f(11.4, .6)), 1.4, Iron.Light, .95, false, true, 0); k.Dab(f(-10, .2), 1.3, 1.3, 0, Line, 1, .5); k.Dab(f(8.6, -1.6), 1.3, 1.3, 0, Line, 1, .5); Scratch(f(-7, -10), f(1, -5), 1.2, Line, .9); Scratch(f(3, -11), f(6, -5.5), 1, Line, .8); // dents
        }
        void Fist(V h, double ang, double grip, bool near, Wash w)
        {
            var hand = new List<V[]>(); Func<double, double, V> f = (along, across) => Root(h + V.Down(ang, along) + V.Down(ang + 90, across)); double g = grip * grip * (3 - 2 * grip); int o = near ? 1 : -1; hand.Add(Ink.Curve(true, 4, f(-2, -5), f(3, -7), f(8, -6.6), f(9.4, 0), f(8, 6.6), f(3, 7), f(-2, 5)));
            for (int i = 0; i < 4; i++) { double x = -5.1 + i * 3.4, L = 9.5 * (1 - g * .72) - Math.Abs(i - 1.4) * .7, fan = (i - 1.5) * 7 * (1 - g); V a = h + V.Down(ang, 6.5) + V.Down(ang + 90, x), m = a + V.Down(ang + fan, L * .55), b = m + V.Down(ang + fan + g * 40 * o, L * .5); hand.Add(R(Ink.Tube(new[] { a, m, b }, new[] { 2.5, 2.4, 1.9 }))); }
            { V a = h + V.Down(ang, 3) + V.Down(ang + 90, 5.4 * o), m = a + V.Down(ang + (52 - 80 * g) * o, 5), b = m + V.Down(ang + (24 - 110 * g) * o, 4); hand.Add(R(Ink.Tube(new[] { a, m, b }, new[] { 2.9, 2.7, 2 }))); }
            k.Fill(Wash.Mix(w, Fur, .22).With(4, .95, .8), Root(h), -ang, hand.ToArray()); for (int i = 0; i < 3; i++) k.Stroke(new[] { f(5.6, -3.4 + i * 3.4), f(9.8, -3.4 + i * 3.4) }, 1.1, Line, .85, false, true, 1); if (g > .4) k.Stroke(Ink.Curve(false, 3, f(6.2, -6.4), f(5.2, 0), f(6.2, 6.4)), 1.1, w.Light, .7, false, true, 1);
        }

        // ---- the axe ----
        const double Haft = 52;
        void Axe()
        {
            double q = Math.Max(0, Math.Min(1, this[J.axe])); q = q * q * (3 - 2 * q); V d1 = V.Down(this[J.axeTurn]); double mix = Math.Max(0, Math.Min(1, this[J.axeSide] * .5 + .5)); V hold = V.Mix(nh + V.Down(nang, 5), fh + V.Down(fang, 5), mix), p1 = hold - d1 * (Haft * this[J.axeGrip]); double deep = p1.Y + d1.Y * (Haft + 18) - 3; if (d1.Y > .5 && deep > 0) p1 = p1 - d1 * (deep / d1.Y); // it stands on the ground, never in it
            double back = -146 + Lean(); V d0 = V.Down(back), p0 = Mid(.5) - d0 * 22; double turn = back + (Near(this[J.axeTurn], back) - back) * q; V p = V.Mix(p0, p1, q), d = V.Down(turn), n = d.Side; Func<double, double, V> f = (along, across) => Root(p + d * along + n * across);
            // the haft, bound in rag
            k.Fill(Leather.With(2.4, 1, .8), f(20, 0), -turn, Ink.Tube(new[] { f(-3, 0), f(Haft * .5, .5), f(Haft + 5, 0) }, new[] { 2.5, 2.3, 2.5 })); for (int i = 0; i < 6; i++) k.Stroke(new[] { f(4 + i * 3.4, -2.8), f(6 + i * 3.4, 2.8) }, 1.3, i % 2 == 0 ? Tone(0xA89878, 0xCDBB92) : Line, .95, false, true, 0); k.Fill(Iron.With(2, 1, .9), f(-3, 0), 0, Ink.Oval(f(-4, 0), 3.5, 3.5));
            // two crescent blades, notched by use
            foreach (int s in new[] { -1, 1 })
            {
                var edge = Ink.Curve(false, 5, f(Haft - 17, s * 15), f(Haft - 9, s * 21.5), f(Haft + 1, s * 23.5), f(Haft + 11, s * 21), f(Haft + 18, s * 14)); var blade = new List<V> { f(Haft - 4.5, s * 2) }; blade.AddRange(Ink.Curve(false, 4, f(Haft - 5, s * 5), f(Haft - 9.5, s * 10), f(Haft - 17, s * 15))); blade.AddRange(edge); blade.AddRange(Ink.Curve(false, 4, f(Haft + 18, s * 14), f(Haft + 9.5, s * 10), f(Haft + 5, s * 5))); blade.Add(f(Haft + 4.5, s * 2));
                int nick = blade.IndexOf(edge[s < 0 ? 7 : 13]); if (nick > 0) blade[nick] = blade[nick] + (f(Haft, 0) - blade[nick]).Unit * 4.6; // a bite out of the edge
                k.Fill(Iron.With(6, 1, .85), f(Haft, s * 12), -turn, blade.ToArray()); var inner = Ink.Curve(false, 5, f(Haft - 14, s * 13), f(Haft - 7, s * 17), f(Haft + 1, s * 18.6), f(Haft + 9, s * 16.8), f(Haft + 15, s * 12)); k.Flat(edge.Concat(inner.Reverse()).ToArray(), Iron.Light, .95); k.Stroke(inner, 1, Line, .8, false, true, 1);
                Scratch(f(Haft - 5, s * 8), f(Haft + 5, s * 15), 1, Line, .7); if (!Tiny) Scratch(f(Haft + 2, s * 7), f(Haft + 7, s * 13), .8, Iron.Light, .8); k.Flat(Ink.Curve(true, 3, f(Haft + 9, s * 20), f(Haft + 3, s * 22), f(Haft - 3, s * 19), f(Haft + 4, s * 15)), 0x5A1512, .5); // old stains
            }
            k.Fill(Iron.With(2, 1, .9), f(Haft, 0), 0, new[] { f(Haft - 7, -4), f(Haft + 7, -4), f(Haft + 7, 4), f(Haft - 7, 4) }); k.Fill(Iron.With(2, 1, 1), f(Haft + 8, 0), 0, new[] { f(Haft + 7, -3), f(Haft + 17, 0), f(Haft + 7, 3) }); foreach (int s in new[] { -3, 3 }) k.Dab(f(Haft + s, 0), 1.5, 1.5, 0, Line, 1, .6); Blade = f(Haft + 10, 0);
        }
        V Blade;
        static double Near(double a, double to) { while (a - to > 180) a -= 360; while (a - to < -180) a += 360; return a; }

        // ---- head ----
        double Tilt() { return this[J.headTurn] + this[J.lean] * .25; }
        /// <summary>A point of the head: x to his left, y up, z out along the muzzle. depth says how near you it is.</summary>
        V P(double x, double y, double z, out double depth)
        {
            double p = pitch * Math.PI / 180, w = yaw * Math.PI / 180, Y = y * Math.Cos(p) + z * Math.Sin(p), Z = z * Math.Cos(p) - y * Math.Sin(p); depth = Z * Math.Cos(w) - x * Math.Sin(w); return Root(head + new V(x * Math.Cos(w) + Z * Math.Sin(w), -Y).Turn(Tilt()));
        }
        V P(double x, double y, double z) { double d; return P(x, y, z, out d); }
        double Big { get { return (this[J.rootSx] + this[J.rootSy]) * .5; } }
        V[] Bone_(V a, V b, double ra, double rb) { if ((b - a).Len < .8) return Ink.Oval(a, Math.Max(ra, rb) * Big, Math.Max(ra, rb) * Big); return Ink.Tube(new[] { a, V.Mix(a, b, .5), b }, new[] { ra * Big, (ra + rb) * .5 * Big, rb * Big }); }
        double Jaw { get { return Math.Max(0, this[J.open]) * 9; } }
        V[][] SkullShapes()
        {
            double j = Jaw; return new[] { Ink.Oval(P(0, 5, 0), 14 * Big, 13 * Big), Bone_(P(-6, 6, 7), P(6, 6, 7), 7.6, 7.6), Bone_(P(0, 3, 10), P(0, -6, 24), 9.4, 8.6), Bone_(P(-7, -2, 6), P(-3, -8, 23), 8, 6.6), Bone_(P(7, -2, 6), P(3, -8, 23), 8, 6.6), Bone_(P(-4.4, -7.5, 25.5), P(4.4, -7.5, 25.5), 6.8, 6.8) };
        }
        void HeadBack()
        {
            Ear(-1); Ear(1); Horn(-1); Horn(1); k.Fill(HideFar.With(7, .9, .4), Root(head), Tilt(), SkullShapes()); V c = P(0, 6, -4); k.Fill(Fur.With(6, .9, .5), c, Tilt(), Shag(Ink.Oval(c, 14.5 * Big, 14 * Big), 24, 6 * Big, new V(0, 1), 3));
        }
        void Head()
        {
            double z, t = Tilt(); foreach (int s in new[] { -1, 1 }) { P(s * 14, 11, 0, out z); if (z < 0) { Ear(s); Horn(s); } }
            Beard(); Mouth(); k.Fill(Hide.With(8, .95, .6), Root(head), t, SkullShapes());
            k.Flat(Ink.Curve(true, 4, P(-3.6, 8, 15), P(3.6, 8, 15), P(4, -1, 25), P(3, -4, 31), P(-3, -4, 31), P(-4, -1, 25)), Pale.Base, .8); // the long flat of the nose
            foreach (int s in new[] { -1, 1 }) { P(s * 8, 0, 12, out z); if (z < -4) continue; k.Flat(Ink.Curve(true, 3, P(s * 5, 3, 15.5), P(s * 11, 2, 11), P(s * 9.6, -4, 14), P(s * 5.6, -3, 23)), Hide.Shade, .7); k.Stroke(Ink.Curve(false, 4, P(s * 10, 1, 13), P(s * 8.4, -5, 17), P(s * 6.6, -5, 25)), 1.3, Hide.Shade, .9, false, true, 1); }
            Snout(); Tusks(); foreach (int s in new[] { -1, 1 }) Eye(s);
            // a cut that went through the brow and down the cheek
            const int m = -1; if (P(m * 9, 6, 14, out z).X > -999 && z > 4) { var c = Ink.Curve(false, 4, P(m * 11.5, 15, 8), P(m * 9.6, 9, 14), P(m * 8, 1, 16), P(m * 8.6, -4, 18)); k.Stroke(c, 2.6 * Big, Hide.Shade, .8, false, false, 1); k.Stroke(c, 1.4 * Big, Scar, 1, false, false, 1); }
            foreach (int s in new[] { -1, 1 }) { P(s * 14, 11, 0, out z); if (z >= 0) { Ear(s); Horn(s); } } Forelock();
        }
        void Horn(int s)
        {
            bool broken = s == -1; var c = new List<V> { P(s * 9, 13, 0), P(s * 18, 16.5, -1), P(s * 28, 18, 2), P(s * 34, 25, 7), P(s * 35, 35, 11), P(s * 29, 44, 14) }; var q = Ink.Curve(false, 5, c.ToArray()); double[] rad = { 6.6, 6.2, 5.4, 4.2, 2.7, .5 }; if (broken) { q = q.Take(17).ToArray(); rad = new[] { 6.6, 6.3, 5.7, 4.9, 4 }; }
            var o = Ink.Tube(q, rad.Select(r => r * Big).ToArray()); if (broken) { V e = q[q.Length - 1], d = (e - q[q.Length - 3]).Unit, n = d.Side; o = q.Select((p, i) => { V a = (q[Math.Min(q.Length - 1, i + 1)] - q[Math.Max(0, i - 1)]).Unit.Side; return p + a * (Ink.Lerp(rad, i / (double)(q.Length - 1)) * Big); }).Concat(new[] { e + (d * 5 + n * 2.2) * Big, e + (d * .6 + n * .8) * Big, e + (d * 6.8 - n * 1.6) * Big, e + (d * 1.2 - n * 3) * Big }).Concat(q.Select((p, i) => { V a = (q[Math.Min(q.Length - 1, i + 1)] - q[Math.Max(0, i - 1)]).Unit.Side; return p - a * (Ink.Lerp(rad, i / (double)(q.Length - 1)) * Big); }).Reverse()).ToArray(); }
            k.Fill(Bone.With(4, 1, .8), q[0], 0, o); int dark = Bone.Shade; for (int i = 2; i < q.Length - 6; i += Tiny ? 4 : 2) { V a = (q[i + 1] - q[i - 1]).Unit, n = a.Side; double r = Ink.Lerp(rad, i / (double)(q.Length - 1)) * Big; k.Stroke(Ink.Curve(false, 3, q[i] + n * r, q[i] + a * 1.6, q[i] - n * r), 1.1, dark, .85, false, true, 0); }
            if (!broken) { var tip = q.Skip(q.Length - 9).ToArray(); k.Stroke(tip, 5 * Big, 0x2A1E18, .75, false, true, 0); k.Stroke(new[] { q[8], q[13], q[17] }, 1.2, Bone.Light, .8, false, true, 1); } else k.Stroke(new[] { q[9], q[13], q[16] }, 1, Line, .9, false, true, 1); // a crack running down from the break
        }
        void Ear(int s)
        {
            double fl = this[J.hair] * .2 + this[J.brow] * -3; V a = P(s * 12, 8, -2), b = P(s * 21, 7 + fl, -4), c = P(s * 29, 1 + fl, -4), d = P(s * 21, 0 + fl, -1), e = P(s * 12, 3, 0); k.Fill(HideFar.With(3, .9, .6), a, 0, Shag(Ink.Curve(true, 4, a, b, c, d, e), 14, 2.6, (c - a).Unit, 9 + s)); k.Flat(Ink.Curve(true, 3, V.Mix(a, d, .5), V.Mix(b, d, .5), V.Mix(c, d, .3), d), 0x3A1A18, .8);
            if (s == 1) { V r = P(s * 22, -1 + fl, -1); k.Stroke(Ink.Oval(r + new V(0, 1.8), 2.3 * Big, 2.7 * Big, 0, 14), 2, Line, 1, true, false, 0); k.Stroke(Ink.Oval(r + new V(0, 1.8), 2.3 * Big, 2.7 * Big, 0, 14), 1, Iron.Light, 1, true, false, 0); }
        }
        void Forelock()
        {
            double sw = hang.Hair[1] * .1; for (int i = 0; i < 9; i++) { double u = (i - 4) / 4.0; if (i % 2 == 1) u *= .8; V a = P(u * 10, 17.5 - Math.Abs(u) * 2, 1), b = P(u * 11 + sw * .3, 14.5, 11), c = P(u * 9.5 + sw + (Chance(i) - .5) * 4, 7.5 + Math.Abs(u) * 3.5 + Chance(i + 9) * 3, 17); V n = (c - a).Unit.Side * (3.6 * Big); k.Line = .5; k.Fill(Fur.With(2.5, .9, .7), a, 0, Ink.Curve(false, 3, a - n, b - n * .7, c).Concat(Ink.Curve(false, 3, c, b + n * .7, a + n)).ToArray()); k.Line = .95; }
        }
        void Beard()
        {
            double j = Jaw, sw = hang.Hair[3] * .18; V a = P(-8, -7, 9), b = P(8, -7, 9), c = P(0, -15 - j, 21); V d = new V(sw, 0); var chin = Bone_(P(0, -8 - j * .4, 8), P(0, -13.5 - j, 23), 8.4, 5.6); k.Fill(Fur.With(5, .9, .5), c, 0, Shag(chin, 24, 9 * Big, new V(sw * .05, 1), 15), Shag(new[] { a, b, c + d + new V(5, 12) * Big, c + d + new V(0, 17) * Big, c + d + new V(-6, 11) * Big }, 16, 6 * Big, new V(0, 1), 19));
        }
        void Tusks()
        {
            double j = Jaw;
            // the tusks stand up from the lower jaw whatever he does
            foreach (int s in new[] { -1, 1 }) { double z; V a = P(s * 7.6, -11.5 - j, 23, out z); if (z < 2) continue; V tip = a + new V(s * 1.8, -9) * Big; k.Fill(Bone.With(1.5, .8, .8), a, 0, Ink.Curve(false, 3, a + new V(-2.4, 1) * Big, a + new V(-1.6 + s, -5) * Big, tip).Concat(Ink.Curve(false, 3, tip, a + new V(1.8 + s, -4.4) * Big, a + new V(2.4, 1) * Big)).ToArray()); }
        }
        void Mouth()
        {
            double j = Jaw, grin = Math.Max(0, this[J.smile] - .5) * 3; V l = P(-8.6, -8 + grin, 17), r = P(8.6, -8 + grin, 17), m = P(0, -12.5, 31), lowL = P(-6, -13 - j, 24), lowR = P(6, -13 - j, 24), low = P(0, -15 - j, 28);
            k.Fill(HideFar.With(4, .9, .6), low, 0, Ink.Curve(true, 5, l, P(-7, -15 - j, 21), P(-3, -18.5 - j, 26), P(3, -18.5 - j, 26), P(7, -15 - j, 21), r, P(0, -8, 24)));
            if (j > .6) { k.Flat(Ink.Curve(true, 4, l, m, r, lowR, low, lowL), 0x3A0B0C, 1, false); for (int i = 0; i < 5; i++) { double u = (i - 2) / 2.6; V a = P(u * 7.4, -12 + Math.Abs(u) * 2.5, 29 - Math.Abs(u) * 8); k.Flat(new[] { a + new V(-1.9, -1) * Big, a + new V(1.9, -1) * Big, a + new V(.6, 3.4 + j * .1) * Big, a + new V(-.8, 3.2) * Big }, Bone.Light, 1, false); } }
        }
        V nosL, nosR;
        void Snout()
        {
            double t = Tilt(), z; nosL = P(-4.8, -7, 31.5); nosR = P(4.8, -7, 31.5); k.Flat(Ink.Curve(true, 4, P(-8.6, -4.5, 28), P(0, -2.5, 32), P(8.6, -4.5, 28), P(8.8, -10.5, 28), P(0, -13.8, 31), P(-8.8, -10.5, 28)), 0x231716, .85);
            double fl = 1 + .3 * this[J.steam] + .15 * this[J.brow]; foreach (int s in new[] { -1, 1 }) { V c = P(s * 4.8, -7.2, 31.5, out z); if (z < 3) continue; double fore = .5 + .5 * Math.Max(0, Math.Cos((yaw + s * 24) * Math.PI / 180)); k.Flat(Ink.Oval(c, 2.9 * fl * fore * Big, 2.1 * fl * Big, t - s * 24), 0x050303, 1); k.Stroke(Ink.Curve(false, 4, P(s * 8, -7, 29.5), P(s * 6, -4.2, 31), P(s * 2.2, -5.4, 32)), 1.3 * Big, Tone(0x8A6A60, 0xB08C7C), .95, false, true, 1); }
            // the ring
            V r = P(0, -12, 33) + new V(hang.Hair[0] * .05, 3.4 * Big); var ring = Ink.Oval(r, 4.4 * Big * (.45 + .55 * Math.Abs(Math.Cos(yaw * Math.PI / 180))), 4.8 * Big, t, 22); k.Stroke(ring, 3.5 * Big, Line, 1, true, false, 0); k.Stroke(ring, 2 * Big, Iron.Base, 1, true, false, 0); k.Stroke(ring.Skip(9).Take(8).ToArray(), 1.5 * Big, Iron.Light, 1, false, false, 1);
        }
        V eyeL, eyeR; double seeL, seeR;
        void Eye(int s)
        {
            double z; V c = P(s * 8.4, 5, 14.4, out z); double see = Math.Max(0, Math.Min(1, (z - 1) / 7)); if (s < 0) { eyeL = c; seeL = see; } else { eyeR = c; seeR = see; } if (see <= .03) return; double anger = .55 + this[J.brow] * .5 - this[J.worry] * 1.1, lid = Math.Max(0, Math.Min(1, Math.Max(this[J.lid] * .92, this[J.happy] * .62))), wide = this[J.wide];
            V inn = P(s * 4.6, 3.2, 16.4), outr = P(s * 12, 6.6, 10.8), top = P(s * 8, 7.4 + wide * 2, 13.8), bot = P(s * 8.6, 2.5 - wide, 14.6); k.Flat(Ink.Curve(true, 4, inn, top, outr, bot), 0x090404, 1, false);
            if (lid < .93)
            {
                V hi = V.Mix(top, bot, lid * .9 + .12), g = V.Mix(c, V.Mix(hi, bot, .5), .5) + new V(this[J.gazeX] * 1.7, this[J.gazeY] * 1.1) * Big; var slit = Ink.Curve(true, 4, V.Mix(inn, bot, .12), hi, V.Mix(outr, bot, .12), V.Mix(bot, hi, .1)); k.Flat(slit, Tone(0xB8380C, 0xE8500E), see, false); double r = (1.8 + .5 * small + wide * .4) * Big; k.Dab(g, r * 1.9, r * 1.4, 0, EmberCore, see, .35, false); k.Dab(c, 7 * Big, 5 * Big, 0, Ember, .3 * see * (1 - lid * .6), 0, false); if (!Tiny) k.Flat(Ink.Oval(g, .8 * Big, 1.7 * Big), 0x1A0503, .9, false);
            }
            else k.Stroke(Ink.Curve(false, 3, inn, V.Mix(c, bot, .7), outr), 1.2 * Big, Tone(0x9A6E5A, 0xC08C70), .9, false, false, 1);
            // the brow is a ledge: low over the nose when he is angry
            V b0 = P(s * 2.4, 6.4 - anger * 2.6 + 2.5, 18), b1 = P(s * 8, 9.6 - anger * .6 + this[J.wide] * 1.6, 16), b2 = P(s * 14.6, 11.6 + anger * 1.2, 8.6), b3 = P(s * 13, 15, 7), b4 = P(s * 6, 14, 13), b5 = P(s * 1.6, 11.5, 17); k.Fill(Hide.With(3, 1, .9), c, 0, Ink.Curve(true, 4, b0, b1, b2, b3, b4, b5)); k.Stroke(Ink.Curve(false, 4, b0, b1, b2), 2.6 * Big, Line, 1, false, false, 1);
        }

        // ---- the throne: black stone that grinds up out of the ground, horns of iron, the skulls of whoever sat there before ----
        /// <summary>Everything below the ground is not there yet.</summary>
        static V[] Risen(double s, double height, IEnumerable<V> p) { double down = height * (1 - s); return p.Select(q => new V(q.X, Math.Min(q.Y + down, 0))).ToArray(); }
        void Throne()
        {
            double s = Math.Max(0, Math.Min(1.04, this[J.moon])); if (s < .02) return; const double H = 158; V at = new V(0, H * (1 - s)); Func<V[], V[]> f = p => Risen(s, H, p); double was = k.Line; k.Line = 1.1; const int w = 1;
            foreach (int q in new[] { -1, 1 })
            {   // tall posts ending in iron horns
                k.Fill(Iron.With(3, 1, .9), at, 0, f(Ink.Curve(true, 4, new V(q * 40, -122), new V(q * 50, -128), new V(q * 55, -141), new V(q * 50, -156), new V(q * 47, -142), new V(q * 38, -134)))); k.Fill(Stone.With(5, 1, .7), at, 0, f(new[] { new V(q * 36, 0), new V(q * 37, -60), new V(q * 36, -122), new V(q * 40, -128), new V(q * 48, -124), new V(q * 49, -70), new V(q * 53, 0) }));
                foreach (double y in new[] { -112.0, -74 }) k.Stroke(f(new[] { new V(q * 36, y), new V(q * 50, y) }), 3.4, Iron.Base, 1, false, true, 0);
            }
            k.Fill(StoneFar.With(9, 1, .6), at, 0, f(new[] { new V(-38, 0), new V(-38, -116), new V(-30, -124), new V(-22, -120), new V(-14, -134), new V(-6, -130), new V(1, -146), new V(8, -131), new V(15, -136), new V(23, -121), new V(31, -125), new V(38, -116), new V(38, 0) }));
            foreach (var c in new[] { new[] { -30.0, -118, -22, -96, -27, -80 }, new[] { 26.0, -120, 20, -104, 25, -90 }, new[] { 33.0, -60, 26, -50, 30, -38 } }) k.Stroke(f(new[] { new V(c[0], c[1]), new V(c[2], c[3]), new V(c[4], c[5]) }), 1.5, Line, 1, false, true, 2);
            // a torn banner over one side, and a skull above it
            k.Fill(Cloth.With(5, 1, .6), at, 0, f(new[] { new V(w * -37, -108), new V(w * -51, -106), new V(w * -53, -70), new V(w * -50, -52), new V(w * -47, -60), new V(w * -44, -44), new V(w * -41, -57), new V(w * -38, -48) })); if (s > .93) { Skull(new V(w * -45, -112), 7.5, w * 6); }
            // seat, arms, step
            k.Fill(Stone.With(6, 1, .7), at, 0, f(new[] { new V(-34, 0), new V(-34, -30), new V(34, -30), new V(34, 0) })); foreach (int q in new[] { -1, 1 }) { k.Fill(Stone.With(4, 1, .8), at, 0, f(new[] { new V(q * 36, 0), new V(q * 37, -46), new V(q * 56, -46), new V(q * 57, 0) })); k.Fill(Stone.With(3, 1, 1), at, 0, f(new[] { new V(q * 33, -45), new V(q * 34, -53), new V(q * 58, -53), new V(q * 60, -45) })); k.Stroke(f(new[] { new V(q * 47, -40), new V(q * 45, -26), new V(q * 49, -14) }), 1.3, Line, .9, false, true, 2); }
            k.Fill(Stone.With(3, 1, .9), at, 0, f(new[] { new V(-66, 0), new V(-63, -8), new V(63, -8), new V(66, 0) })); if (s > .93) { Skull(new V(w * 60, -5), 6.6, -14 * w); Skull(new V(w * -61, -5), 6, 12 * w); } k.Line = was;
        }
        void Skull(V c, double r, double turn)
        {
            Func<double, double, V> g = (x, y) => c + new V(x * r, y * r).Turn(turn); k.Fill(Bone.With(3, 1, .7), c, turn, Ink.Curve(true, 4, g(-.95, -.2), g(-.6, -.95), g(.6, -.95), g(.95, -.2), g(.62, .4), g(.5, .95), g(-.5, .95), g(-.62, .4))); foreach (int s in new[] { -1, 1 }) k.Flat(Ink.Oval(g(s * .42, -.08), r * .27, r * .3), Line, 1); k.Flat(new[] { g(0, .2), g(.14, .48), g(-.14, .48) }, Line, 1); if (r > 6.5) foreach (double x in new[] { -.24, 0, .24 }) k.Stroke(new[] { g(x, .62), g(x, .95) }, .7, Line, .9, false, true, 0);
        }

        // ---- the gate of the labyrinth, where he comes from and goes back to ----
        const double GateHigh = 176;
        static V[] Arch(double half, double spring, double top) { var o = new List<V> { new V(-half, 0), new V(-half, -spring) }; for (int i = 1; i < 12; i++) { double a = Math.PI * i / 12; o.Add(new V(-Math.Cos(a) * half, -spring - Math.Sin(a) * (top - spring))); } o.Add(new V(half, -spring)); o.Add(new V(half, 0)); return o.ToArray(); }
        static V[] DoorShape(double s) { return Risen(Math.Min(1, s), GateHigh, Arch(46, 104, 150)); }
        void Gate(double s)
        {
            s = Math.Min(1, s); double was = k.Line; k.Line = 1.2; V at = new V(0, GateHigh * (1 - s)); Func<IEnumerable<V>, V[]> f = p => Risen(s, GateHigh, p); k.Fill(Stone.With(8, 1, .7), at, 0, f(Arch(60, 104, 168))); k.Flat(f(Arch(46, 104, 150)), 0x080506, 1); k.Dab(new V(0, 0), 44, 42 * s, 0, 0x7A1E0C, .4 * s); k.Stroke(f(Arch(46, 104, 150)), 2.2, Line, 1, false, false, 0);
            foreach (int q in new[] { -1, 1 }) for (int i = 1; i < 6; i++) k.Stroke(f(new[] { new V(q * 46, -i * 21 + (q > 0 ? 6 : 0)), new V(q * 60, -i * 21 + (q > 0 ? 4 : 2)) }), 1.7, Line, 1, false, false, 0); for (int i = 1; i < 8; i++) { double a = Math.PI * i / 8; V d = new V(-Math.Cos(a), -Math.Sin(a)); k.Stroke(f(new[] { new V(d.X * 46, -104 + d.Y * 46), new V(d.X * 60, -104 + d.Y * 64) }), 1.7, Line, 1, false, false, 0); }
            foreach (var c in new[] { new[] { -57.0, -90, -52, -76, -55, -64 }, new[] { 50.0, -40, 55, -28, 51, -16 } }) k.Stroke(f(new[] { new V(c[0], c[1]), new V(c[2], c[3]), new V(c[4], c[5]) }), 1.2, Line, .9, false, false, 2);
            if (s > .96) { V b = new V(0, -160); foreach (int q in new[] { -1, 1 }) { var h = Ink.Tube(Ink.Curve(false, 4, b + new V(q * 6, -2), b + new V(q * 17, -3), b + new V(q * 22, -13)), new[] { 3.4, 2.8, .5 }); k.Fill(Bone.With(2, 1, .8), b, 0, h); } k.Fill(Bone.With(3, 1, .7), b, 0, Ink.Curve(true, 4, b + new V(-8, -5), b + new V(0, -7), b + new V(8, -5), b + new V(6, 3), b + new V(3.4, 13), b + new V(-3.4, 13), b + new V(-6, 3))); foreach (int q in new[] { -1, 1 }) k.Flat(Ink.Oval(b + new V(q * 3.8, 0), 2, 1.7, q * 20), Line, 1); }
            k.Line = was;
        }
        /// <summary>In the dark only his eyes can be seen.</summary>
        void Smoulder(double a) { a *= 1 - Math.Min(1, this[J.lid]); foreach (var e in new[] { new { P = eyeL, S = seeL }, new { P = eyeR, S = seeR } }) if (e.S > .1) { k.Dab(e.P, 9 * Big, 6 * Big, 0, Ember, .5 * a * e.S, 0, false); k.Dab(e.P, 3.4 * Big, 1.9 * Big, 0, EmberCore, a * e.S, .3, false); } }

        // ---- dust, breath and sparks ----
        void Dust(bool front)
        {
            double d = Math.Min(1.2, this[J.dust]); for (int i = front ? 1 : 0; i < 16; i += 2) { double u = Frac(now * .9 + Chance(i)), way = i % 4 < 2 ? 1 : -1, x = this[J.rootX] + way * (10 + 46 * Chance(i + 3) * (.4 + u)), y = -4 - 22 * u * Chance(i + 7), r = (6 + 12 * u) * d; k.Dab(new V(x, y), r * 1.3, r, 0, Chance(i + 2) > .5 ? 0x8C7A6A : 0x5E5048, .55 * (1 - u) * Math.Min(1, d), .1, false); }
            if (front) for (int i = 0; i < 7; i++) { double u = Frac(now * 1.5 + Chance(i + 40)), way = i % 2 == 0 ? 1 : -1; V p = new V(this[J.rootX] + way * (12 + 40 * Chance(i + 44) * u), -40 * Chance(i + 47) * u * (1 - u) * 4 - 1); k.Flat(Ink.Oval(p, 1.7 * d, 1.4 * d, i * 40, 6), 0x2E2622, .95 * Math.Min(1, d), false); }
        }
        void Extras()
        {
            double s = Math.Min(1, this[J.steam]); if (s > .03 && Math.Abs(yaw) < 100) foreach (int q in new[] { -1, 1 }) { V a = q < 0 ? nosL : nosR; for (int i = 0; i < 5; i++) { double u = Frac(now * 1.25 + i / 5.0 + (q > 0 ? .1 : 0)); V p = a + new V((q * 13 + side * 12) * u, 9 * u - 13 * u * u) * Big; k.Dab(p, (2 + 7 * u) * Big, (1.7 + 5 * u) * Big, 0, 0xE9E4DE, .75 * s * (1 - u) * Math.Min(1, u * 6), .1, false); } }
            s = this[J.spark]; if (s > .03) for (int i = 0; i < 14; i++) { double u = Frac(now * 2.1 + Chance(i + 11)), a = Chance(i + 17) * 360; V d = V.Down(a, (6 + 26 * Chance(i + 23)) * u) + new V(0, 16 * u * u), p = Blade + d; V tail = d.Unit * (3.4 * (1 - u)); k.Stroke(new[] { p - tail, p }, 1.7, i % 3 == 0 ? EmberCore : Ember, s * (1 - u), false, false, 0); }
            s = this[J.whet]; if (s > .03) { V p = Root(farHand); k.Fill(Stone.With(2, 1, 1), p, 0, new[] { p + new V(-7, -3) * s, p + new V(7, -4) * s, p + new V(8, 2) * s, p + new V(-6, 3) * s }); }
            s = this[J.zed]; if (s > .03) { V a = V.Mix(nosL, nosR, .5); for (int i = 0; i < 3; i++) { double u = Frac(now * .3 + i / 3.0); k.Dab(a + new V(6 + u * 16, 2 - u * 18), 2.5 + 6 * u, 2 + 4.5 * u, 0, 0xD8D2CC, .5 * s * Math.Sin(Math.PI * u), .1, false); } }
        }
    }
}
