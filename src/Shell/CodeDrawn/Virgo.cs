using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Shell
{
    /// <summary>
    /// Virgo, the harvest maiden: long waves of dark hair, a crown of wheat and flowers, an ivory gown worked in gold.
    /// Every line is drawn from the pose numbers, so she can be any size and stop at any point between two poses.
    /// </summary>
    public sealed class Virgo : ICodeDrawn
    {
        // two paintboxes: the full one, and a bolder one for desktop size, where close browns run together
        static readonly Wash[] Full = { new Wash(0xA9694A, 0x6B3A2C, 0xDA9F74), new Wash(0x95593F, 0x5E3227, 0xC08560), new Wash(0xF6ECD8, 0xB9A184, 0xFFFDF5), new Wash(0xE6D8C0, 0xA68F76, 0xF6ECDA), new Wash(0xE3B052, 0x96602A, 0xFFE9A6), new Wash(0x4F8E96, 0x255463, 0x9CCFC9), new Wash(0x3F2520, 0x1D0F0D, 0x7C4A36), new Wash(0x5E372A, 0x2C1713, 0xA8694A), new Wash(0xE58B66, 0xA94B3C, 0xFBC7A0), new Wash(0xFFF5E2, 0xD9BE96, 0xFFFFFF), new Wash(0x7FA897, 0x3E6A64, 0xC3DCC0), new Wash(0xA7AF6E, 0x667040, 0xDDDFA4), new Wash(0xFBF0D6, 0xCDB182, 0xFFFDF2), new Wash(0xF7E9C4, 0xCDAF7C, 0xFFFBEA), new Wash(0xFFE9A4, 0xF0B95A, 0xFFFDF0) };
        static readonly Wash[] Bold = { new Wash(0xBE7850, 0x743C29, 0xF2BC8A), new Wash(0xA4623F, 0x63321F, 0xD6935F), new Wash(0xFFF7E6, 0xB8976C, 0xFFFFFF), new Wash(0xEBDCC0, 0x9C8058, 0xFBF1DD), new Wash(0xF2BA3C, 0x935616, 0xFFF1A0), new Wash(0x2C93A2, 0x0D4A5E, 0x9BE6DE), new Wash(0x29130F, 0x110706, 0x6A3422), new Wash(0x632A1A, 0x260F0A, 0xB8603A), new Wash(0xF47A4E, 0xAE362B, 0xFFC79C), new Wash(0xFFF9EC, 0xD0AC78, 0xFFFFFF), new Wash(0x5DB08F, 0x1F6156, 0xBDEBCB), new Wash(0xA9BA4E, 0x566424, 0xE8EC9A), new Wash(0xFFF4D8, 0xBE9A60, 0xFFFFFF), new Wash(0xFFEDBE, 0xC79C54, 0xFFFDEB), new Wash(0xFFE78C, 0xF0A92E, 0xFFFDF0) };
        Wash Skin, SkinFar, Gown, GownFar, Gold, Teal, HairDark, HairWarm, Coral, Cream, LeafTeal, LeafOlive, Paper, MoonWash, StarWash; double small = -1;
        /// <summary>1 when she is so small that only big shapes can be read, 0 when there is room for every detail.</summary>
        void Mix(double to)
        {
            if (to == small) return; small = to; var w = Full.Select((f, i) => Wash.Mix(f, Bold[i], to)).ToArray();
            Skin = w[0]; SkinFar = w[1]; Gown = w[2]; GownFar = w[3]; Gold = w[4]; Teal = w[5]; HairDark = w[6]; HairWarm = w[7]; Coral = w[8]; Cream = w[9]; LeafTeal = w[10]; LeafOlive = w[11]; Paper = w[12]; MoonWash = w[13]; StarWash = w[14];
        }
        int Tone(int full, int bold) { return Ink.Mix(full, bold, small); } bool Tiny { get { return small > .5; } }
        const int Line = 0x4A2B20, Lash = 0x23110E, GoldLine = 0x8E5F28;

        Ink k; double[] v; double yaw, pitch, side, now; V hip, neck, head; V[] spine; Trail hang;
        double this[J j] { get { return v[(int)j]; } }
        public bool Handed { get { return false; } } public bool Flipped { get; set; } public V FarPaw { get { return Root(farHand); } } public V NearPaw { get { return Root(nearHand); } }

        public void Draw(Ink ink, double[] pose, Trail trail, double time)
        {
            k = ink; v = pose; hang = trail; now = time; Mix(Math.Max(0, Math.Min(1, (2.3 - k.S) / .8))); k.LineColour = Tone(Line, 0x2A130D); k.Line = .7; k.Gain = 1 + .4 * small; yaw = this[J.headYaw]; pitch = this[J.headPitch]; side = Math.Sin(Math.Max(-90, Math.Min(90, yaw)) * Math.PI / 180) / .5; Skeleton();
            bool away = Math.Abs(yaw) > 110; double veil = this[J.veil]; if (this[J.clump] > .01) Clump(false); if (this[J.wax] > .002 && this[J.wane] < .98) { double r = 51 + 25 * this[J.wax], shine = this[J.wax] * Math.Pow(1 - this[J.wane], 1.5); V c = new V(-2, this[J.rootY] - .5 - r); k.Dab(c, r * 1.35, r * 1.35, 0, 0xFFE59A, .6 * shine, 0, false); } if (veil > .004) k.Lift(); if (veil > .996) { k.Lower(0); After(); return; } Halo(); Moon();
            if (away) { FarArm(); NearArm(); Neck(); Torso(true); Skirt(); k.Fill(HairDark, Root(head), 0, Ink.Oval(Root(head), RX * 1.05, RY * 1.08)); BackHair(true); Crown(true); Extras(); After(); return; }
            BackHair(false); if (this[J.frontFar] < .5) FarArm(); Neck(); Torso(false); Skirt(); Plate(); if (this[J.backNear] > .5) NearArm();
            Head(); if (this[J.frontFar] >= .5) FarArm(); if (this[J.backNear] <= .5) NearArm(); Extras(); After();
        }
        void After() { k.Lower(1 - this[J.veil]); if (this[J.clump] > .01) Clump(true); if (this[J.wax] > .002) FullMoon(); Edge(); }

        // ---- coming and going ----
        const int Stalks = 34; const double ClumpX = -20;
        /// <summary>A clump of ripe wheat that shoots up from the ground. Each stalk stands in front of her or behind her, depending on how far through she has come.</summary>
        void Clump(bool front)
        {
            double grow = this[J.clump], part = this[J.part], depth = this[J.depth]; var r = new Random(21); double me = this[J.rootX] + this[J.hipX];
            for (int i = 0; i < Stalks; i++)
            {
                double z = (i + .5) / Stalks, u = (i * 13 % Stalks + r.NextDouble()) / Stalks * 2 - 1, late = r.NextDouble(), tall = 112 + r.NextDouble() * 34 - Math.Abs(u) * 30 - z * 14, own = r.NextDouble() * 6.3; if (z > depth != front) continue;
                double g = Math.Max(0, Math.Min(1, grow * 1.5 - late * .5)); if (g < .02) continue; g = g * g * (3 - 2 * g); double x = ClumpX + u * 50; // the ones in her way lean aside
                double way = x < me ? -1 : 1, near = Math.Exp(-Math.Pow((x - me) / 34, 2)), lean = u * 9 + Math.Sin(now * 1.7 + own + x * .03) * 2.2 + (1 - g) * u * 14 + way * part * (12 + 30 * near) + Math.Sin(now * 13 + own) * part * 1.5, L = tall * g;
                V a = new V(x, 0), m = a + new V(0, -L * .5).Turn(lean * .35), b = m + new V(0, -L * .5).Turn(lean); var stem = Ink.Curve(false, 6, a, m, b); int dark = Tone(0x7F6A2C, 0x6E5418), lit = z > .5 ? Tone(0xD9B257, 0xF0BE48) : Tone(0xB9923F, 0xC8932E);
                k.Stroke(stem, 3.1, dark, 1, false, false, 0); k.Stroke(stem, 1.9, lit, 1, false, false, 0); V d = (b - m).Unit;
                if (i % 2 == 0) { V q = V.Mix(a, m, .55 + .3 * late); double s = i % 4 == 0 ? 1 : -1; k.Line = .4; var leaf = Ink.Curve(true, 5, q, q + new V(s * 7 * g, -13 * g), q + new V(s * 17 * g, -14 * g), q + new V(s * 24 * g, -4 * g), q + new V(s * 15 * g, -10.5 * g), q + new V(s * 6 * g, -8 * g)); k.Fill(LeafOlive.With(3, .8, .6), q, 0, leaf); k.Line = .7; }
                Wheat(b - d * 2, b + d * (30 * g), 1.75 * g, 5);
            }
            if (!front) return; for (int i = 0; i < 15; i++) { double u = i / 14.0 * 2 - 1, h = (13 + 9 * r.NextDouble()) * Math.Min(1, grow * 1.6), x = ClumpX + u * 54; V a = new V(x, 0), t = a + new V(u * 9 + Math.Sin(now * 1.4 + i) * 1.5, -h); k.Line = .4; k.Fill((i % 2 == 0 ? LeafOlive : LeafTeal).With(3, .8, .6), a, 0, Ink.Curve(true, 4, a + new V(-2.4, 0), V.Mix(a, t, .5) + new V(-1.8, 0), t, V.Mix(a, t, .5) + new V(1.8, 0), a + new V(2.4, 0))); } k.Line = .7;
        }
        /// <summary>The lit part of a moon: a rim on one side and the edge of the shadow on the other. from and to run 0 to 1 across the disc.</summary>
        static V[] Lit(V c, double r, double from, double to, double turn)
        {
            const int n = 48; var o = new V[n * 2]; double a = Math.Cos(Math.PI * from), b = Math.Cos(Math.PI * to); for (int i = 0; i < n; i++) { double q = Math.PI * i / (n - 1), x = Math.Cos(q) * r, y = Math.Sin(q) * r; o[i] = c + new V(x, y * a).Turn(turn); o[n * 2 - 1 - i] = c + new V(x, y * b).Turn(turn); } return o;
        }
        /// <summary>Light spreads up over her until the moon is full; then the shadow follows and wipes it away to a sliver, and to nothing.</summary>
        void FullMoon()
        {
            double wax = Math.Min(1, this[J.wax]), wane = Math.Max(0, Math.Min(1, this[J.wane])); if (wane > .985) return; double r = 51 + 25 * wax; V c = new V(-2, this[J.rootY] - .5 - r);
            var lit = Lit(c, r, wane, wax, 24); double was = k.Line; k.Line = .5; k.LineColour = Tone(0xB98439, 0xB98439); k.Fill(MoonWash.With(12, .55, .6), c, 0, lit);
            // the seas: a few wide soft greys that run into each other, and small bright craters
            foreach (var q in new[] { new[] { -27.0, -26, 25, 19 }, new[] { -8.0, -36, 20, 13 }, new[] { -33.0, 0, 18, 24 }, new[] { 17.0, -24, 19, 15 }, new[] { 30.0, -6, 15, 20 }, new[] { -14.0, 14, 22, 14 }, new[] { 8.0, 2, 13, 10 } }) k.Dab(c + new V(q[0], q[1]) * (r / 76), q[2] * r / 76, q[3] * r / 76, 20, Tone(0xC9B79A, 0xC4A980), .42);
            foreach (var q in new[] { new[] { 14.0, 46, 6 }, new[] { -30.0, 40, 4 }, new[] { 44.0, 26, 4.5 }, new[] { 2.0, -58, 3.5 } }) { V d = c + new V(q[0], q[1]) * (r / 76); k.Dab(d, q[2] * 2.4, q[2] * 2.4, 0, 0xFFFFFF, .6); k.Dab(d, q[2] * .8, q[2] * .8, 0, Tone(0xD6C6A4, 0xD0B98C), .5); }
            if (wane > .8) { double q = (wane - .8) / .185; Star(c + new V(0, -r).Turn(24), 9 * Math.Sin(Math.PI * Math.Min(1, q)), 1, .2); } // one last glint
            k.Line = was; k.LineColour = Tone(Line, 0x2A130D);
        }
        /// <summary>A thin pale edge, so dark hair still shows on a dark desktop.</summary>
        void Edge() { k.Gain = 1; if (small > 0) k.Rim(0xFFE9C8, .62 * small); }

        // ---- the frame ----
        V Root(V p) { return new V(p.X * this[J.rootSx], p.Y * this[J.rootSy]).Turn(this[J.rootTurn]) + new V(this[J.rootX], this[J.rootY]); }
        V[] R(V[] p) { var o = new V[p.Length]; for (int i = 0; i < p.Length; i++) o[i] = Root(p[i]); return o; }
        void Skeleton()
        {
            hip = new V(this[J.hipX], -this[J.hipY]); double len = 38 * this[J.tall], a = this[J.lean], b = this[J.bend]; spine = new V[7]; spine[0] = hip;
            for (int i = 1; i < 7; i++) { double t = (i - .5) / 6, d = a + b * (t * 2 - .7); spine[i] = spine[i - 1] - V.Down(-d, len / 6); }
            neck = spine[6]; double top = a + b * 1.3; head = neck - V.Down(-(top * .6 + this[J.headTurn] * .35), 25) + new V(this[J.headX], this[J.headY]);
        }
        static readonly double[] Wide = { 11.5, 9.6, 8.4, 9.4, 11.4, 12.2, 7.2 };
        V Side(double h) { double x = h * 6; int i = Math.Max(0, Math.Min(5, (int)x)); return (spine[i + 1] - spine[i]).Unit.Side; }
        V Mid(double h) { double x = Math.Max(0, Math.Min(1, h)) * 6; int i = Math.Min(5, (int)x); return V.Mix(spine[i], spine[i + 1], x - i); }
        /// <summary>A spot on the front of the bodice: u across from -1 to 1, h from hips to neck 0 to 1.</summary>
        V On(double u, double h) { double turn = Math.Asin(Math.Max(-1, Math.Min(1, u * .9))) + Math.Asin(Math.Max(-.9, Math.Min(.9, side * .5))) * .6; return Mid(h) + Side(h) * (Math.Sin(turn) * Ink.Lerp(Wide, h)); }
        V[] Patch(params double[] uh) { var p = new V[uh.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = Root(On(uh[i * 2], uh[i * 2 + 1])); return p; }
        double Lean() { V d = spine[6] - spine[0]; return Math.Atan2(d.X, -d.Y) * 180 / Math.PI; }

        // ---- gown ----
        void Torso(bool away)
        {
            var l = new List<V>(); var r = new List<V>(); double bust = away ? 0 : 1.6 * Math.Max(0, side);
            for (int i = 0; i <= 12; i++) { double h = i / 12.0 * .92; V m = Mid(h), s = Side(h); double w = Ink.Lerp(Wide, h); l.Add(m - s * w); r.Add(m + s * (w + bust * Math.Exp(-Math.Pow((h - .62) / .16, 2)))); }
            r.Reverse(); var o = R(l.Concat(r).ToArray()); double t = Lean(); k.Fill(Skin.With(7, .7, .55), Root(spine[4]), t, o);
            k.Dab(Root(neck + new V(1.5, 2)), 9, 8, 0, 0x4E261C, .4);
            if (away) { k.Flat(Patch(-1.2, -.05, 1.2, -.05, 1.2, .5, 0, .42, -1.2, .5), Gown.Base, 1); return; }
            double was = k.Line; k.Line = .4; // the bodice: soft shoulders, a heart-shaped neckline
            k.Fill(Gown.With(6, .7, .5), Root(spine[3]), t, Ink.Curve(true, 4, Patch(-1.12, -.06, -1.1, .3, -1.12, .55, -1.1, .74, -1, .86, -.78, .86, -.56, .77, -.22, .71, 0, .665, .22, .71, .56, .77, .78, .86, 1, .86, 1.12, .74, 1.14, .55, 1.1, .3, 1.12, -.06, 0, -.12))); k.Line = was;
            if (!Tiny) foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) k.Stroke(Ink.Curve(false, 5, Patch(s * (.7 + i * .12), .8 - i * .08, s * (.62 + i * .1), .56, s * (.5 + i * .14), .3)), .55, 0xA58C6C, .6, false, true, 1);
            // a fine necklace
            V nk = Root(neck), dn = Patch(0, .8)[0]; k.Stroke(Ink.Curve(false, 6, nk + new V(-4.6, .6), V.Mix(nk, dn, .62) + new V(-3.7, 0), dn, V.Mix(nk, dn, .62) + new V(3.9, 0), nk + new V(4.6, .6)), .65 + .45 * small, Tone(0xE9BE66, 0xFFD050), 1, false, false, 0); Star(dn + new V(0, 1.8), 2.3, 1, .34);
        }
        void Plate()
        {
            double t = Lean(), was = k.Line; var belt = Ink.Curve(false, 6, Patch(-1.1, .33, -.5, .24, 0, .2, .5, .24, 1.1, .33)); k.Stroke(belt, 3, GoldLine, .95, false, false, 0); k.Stroke(belt, 1.9, Tone(0xE6B65C, 0xFFC63E), 1, false, false, 0);
            // the gold breastplate comes down to a point, with curling filigree and a teal stone
            var plate = Ink.Curve(true, 4, Patch(-.62, .735, -.22, .675, 0, .635, .22, .675, .62, .735, .56, .55, .42, .4, .5, .27, .3, .1, 0, -.1, -.3, .1, -.5, .27, -.42, .4, -.56, .55)); k.Line = .45; k.Fill(Gold.With(5, .75, .7), Root(spine[2]), t, plate); k.Line = was;
            if (!Tiny) foreach (int s in new[] { -1, 1 })
            {   // two scrolls and a leaf on each side
                k.Stroke(Spiral(Patch(s * .3, .6)[0], 2.1, s), .5, GoldLine, .9, false, true, 0); k.Stroke(Spiral(Patch(s * .2, .27)[0], 1.7, -s), .5, GoldLine, .9, false, true, 0); k.Stroke(Ink.Curve(false, 5, Patch(s * .04, .02, s * .16, .12, s * .34, .22, s * .44, .3)), .45, GoldLine, .8, false, true, 1); k.Stroke(Ink.Curve(false, 5, Patch(s * .1, .4, s * .3, .44, s * .5, .56)), .45, GoldLine, .8, false, true, 1);
            }
            if (!Tiny) for (int i = 0; i < 3; i++) k.Dab(Patch(0, .33 - i * .11)[0], 1 - i * .15, 1 - i * .15, 0, 0xFFF9E6, 1, .6);
            V g = Patch(0, .5)[0]; k.Line = .4; k.Fill(Teal.With(2, .7, .9), g, 0, Ink.Oval(g, 1.9 + .7 * small, 2.5 + .7 * small)); k.Line = was; k.Dab(g + new V(-.6, -.9), .8, .8, 0, 0xFFFFFF, .9, .4);
        }
        void Neck() { V a = Mid(.88), b = head + new V(-1.5 * side, 8).Turn(Tilt() * .5); k.Fill(Skin.With(4, .8, .4), Root(neck), 0, Ink.Tube(new[] { Root(a), Root(V.Mix(a, b, .5)), Root(b) }, new[] { 6.4, 4.5, 4.9 })); k.Dab(Root(b + new V(.5, 1)), 9, 8, 0, 0x4E261C, .75); }

         
        void Skirt()
        {
            V n = new V(this[J.footNearX], -this[J.footNearY]), f = new V(this[J.footFarX], -this[J.footFarY]), an = V.Mix(n, f, .5); V d = an - hip; double L = 25.1, l = Math.Max(6, Math.Min(L * 2 - .2, d.Len)), a = Math.Acos(Math.Max(-1, Math.Min(1, l / 2 / L))) * 180 / Math.PI; V kn = hip + d.Unit.Turn(-a) * L; kn = kn + new V(this[J.knee], 0);
            Foot(f, this[J.footFarTurn], false); Foot(n, this[J.footNearTurn], true); double fl = this[J.flare], sway = hang.Cloth[0] * .16, sway2 = hang.Cloth[1] * .3; 
            V waist = Mid(.3), hem = an + (an - kn).Unit * -3.4; var path = Ink.Curve(false, 9, waist, hip + new V(0, 1), V.Mix(hip, kn, .55), kn, V.Mix(kn, hem, .55), hem); int m = path.Length; double folded = Math.Max(0, Math.Min(1, (a - 25) / 25));
            var left = new V[m]; var right = new V[m]; double[] rad = { 8.6, 11.4, 13.2, 14.4, 16.6, 21.5 };
            for (int i = 0; i < m; i++) { double u = i / (double)(m - 1); V t = (path[Math.Min(m - 1, i + 1)] - path[Math.Max(0, i - 1)]).Unit, s = t.Side; double w = Ink.Lerp(rad, u), tr = u * u * u; w = w + (fl - 1) * 7 * u; left[i] = path[i] + s * (w + tr * 4 * fl) + new V(-(sway + sway2 * tr) * tr * 6 - tr * 4 * Math.Max(0, side), 0); right[i] = path[i] - s * w + new V(-(sway + sway2 * tr) * tr * 3, 0); }
            Func<V, V> floor = p => new V(p.X, Math.Min(p.Y, -.6)); for (int i = 0; i < m; i++) { left[i] = floor(left[i]); right[i] = floor(right[i]); }
            V ha = left[m - 1], hb = right[m - 1], hd = hb - ha, hn = hd.Unit.Side; var hemLine = new V[25]; for (int i = 0; i < 25; i++) { double u = i / 24.0; hemLine[i] = floor(ha + hd * u + hn * (Math.Sin(Math.PI * u) * 3.2 + Math.Sin(u * 25 + now * .0) * .95 * fl)); }
            var o = left.Concat(hemLine).Concat(right.Reverse()).ToArray(); double turn = Math.Atan2(-hd.Y, hd.X) * 180 / Math.PI; k.Fill(Gown.With(11, .8, .5), Root(hip), Lean() * .4, R(o));
            // folds fall from the waist and open towards the hem
            for (int q = 0; q < 13; q++)
            {
                if (Tiny && q % 3 == 1) continue; double c = (q + .7) / 13, st = Math.Max(folded * .8, q % 3 == 0 ? .12 : q % 3 == 1 ? .32 : .5); var fold = new List<V>(); for (int i = (int)(st * m); i < m; i += 3) { double u = i / (double)(m - 1), cc = c + (Math.Sin(q * 2.3 + u * 3) * .025) * u; fold.Add(Root(V.Mix(left[i], right[i], cc))); }
                fold.Add(Root(hemLine[(int)Math.Round(c * 24)])); if (fold.Count < 3) continue; var fl2 = Ink.Curve(false, 3, fold.ToArray()); k.Stroke(Ofs(fl2, 1.3), 2.6, 0x9F8567, .2, false, true, 1); k.Stroke(fl2, (q % 3 == 0 ? 1 : .6) + .35 * small, Tone(0x8C7050, 0x7E5E38), .72 + .1 * small, false, true, 1); if (q % 2 == 0) k.Stroke(Ofs(fl2, -1.4), 1.5, 0xFFFFFF, .55, false, true, 1);
            }
            if (folded > .05) for (int q = 0; q < 6; q += Tiny ? 2 : 1) { double c = .04 + q * .085; int e = (int)(m * (.5 + q * .02)); k.Stroke(Ink.Curve(false, 6, Root(V.Mix(left[2], right[2], .35 + q * .1)), Root(V.Mix(left[m / 4], right[m / 4], .3 + c * .8)), Root(V.Mix(left[e], right[e], .15 + c))), .7, 0x8C7050, .6 * folded, false, true, 1); } // over the lap
            // the border: teal between gold lines, with moons and seeds
            Func<double, V[]> along = off => { var b = new V[25]; for (int i = 0; i < 25; i++) { double u = i / 24.0; V up = hn * -1; b[i] = Root(hemLine[i] + up * off); } return b; };
            var bandLow = along(1.8); var bandTop = along(7.4); k.Flat(bandLow.Concat(bandTop.Reverse()).ToArray(), Tone(0x4B8791, 0x1F8092), .92); k.Stroke(along(1.3), 1.5, Tone(0xDDA94E, 0xF0B030), 1, false, true, 0); k.Stroke(bandTop, 1.2 + .3 * small, Tone(0xDDA94E, 0xF0B030), 1, false, true, 0); if (!Tiny) k.Stroke(along(9.1), .5, 0xB98439, .9, false, true, 0);
            var mid = along(4.6); for (int i = 2; i < 24; i += Tiny ? 5 : 4) { if (Tiny) { k.Dab(mid[i], 1.9, 1.9, 0, 0xFFF3CF, 1, .7); continue; } k.Flat(Crescent(mid[i], 1.75, turn * -1 + 20), 0xFFF1CB, 1); k.Dab(mid[Math.Min(24, i + 2)], .8, .8, 0, 0xF3CD78, 1, .6); }
            // overskirt swags from the belt, edged in gold
            foreach (int s in new[] { -1, 1 }) { int e = (int)(m * .5); double c0 = .5 + s * .1, c1 = .5 + s * .47; var sw = Ink.Curve(false, 6, Root(V.Mix(left[3], right[3], c0)), Root(V.Mix(left[e / 2], right[e / 2], .5 + s * .24)), Root(V.Mix(left[e], right[e], c1))); k.Stroke(sw, 1.9, 0xA8742F, .9, false, true, 2); k.Stroke(sw, 1, 0xF0C76E, 1, false, true, 2); }
        }
        static V[] Ofs(V[] p, double x) { var o = new V[p.Length]; for (int i = 0; i < o.Length; i++) o[i] = p[i] + new V(x, 0); return o; }
        void Foot(V a, double turn, bool near)
        { a = a + new V(0, -2.6); Func<double, double, V> f = (x, y) => Root(a + new V(x, y).Turn(turn)); k.Fill((near ? Skin : SkinFar).With(3, .7, .5), Root(a), turn, Ink.Curve(true, 5, f(-3, -5), f(1.6, -5), f(5, -1.6), f(9.4, .2), f(9.8, 2), f(5, 2.5), f(-2.4, 2.4), f(-3.8, .6))); k.Stroke(new[] { f(7.6, .4), f(7.9, 1.8) }, .45, Line, .7, false, true, 0); k.Stroke(new[] { f(-2.6, -2.6), f(2.8, -2.8) }, .9, Tone(0xE9BE66, 0xFFD050), 1, false, true, 0); }

        // ---- arms, with long open sleeves ----
        V nearHand, farHand;
        void Arm(bool near)
        {
            V s, e, h; double ang; Limb(near, out s, out e, out h, out ang); double grip = this[near ? J.gripNear : J.gripFar], reach = this[near ? J.reachNear : J.reachFar]; var p = near ? Skin : SkinFar; var g = near ? Gown : GownFar;
            // the sleeve hangs from the upper arm, whatever the arm does
            double sw = hang.Cloth[1] * .35 + Math.Sin(now * 1.1 + (near ? 0 : 2)) * .5; V up = (e - s).Unit, elbow = V.Mix(e, h, .3); double drop = 25; int o = near ? -1 : 1; V tip = elbow + new V(sw + o * 5, drop), tip2 = V.Mix(s, e, .55) + new V(sw * .6 + o * 9, drop * 1.05); double lie = Math.Abs(up.Y); tip = tip + new V(o * 3 * lie, 0); tip2 = tip2 + new V(o * 6 * lie, 0);
            V c0 = s + up * 3.5, low = new V(0, 1); var cloth = Ink.Curve(true, 6, R(new[] { c0 + up.Side * 3.6, V.Mix(s, e, .55) - up.Side * -3.9, e + up.Side * 3.4, elbow + new V(o * .5, 1), V.Mix(elbow, tip, .55) + new V(o * 1.8, 0), tip, V.Mix(tip, tip2, .5) + new V(0, 1.6), tip2, V.Mix(tip2, s, .55) + new V(o * 2.2, 0), c0 - up.Side * 3.8 }));
            k.Fill(g.With(6, .8, .5), Root(s), 0, cloth); for (int i = 0; i < 4; i += Tiny ? 2 : 1) { double u = .2 + i * .2; k.Stroke(Ink.Curve(false, 5, Root(V.Mix(c0, e, u)), Root(V.Mix(V.Mix(c0, e, u), V.Mix(tip2, tip, u), .5) + new V(o * (1.2 - u), 0)), Root(V.Mix(tip2, tip, u))), i % 2 == 0 ? .75 : .5, 0x97795A, .6, false, true, 1); }
            var edge = Ink.Curve(false, 6, R(new[] { elbow + new V(o * .5, 1), V.Mix(elbow, tip, .55) + new V(o * 1.8, 0), tip, V.Mix(tip, tip2, .5) + new V(0, 1.6), tip2 })); k.Stroke(edge, 3.4, Tone(0x4B8791, 0x1F8092), .95, false, true, 0); k.Stroke(Ink.Curve(false, 6, R(new[] { elbow + new V(o * .5, 1), V.Mix(elbow, tip, .55) + new V(o * 1.8, 0), tip, V.Mix(tip, tip2, .5) + new V(0, 1.6), tip2 })), 1, Tone(0xE3B052, 0xFFC63E), 1, false, true, 0);
            var hand = new List<V[]> { R(Ink.Tube(Ink.Curve(false, 7, s, V.Mix(s, e, .9), V.Mix(e, h, .1), h), new[] { 3.7, 3.1, 2.7, 1.9 })), R(Ink.Oval(h + V.Down(ang, 2.1), 2.3, 3, -ang)) };
            for (int i = 0; i < 5; i++) // slender fingers, slightly fanned
            {
                bool thumb = i == 4; double fan = thumb ? (near ? 52 : -52) : (i - 1.5) * 11 * (1 - grip * .5), L = (thumb ? 4.4 : i == 0 || i == 3 ? 5.8 : 6.8) * (1 - grip * .35), curl = grip * (near ? 60 : 60) * (thumb ? -.3 : 1) * (near ? 1 : -1); V r = h + V.Down(ang + fan * (thumb ? .9 : 1.5), thumb ? 2 : 4), m = r + V.Down(ang + fan + curl * .4, L * .55), t = m + V.Down(ang + fan * .6 + curl, L * .5);
                hand.Add(R(Ink.Tube(Ink.Curve(false, 3, r, m, t), new[] { .95, .85, .7 })));
            }
            double was = k.Line; k.Line = .55; k.Fill(p.With(3.6, .75, .6), Root(h), -ang, hand.ToArray()); k.Line = was;
            // bracelets, and the little gathered cap over the shoulder
            V w = V.Mix(e, h, .84), wd = (h - e).Unit.Side; k.Stroke(new[] { Root(w - wd * 2.6), Root(w + wd * 2.6) }, 1.5, Tone(0xE6B65C, 0xFFC63E), 1, false, true, 0); w = V.Mix(e, h, .74); k.Stroke(new[] { Root(w - wd * 2.8), Root(w + wd * 2.8) }, .7, Tone(0xE6B65C, 0xFFC63E), 1, false, true, 0);
            V cap = s + up * 2; k.Line = .5; k.Fill(g.With(4, .7, .5), Root(cap), 0, Ink.Curve(true, 4, R(new[] { cap - up * 4 - up.Side * 2.4, cap - up * 4.4 + up.Side * 1.6, cap + up.Side * 4.7 + up * 1, cap + up * 5 + up.Side * 3.6, cap + up * 5.6 - up.Side * 3.4, cap - up.Side * 4.6 + up * 1 }))); k.Line = was; k.Stroke(Ink.Curve(false, 4, R(new[] { cap + up * 4.6 + up.Side * 3.8, cap + up * 5.4, cap + up * 5 - up.Side * 3.6 })), 1.2, Tone(0xE3B052, 0xFFC63E), 1, false, false, 0);
            V at = h + V.Down(ang, 6); if (near) nearHand = at; else farHand = at;
        }
        void Limb(bool near, out V s, out V e, out V h, out double ang)
        { double a = this[near ? J.armNear : J.armFar], b = this[near ? J.elbowNear : J.elbowFar], len = this[near ? J.reachNear : J.reachFar]; s = On(near ? -.96 : .86, .8); e = s + V.Down(a, 18 * len); h = e + V.Down(a + b, 16.5 * len); ang = a + b + this[near ? J.handNear : J.handFar]; }
        void NearArm() { Hold(true, false); Arm(true); Hold(true, true); }
        void FarArm() { Hold(false, false); Arm(false); Hold(false, true); }
        void Hold(bool near, bool over)
        {
            V s, e, h; double ang; Limb(near, out s, out e, out h, out ang); V p = Root(h + V.Down(ang, 4.5)); Func<double, double, double, V> f = (x, y, t) => p + new V(x, y).Turn(t);
            if (near && !over && this[J.wheat] > .03) { double q = this[J.wheat], t = 180 - ang - 90 + 60; for (int i = 0; i < 3; i++) { double tt = t + (i - 1) * 15; V a = f(0, 10 * q, t), m = f(0, -10 * q, tt), b = f(0, -22 * q, tt); k.Stroke(Ink.Curve(false, 4, a, p, m, b), 1.5, 0x8E5F28, 1, false, false, 0); k.Stroke(Ink.Curve(false, 4, a, p, m, b), .7, 0xE3B75E, 1, false, false, 0); Wheat(b, f(0, -(40 - Math.Abs(i - 1) * 4) * q, tt), .85 * q, 6); } }
            if (!near && over && this[J.star] > .03) { double q = this[J.star]; V c = p + new V(2, -8 * q); Glow(c, 17 * q); Star(c, 7.5 * q, 1, .27); }
            if (!near && !over && this[J.scroll] > .03)
            {
                double q = this[J.scroll]; Func<double, double, V> g = (x, y) => p + new V(x * q, y * q).Turn(-8); k.Fill(Paper.With(5, .6, .5), p, -8, Ink.Curve(true, 3, g(-11, -15), g(0, -14.4), g(11, -15), g(11.4, 0), g(11, 14), g(0, 14.6), g(-11, 14), g(-11.4, 0)));
                for (int i = 0; i < 4; i++) { double y = -9.4 + i * 5.6; k.Stroke(new[] { g(-3.6, y), g(i % 2 == 0 ? 7.6 : 5, y) }, .9, 0x9B7B55, .8, false, false, 1); double d = i < 3 ? 1 : this[J.tick]; Star(g(-7, y), 2.1, .25 + .75 * d, .36); }
                foreach (int z in new[] { -1, 1 }) { k.Fill(Paper.With(3, .9, .6), p, 0, Ink.Tube(new[] { g(-12.6, z * 15), g(12.6, z * 15) }, new[] { 2.3, 2.3 })); foreach (int w in new[] { -1, 1 }) k.Fill(Gold.With(2, .7, .7), p, 0, Ink.Oval(g(w * 14, z * 15), 1.7 * q, 1.7 * q)); }
            }
            if (near && over && this[J.quill] > .03) { double q = this[J.quill]; double t = 28; V a = f(3 * q, 5 * q, 0), b = f(3 + 13 * q, -15 * q, t - 28); V d = (b - a).Unit, n = d.Side; k.Fill(Cream.With(4, .7, .5), a, 0, Ink.Curve(true, 5, a + d * 7, V.Mix(a, b, .5) - n * 2.8, b - n * 2, b + d * 3, b + n * 1.5, V.Mix(a, b, .55) + n * 2)); k.Stroke(new[] { a, V.Mix(a, b, .95) }, .8, GoldLine, 1, false, false, 0); }
        }

        // ---- ornaments ----
        void Star(V c, double r, double alpha, double thin) { var p = new V[16]; for (int i = 0; i < 16; i++) { double q = i % 4 == 0 ? 1 : i % 4 == 2 ? .5 : thin; p[i] = c + V.Down(i * 22.5, r * q * (i % 8 == 0 ? 1.18 : 1)); } double was = k.Line; k.Line = Math.Min(.5, r * .1); if (alpha > .9 && r > 3) k.Fill(StarWash.With(r * .5, .5, .6), c, 0, p); else { k.Flat(p, 0xC98F3A, alpha, false); } k.Line = was; }
        void Glow(V c, double r) { double b = 1 + .08 * Math.Sin(now * 2.6); k.Dab(c, r * b, r * b, 0, 0xFFE59A, .5, 0, false); k.Dab(c, r * .55 * b, r * .55 * b, 0, 0xFFF7D8, .75, 0, false); }
        static V[] Crescent(V c, double r, double turn) { var o = new List<V>(); int n = r > 8 ? 60 : 14; for (int i = 0; i <= n; i++) o.Add(c + V.Down(-150 + i * 300.0 / n, r).Turn(turn)); V e0 = o[n], e1 = o[0]; V m = c + V.Down(180, r * .32).Turn(turn); double rr = (e0 - m).Len; double a0 = Math.Atan2((e0 - m).X, (e0 - m).Y) * 180 / Math.PI, a1 = Math.Atan2((e1 - m).X, (e1 - m).Y) * 180 / Math.PI; while (a1 > a0) a1 -= 360; for (int i = 1; i < n; i++) o.Add(m + V.Down(a0 + (a1 - a0) * i / n, rr)); return o.ToArray(); }
        void Wheat(V a, V b, double size, int pairs)
        {
            V d = (b - a).Unit, s = d.Side; double L = (b - a).Len, t = Math.Atan2(d.X, -d.Y) * 180 / Math.PI, was = k.Line, gain = k.Gain; k.Line = .45 - .2 * small; k.Gain = 1; k.LineColour = Tone(Line, 0x7A4512);
            for (int i = 0; i < 9; i += Tiny ? 2 : 1) { double u = (i - 4) / 4.0; V p = V.Mix(a, b, .35 + .16 * (i % 3)); k.Stroke(Ink.Curve(false, 4, p, b + d * (2 * size) + s * (u * 3.4 * size), b + d * ((13 - Math.Abs(u) * 4) * size) + s * (u * 6.4 * size)), .6 + .3 * small, Tone(0xB98439, 0xC98A28), .9, false, false, 2); }
            for (int i = 0; i < pairs; i++) { double u = i / (double)pairs, w = Math.Sin(Math.PI * (.25 + u * .62)); V c = a + d * (L * (u * .92 + .06)); foreach (int q in new[] { -1, 1 }) { V g = c + s * (q * 1.9 * w * size); k.Fill(Gold.With(2, .8 - .45 * small, .8), g, t, Grain(g, 1.55 * size * (.6 + .4 * w), 3.3 * size * (.7 + .3 * w), t + q * 22)); } }
            k.Fill(Gold.With(2, .8 - .45 * small, .8), b, t, Grain(b, 1.4 * size, 3.2 * size, t)); k.Line = was; k.Gain = gain; k.LineColour = Tone(Line, 0x2A130D);
        }
        static V[] Grain(V c, double rx, double ry, double turn) { Func<double, double, V> f = (x, y) => c + new V(x * rx, y * ry).Turn(turn); return Ink.Curve(true, 4, f(0, -1.25), f(.85, -.25), f(.75, .65), f(0, 1), f(-.75, .65), f(-.85, -.25)); }

        // ---- hair ----
        /// <summary>One long lock: a ribbon that leaves the head, falls, and rolls in waves that travel to the tip and end in a curl.</summary>
        V[] Lock(V p, double dir, double fall, double len, double wave, double phase, double curl)
        {
            const int n = 22; var q = new V[n]; q[0] = p; double way = this[J.behind];
            for (int i = 1; i < n; i++) { double u = i / (double)(n - 1), a = dir + (fall - dir) * Math.Min(1, u * 2.1) + Ink.Lerp(hang.Hair, u) + this[J.hair] + Math.Sin(u * 14.5 + phase - now * 1.1) * wave * Math.Min(1, .25 + u * 1.3) + curl * Math.Pow(Math.Max(0, u - .62) / .38, 1.5) + this[J.lift] * -40 * u; V st = V.Down(a, len / (n - 1) * (1.15 - .3 * u)); q[i] = q[i - 1] + new V(st.X * way, st.Y); if (q[i].Y > -1.5) q[i] = new V(q[i].X - (q[i].Y + 1.5) * way, -1.5); }
            return Ink.Curve(false, 3, q);
        }
        static readonly double[] LockWide = { 2.4, 3.9, 4.4, 4.0, 3.2, 2.2, 1.2, .2 };
        void BackHair(bool away)
        {
            // rooted round the back of the skull, longest in the middle; the flow leads away from the way she faces
            var r = new Random(11); int n = 30; var locks = new List<V[]>(); var wash = new List<Wash>(); double t = Tilt();
            for (int i = 0; i < n; i++)
            {
                double u = (i + .5) / n, j = r.NextDouble(); V p; double dir, fall, len;
                if (away) { p = Root(head + new V((u - .5) * 36, -8 - 13 * Math.Sin(Math.PI * u)).Turn(t)); dir = (u - .5) * 60; fall = (u - .5) * 30; len = 64 + 28 * Math.Sin(Math.PI * u) + j * 8; }
                else { double a = 200 - u * 185; double x = Math.Cos(a * Math.PI / 180) * RX * .8, y = -Math.Sin(a * Math.PI / 180) * RY * .45 + 4; p = Root(head + new V(x * (this[J.behind] < 0 ? -1 : 1), y + (u > .5 ? 5 : 0)).Turn(t)); dir = -66 + u * 72; fall = -38 + u * 38; len = 92 - u * 30 + (j - .5) * 22; }
                locks.Add(Lock(p, dir, fall, len, 30 + j * 16, i * .42 + j * 1.3, (i % 3 == 0 ? -150 : 120) * (.6 + j * .5) * (away && u > .5 ? -1 : 1))); wash.Add(Wash.Mix(HairDark, HairWarm, i % 3 == 0 ? .85 + .15 * small : i % 3 == 1 ? .05 : .4 - .3 * small));
            }
            double was = k.Line; k.Line = .38; double gain = k.Gain; k.Gain = 1; k.LineColour = 0x1A0C0A; var under = new List<V[]>(); foreach (var l in locks) { var c = l.Take(l.Length * 3 / 5).ToArray(); under.Add(Ink.Tube(c, new[] { 5, 7, 6.6, 5.4, 2.5 })); }
            var tubes = locks.Select(l => Ink.Tube(l, LockWide)).ToArray(); k.Fill(HairDark.With(14, .8, .3), Root(head), t, under.Concat(tubes).ToArray()); k.Line = .22;
            foreach (int i in Enumerable.Range(0, n).OrderBy(q => (q * 7) % 5)) Strand(locks[i], tubes[i], wash[i], i % 3 == 0);
            for (int i = 0; i < n; i += Tiny ? 6 : 2) { var l = locks[i]; k.Stroke(Shift(l.Skip(4 + i % 5).ToArray(), new V(3.6 + i % 3, -1.5)), .7, i % 4 == 0 ? 0x5E372A : 0x2A1512, .85, false, false, 1); } // flyaway strands
            k.Line = was; k.Gain = gain; k.LineColour = Tone(Line, 0x2A130D);
        }
        static V[] Shift(V[] p, V d) { var o = new V[p.Length]; for (int i = 0; i < o.Length; i++) o[i] = p[i] + d * Math.Min(1, i / 12.0); return o; }
        void Strand(V[] l, V[] tube, Wash w, bool bright)
        {
            k.Fill(w.With(3.4, .75, .85), l[0], 0, tube); int m = l.Length; // fine lines follow the wave
            if (Tiny && !bright) return; // small: a few bright streaks read better than many thin lines
            foreach (double q in k.S > 1.7 ? new[] { -.6, -.2, .25, .6 } : new[] { -.2 }) { var s = new List<V>(); for (int i = 3; i < m - 6; i += 3) { V d = (l[i + 1] - l[i - 1]).Unit.Side; s.Add(l[i] + d * (Ink.Lerp(LockWide, i / (double)(m - 1)) * q)); } k.Stroke(Ink.Curve(false, 2, s.ToArray()), .42 + 1.1 * small, q == -.2 ? Tone(0xB0714E, 0xC87246) : 0x170A08, q == -.2 ? .6 + .1 * small : .5, false, true, 1); }
        }

        // ---- head: a ball seen from any side, so turning it is real turning ----
        const double RX = 23.5, RY = 23.5;
        V Face(double lon, double lat, double rad, out double z)
        {
            double a = lon * Math.PI / 180, b = lat * Math.PI / 180, p = pitch * Math.PI / 180, y = yaw * Math.PI / 180, X = Math.Cos(b) * Math.Sin(a), Y = Math.Sin(b), Z = Math.Cos(b) * Math.Cos(a);
            double Y2 = Y * Math.Cos(p) + Z * Math.Sin(p), Z2 = Z * Math.Cos(p) - Y * Math.Sin(p), X3 = X * Math.Cos(y) + Z2 * Math.Sin(y); z = Z2 * Math.Cos(y) - X * Math.Sin(y);
            return Root(head + new V(X3 * RX * rad, -Y2 * RY * rad).Turn(Tilt()));
        }
        V Face(double lon, double lat, double rad) { double z; return Face(lon, lat, rad, out z); }
        double Tilt() { return this[J.headTurn] + this[J.lean] * .3 + this[J.bend] * .2; }
        V Local(V p) { return (p - Root(head)).Turn(-Tilt() - this[J.rootTurn]); }
        V[] Skull()
        {
            var bumps = new List<double[]> { new[] { 0, -1.5, RX * .97, RY * .9 } }; Action<double, double, double, double, double> add = (lon, lat, rad, w, h) => { V c = Local(Face(lon, lat, rad)); bumps.Add(new[] { c.X, c.Y, w, h }); };
            add(-42, -22, .44, 14.6, 13.6); add(42, -22, .44, 14.6, 13.6); add(0, -44, .6, 12.4, 10.4); add(0, -58, .92, 5, 4.2); add(0, -13, 1.0, 2, 2.3); add(0, -30, .93, 4, 3.4);
            var o = new V[80]; for (int i = 0; i < 80; i++)
            {
                double a = i * Math.PI / 40, dx = Math.Cos(a), dy = Math.Sin(a), sum = 0; const double q = 13;
                foreach (var b in bumps) { double A = dx * dx / (b[2] * b[2]) + dy * dy / (b[3] * b[3]), B = -2 * (dx * b[0] / (b[2] * b[2]) + dy * b[1] / (b[3] * b[3])), C = b[0] * b[0] / (b[2] * b[2]) + b[1] * b[1] / (b[3] * b[3]) - 1, D = B * B - 4 * A * C; if (D < 0) continue; double r = (-B + Math.Sqrt(D)) / (2 * A); if (r > 0) sum += Math.Pow(r / 20, q); }
                o[i] = Root(head) + (new V(dx, dy) * (Math.Pow(sum, 1 / q) * 20 * .98)).Turn(Tilt() + this[J.rootTurn]);
            }
            return o;
        }
        void Head()
        {
            double z, t = Tilt(); k.Fill(HairDark, Root(head), t, Ink.Oval(Root(head) + new V(0, -2).Turn(t), RX * 1.02, RY * .98, t, 40)); k.Fill(Skin.With(9, .62, .6), Root(head), t, Skull());
            foreach (int s in new[] { -1, 1 }) { V c = Face(s * 36, -22, .97, out z); if (z > 0) k.Dab(c, 6.5 * Math.Max(.45, z), 4.6, t, 0xD9614A, .22 + .4 * this[J.blush]); }
            k.Dab(Face(0, 6, 1), 3, 9, t, Tone(0xE3AC80, 0xF6C898), .5); k.Dab(Face(-2, -13, 1.05), 2.2, 1.8, t, Tone(0xF0C096, 0xFFDDB4), .7); k.Dab(Face(0, -54, 1), 4, 2.4, t, 0xCB8D64, .4); // light down the nose and on the chin
            Eye(1); Eye(-1); Nose(); Mouth(); Brows();
            V gem = Face(0, 27, 1.02, out z); Cap(); Crown(false); if (z > .1) { Star(gem, 2.7, 1, .4); }
        }
        void Nose()
        {
            double t = Tilt(), z; V tip = Face(2, -15.5, 1.1, out z), wing = Face(-8, -19.5, 1.04), wing2 = Face(9, -19.5, 1.04); k.Dab(Face(1, -20.5, 1.04), 3.2, 1.6, t, 0x5E2F24, .5); k.Stroke(Ink.Curve(false, 4, wing + new V(-.3, -1), wing, Face(-3.5, -20, 1.07)), .6, 0x4E241B, .8, false, false, 1); if (side < 1.2) k.Stroke(Ink.Curve(false, 4, wing2 + new V(.2, -.9), wing2, Face(4.5, -20, 1.07)), .5, 0x4E241B, .6, false, false, 1);
            if (side > .5) k.Stroke(Ink.Curve(false, 5, Face(9, 7, .99), Face(6, -3, 1.05), Face(4, -13, 1.11)), .5, 0x6B3A2C, .45, false, false, 1);
        }
        void Mouth()
        {
            double s = this[J.smile], op = Math.Max(0, this[J.open]), t = Tilt(), w = 12.5 + s * 4 - op * 2 + 2 * small, up = s * 4.2, y = -33; V l = Face(-w, y + up, 1.0), r = Face(w, y + up, 1.0), m = Face(0, y - .3, 1.05), m2 = Face(0, y - op * 17, 1.03);
            V bowL = Face(-4, y + 4.6, 1.05), bowR = Face(4, y + 4.6, 1.05), dip = Face(0, y + 3.5, 1.06), low = Face(0, y - 6.8 - op * 18, 1.04), lowL = Face(-6.5, y - 5.2 - op * 14, 1.02), lowR = Face(6.5, y - 5.2 - op * 14, 1.02); double was = k.Line;
            if (op > .04) { k.Flat(Ink.Curve(true, 5, l, V.Mix(l, m, .55), m, V.Mix(r, m, .55), r, Face(w * .6, y - 3 - op * 12, 1.01), m2 + new V(0, .5), Face(-w * .6, y - 3 - op * 12, 1.01)), 0x571C1E, 1, false); k.Flat(Ink.Curve(true, 4, V.Mix(l, m, .35), m, V.Mix(r, m, .35), Face(0, y - 3, 1.04)), 0xFFF6EA, .95, false); }
            k.Flat(Ink.Curve(true, 4, l, bowL, dip, bowR, r, V.Mix(m, r, .5), m, V.Mix(m, l, .5)), Tone(0x9E3F3C, 0x9C2A2A), .95, false);
            if (op > .04) k.Flat(Ink.Curve(true, 4, l, Face(-w * .6, y - 2 - op * 12, 1.01), m2, Face(w * .6, y - 2 - op * 12, 1.01), r, lowR, low, lowL), Tone(0xC05B51, 0xD4483F), .97, false); else k.Flat(Ink.Curve(true, 4, l, V.Mix(m, l, .5), m, V.Mix(m, r, .5), r, lowR, low, lowL), Tone(0xC05B51, 0xD4483F), .95, false);
            k.Dab(V.Mix(m2, low, .55) + new V(-.6, 0), 2.4, 1, t, 0xF2A493, .75, 0, false); if (op <= .04) k.Stroke(Ink.Curve(false, 5, l + new V(-.5, -.5 * s), V.Mix(l, m, .5) + new V(0, .5 * s), m, V.Mix(r, m, .5) + new V(0, .5 * s), r + new V(.4, -.5 * s)), .75 + .35 * small, 0x4A1916, .95, false, false, 1); k.Line = was;
        }

        const double EyeLon = 28.5, EyeLat = -5;
        void Eye(int s)
        {
            double z; V c = Face(s * EyeLon, EyeLat, .97, out z); double fore = Math.Max(0, Math.Min(1, (z - .1) / .66)); if (fore <= .05) return; fore = .3 + .7 * fore; double t = Tilt() + this[J.rootTurn] + s * -3, big = 1 + this[J.wide] * .12 + .11 * small, rx = 7.5 * fore * big, ry = 7.3 * big * (1 - Math.Abs(pitch) * .003);
            double hap = Math.Max(0, Math.Min(1, this[J.happy])), lid = Math.Max(0, Math.Min(1, Math.Max(this[J.lid], hap))), low = Math.Max(hap, lid > .8 ? (lid - .8) * 5 : 0); const int n = 19; var top = new V[n]; var bot = new V[n]; var crease = new V[n];
            for (int i = 0; i < n; i++)
            {   // almond: the outer corner sits a little higher
                double h = -1 + 2.0 * i / (n - 1), e = Math.Pow(Math.Max(0, 1 - h * h), .62), cant = -s * h * .16 * Math.Max(-.6, 1 - lid * 2.4), shut = .52 - 1.0 * hap + (.36 - 1.05 * hap) * (e - .6), yu = -e * .98 + (shut + e * .98) * lid, yl = e * .8 + (shut - e * .8) * low; yu = Math.Min(yu, yl);
                Func<double, V> f = y => c + new V(h * rx, (y + cant) * ry).Turn(t); top[i] = f(yu); bot[i] = f(yl); crease[i] = f(Math.Min(yu, -e * .98 + lid * .55) - .36);
            }
            k.Dab(c + new V(0, -ry * .45), rx * 1.5, ry * 1.1, t, 0x5E2E25, .5 - .28 * small, .1, false); // a little shadow on the lids
            if (lid < .96)
            {
                var white = top.Concat(bot.Reverse()).ToArray(); double was = k.Line; k.Line = .1; k.Fill(new Wash(0xFFF6EA, 0xCFAE9C, 0xFFFFFF).With(4, .4, 0), c, t, white); k.Line = was;
                V g = c + new V(this[J.gazeX] * 2 * fore + side * .5 * fore, this[J.gazeY] * 2.2 + .5 + 2.4 * Math.Max(0, lid - .2)).Turn(t); double ix = 5.4 * fore * big, iy = 6.2 * big; k.Flat(Ink.Oval(g, ix, iy, t), 0x2E1710, 1); k.Dab(g + new V(0, iy * .4).Turn(t), ix * .95, iy * .75, t, Tone(0xA9672C, 0xC97A1E), .95, .1); k.Dab(g + new V(0, iy * .62).Turn(t), ix * .6, iy * .36, t, Tone(0xEDB45A, 0xFFC85A), .85 + .1 * small); k.Flat(Ink.Oval(g, ix * .5, iy * .52, t), 0x120807, 1); k.Dab(g + new V(0, -iy * .8).Turn(t), ix * 1.2, iy * .7, t, 0x120807, .75);
                k.Flat(Ink.Oval(g + new V(-.3 * ix, -.34 * iy).Turn(t), 1.8 * fore + .15, 2, t), 0xFFFFFF, 1); k.Flat(Ink.Oval(g + new V(.36 * ix, .36 * iy).Turn(t), .7 * fore + .1, .75, t), 0xFFFFFF, .9); if (low < .9) k.Stroke(bot, .6, 0x4A2119, .75 * (1 - low), false, false, 1);
            }
            k.Stroke(top, 1.55 + .5 * small, Lash, 1, false, false, 1); if (lid < .7 && !Tiny) k.Stroke(crease, .55, 0x4A2119, .75 * (1 - lid), false, false, 1);
            // the lash line lifts into a wing
            for (int q = 0; q < 4; q += Tiny ? 2 : 1) { int at = s < 0 ? q * 2 : n - 1 - q * 2; V d = new V(s * (2.9 - q * .55) * fore, -(1.1 + q * .55) * (1 - 1.7 * Math.Max(0, lid - hap))).Turn(t); k.Stroke(Ink.Curve(false, 3, top[at], top[at] + d * .6 + new V(0, .25), top[at] + d), .85 + .3 * small, Lash, .95, false, false, 2); }
        }
        void Brows()
        { foreach (int s in new[] { -1, 1 }) { double y = 20.5 + this[J.brow] * 6 + Math.Min(1, Math.Max(this[J.lid], 0)) * 2.4, w = this[J.worry] * 6 + 1.6 * Math.Max(0, this[J.lid]), z; V m = Face(s * EyeLon, y, 1.0, out z); if (z < .05) continue; k.Stroke(Ink.Curve(false, 5, Face(s * (EyeLon - 14), y - .6 + w, 1.02), Face(s * (EyeLon), y + 2.6, 1.01), Face(s * (EyeLon + 15), y - 3.4 - w, 1.0)), 1.35 + .55 * small, 0x2E1712, .9, false, false, 2); } }

        double PartAt { get { return Flipped ? -10 : 10; } }
        double Hairline(double lon) { double d = lon - PartAt, a = Math.Abs(d); return 50 - 26 * (1 - Math.Exp(-a / 20)) - Math.Pow(Math.Max(0, a - 26) / 10, 1.55) * 8.5; }
        void Cap()
        {
            var face = new List<V>(); for (double lon = -150; lon <= 140; lon += 2.5) { double z; V p = Face(lon, Math.Max(-62, Hairline(lon)), 1.04, out z); if (z > -.02) face.Add(p); } if (face.Count < 3) return;
            V c = Root(head); double turn = Tilt() + this[J.rootTurn], t0 = Angle(face[0] - c), t1 = Angle(face[face.Count - 1] - c); if (t1 < t0) t1 += 360; double sweep = t1 - t0; var back = new List<V>();
            for (int i = 0; i <= 40; i++) { double u = i / 40.0, ra = (t0 + sweep * u - turn) * Math.PI / 180, puff = 1.02 + .13 * Math.Pow(Math.Sin(Math.PI * u), .6) + .014 * Math.Sin(u * 27); back.Add(c + new V(Math.Cos(ra) * RX * puff, Math.Sin(ra) * RY * puff).Turn(turn)); }
            foreach (var f in face.Where((q, i) => i % 3 == 0)) k.Dab(f + new V(.4, 1.6), 3.6, 3, 0, 0x4A2018, .35);
            face.Reverse(); double was = k.Line; k.Line = .6; k.Fill(HairDark.With(7, .6, .9), c, Tilt(), back.Concat(face).ToArray()); k.Line = was;
            for (int i = 0; i < 38; i++)
            {
                bool far = i >= 24; double u = far ? (i - 24) / 13.0 : i / 23.0, end = far ? 125 : -158, lon0 = PartAt + (far ? 1.5 : -1.5); var l = new List<V>();
                for (int q = 0; q <= 16; q++) { double w = q / 16.0, lon = lon0 + (end - lon0) * w, edge = Hairline(lon), top = 92 - 10 * w, lat = top + (edge - top) * (.05 + .93 * (1 - u)) * Math.Min(1, .75 + w * .5) + Math.Sin(w * 9 + i) * 1.6, z; if (q == 0) lat = 50 + 38 * u; lat = Math.Max(-60, lat); V p = Face(lon, lat, 1.05 + .06 * u, out z); if (z < -.1) { if (l.Count > 2) break; continue; } l.Add(p); }
                if (l.Count > 3) { int kind = i % 5; if (Tiny && kind != 2) continue; bool lit = kind == 2 || kind == 4; k.Stroke(Ink.Curve(false, 3, l.ToArray()), kind == 0 ? .9 : lit ? 1 + .5 * small : .55, lit ? Tone(0x9E6446, 0xB8603A) : 0x170A08, lit ? .6 : .6, false, true, 1); }
            }
            // soft curls beside the face
            double zz; V a = Face(-62, -14, 1.03, out zz); k.LineColour = 0x1E0F0C; was = k.Line; k.Line = .45; if (zz > -.4) { foreach (int i in new[] { 0, 1 }) { V p = a + new V(-2 + i * 3.2, i * -5); var q = Lock(p, 4, -6 + i * 7, 36 + i * 9, 44, i * 2.1 + 1, 150 - i * 290); var tube = Ink.Tube(q, new[] { 1.4, 2.3, 2.4, 1.9, 1.3, .2 }); k.Fill(Wash.Mix(HairDark, HairWarm, .3 + i * .4).With(3, .7, .8), p, 0, tube); k.Stroke(q, .45, 0xB0714E, .6, false, true, 1); } }
            
            k.LineColour = Tone(Line, 0x2A130D); k.Line = was; V ear = Face(-70, -30, 1.02, out zz); if (zz > -.35) { k.Stroke(new[] { ear + new V(.6, -3), ear }, .6, Tone(0xE6B65C, 0xFFC63E), 1, false, false, 0); k.Fill(Gold.With(1.5, .7, .8), ear, 0, Crescent(ear + new V(0, 2.4), 2.5, 0)); }
        }
        static V[] Spiral(V c, double r, int way) { var p = new V[16]; for (int i = 0; i < 16; i++) { double u = i / 15.0; p[i] = c + V.Down(way * u * 560, r * (1 - u * .85)); } return p; }
        static double Angle(V d) { return Math.Atan2(d.Y, d.X) * 180 / Math.PI; }

        /// <summary>Wheat fanned out behind, then leaves, then blooms: always on her own right side.</summary>
        void Crown(bool away)
        {
            double z = 1; V b = away ? Root(head + new V(-12, -14)) : Face(Flipped ? 52 : -52, 33, 1.06, out z); double t = Tilt(), way = away ? 1 : this[J.behind] * (Flipped ? -1 : 1) < 0 ? -1 : 1; double lag = hang.Hair[1] * .12; if (Flipped && !away) way = -way * -1;
            double[] fan = { -96, -76, -57, -38 }; for (int i = 0; i < 4; i++) { double a = fan[i] + t + lag; V d = new V(0, -1).Turn(a * (Flipped ? -1 : 1)); V s = b + d * 6, e = b + d * (15 + (i % 2) * 2); k.Stroke(new[] { b, e }, 1.5, GoldLine, 1, false, false, 0); k.Stroke(new[] { b, e }, .7, Tone(0xE8BF68, 0xFFD050), 1, false, false, 0); Wheat(e, e + d * (17 - i % 2 * 2), .82, 6); }
            Func<double, double, V> f = (x, y) => b + new V(x * (Flipped ? -1 : 1), y).Turn(t); double was = k.Line; k.Line = .5;
            foreach (var q in new[] { new[] { -7.5, 5, -105, 0 }, new[] { -4.5, 9.5, -140, 1 }, new[] { 4.0, -9.5, 18, 1 }, new[] { 10.5, -7.5, 62, 0 }, new[] { 14, -3.5, 88, 1 }, new[] { -8.5, -3, -66, 1 }, new[] { 6.5, 4.5, 118, 0 } }) { V c = f(q[0], q[1]); double a = t + q[2] * (Flipped ? -1 : 1); k.Fill((q[3] > .5 ? LeafOlive : LeafTeal).With(3, .85, .7), c, a, Grain(c, 2.2, 4.6, a)); V d = new V(0, -1).Turn(a); k.Stroke(new[] { c - d * 3.6, c + d * 3.8 }, .45, 0x3F5C4C, .8, false, true, 1); }
            Bloom(f(-2.2, 3.6), 5, 5, Coral, t); Bloom(f(3.2, -3), 5.4, 5, Coral, t + 20); Bloom(f(-4.6, -3.6), 3.6, 5, Cream, t); Bloom(f(8.6, 1), 3.5, 5, Cream, t + 30); Bloom(f(9.8, -5), 2.8, 5, Cream, t + 10); Bloom(f(3, 7), 2.7, 5, Cream, t); k.Line = was;
        }
        void Bloom(V c, double r, int n, Wash w, double t)
        { for (int i = 0; i < n; i++) { double a = t + i * 360.0 / n; V d = new V(0, -1).Turn(a), s = d.Side; k.Fill(w.With(r * .5, .75, .7), c, a, Ink.Curve(true, 4, c - d * .3, c + d * (r * .45) - s * (r * .42), c + d * (r * .95) - s * (r * .3), c + d * (r * .86), c + d * (r * .95) + s * (r * .3), c + d * (r * .45) + s * (r * .42))); } k.Fill(Gold.With(1.5, .7, .7), c, 0, Ink.Oval(c, r * .24, r * .24)); }

        // ---- the moon she sits in, the halo, and small magic ----
        void Moon()
        {
            double s = this[J.moon]; if (s < .03) return; V c = new V(-2, -51.5 * s); double r = 51 * s; Glow(Root(c), r * 1.35); var o = R(Crescent(c, r, 62)); k.Fill(MoonWash.With(9, .6, .6), Root(c), 0, o); var rnd = new Random(8); for (int i = 0; i < 16; i++) { double a = rnd.NextDouble() * 260 - 130; V p = Root(c + V.Down(a, r * (.8 + rnd.NextDouble() * .15)).Turn(62)); k.Dab(p, 2 + rnd.NextDouble() * 4, 1.6 + rnd.NextDouble() * 3, a, 0xD9BE8C, .5, .2); }
        }
        void Halo()
        {
            double s = this[J.halo]; if (s < .03) return; V c = Root(head + new V(-2, -2)); double r = 41 * (.7 + .3 * s); k.Dab(c, r * 1.25, r * 1.25, 0, 0xFFE9B0, .35 * s, 0, false); var o = Ink.Oval(c, r, r, 0, 60); var i2 = Ink.Oval(c, r * .82, r * .82, 0, 60); for (int i = 0; i < 60; i++) { V a = o[i], b = o[(i + 1) % 60], d = i2[(i + 1) % 60], e = i2[i]; k.Flat(new[] { a, b, d, e }, 0x3E7F8B, .9 * s, false); }
            k.Stroke(o, 3, GoldLine, s, true, false, 0); k.Stroke(o, 1.9, Tone(0xE6B65C, 0xFFC63E), s, true, false, 0); k.Stroke(i2, 2.2, GoldLine, s, true, false, 0); k.Stroke(i2, 1.2, Tone(0xE6B65C, 0xFFC63E), s, true, false, 0); for (int i = 0; i < 12; i++) { V p = c + V.Down(i * 30 + now * 4, r * .91); if (i % 3 == 0) k.Flat(Crescent(p, 2.4, i * 30), 0xFFF1CB, s, false); else Star(p, 2.3, .85 * s, .35); }
        }
        void Extras()
        {
            double s = this[J.spark]; if (s > .03) foreach (var q in new[] { new[] { 38.0, -132, 5.5, 0 }, new[] { 48.0, -112, 3.6, .33 }, new[] { 33.0, -96, 3, .66 }, new[] { -34.0, -150, 3.6, .5 } }) { double tw = s * (.65 + .35 * Math.Sin(now * 6 + q[3] * 6.3)); Star(Root(new V(q[0], q[1])), q[2] * tw, 1, .25); }
            s = this[J.zed]; if (s > .03) for (int i = 0; i < 3; i++) { double u = now * .2 + i / 3.0; u -= Math.Floor(u); Star(Root(head + new V(18 + u * 14 + Math.Sin(u * 7) * 2, -20 - u * 30)), 2 + u * 2, s * Math.Sin(Math.PI * u) * .89, .3); }
        }
    }
}
