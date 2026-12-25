using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace PerchPixies.Shell
{
    /// <summary>A picture held as premultiplied colour.</summary>
    public sealed class Tex
    {
        public int W, H; public int[] Px;
        Tex half;
        /// <summary>The same picture at half the size, so a small pet stays clean instead of speckled.</summary>
        public Tex Half
        {
            get
            {
                if (half != null) return half; var t = new Tex { W = (W + 1) / 2, H = (H + 1) / 2 }; t.Px = new int[t.W * t.H];
                for (int y = 0; y < t.H; y++) for (int x = 0; x < t.W; x++)
                    {
                        int a = 0, r = 0, g = 0, b = 0;
                        for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) if (x * 2 + i < W && y * 2 + j < H) { int v = Px[(y * 2 + j) * W + x * 2 + i]; a += v >> 24 & 255; r += v >> 16 & 255; g += v >> 8 & 255; b += v & 255; }
                        t.Px[y * t.W + x] = (a / 4) << 24 | (r / 4) << 16 | (g / 4) << 8 | b / 4;
                    }
                return half = t;
            }
        }
        public static Tex Load(string file) { using (var b = new Bitmap(file)) return From(b); }
        public static Tex From(Bitmap b)
        {
            var t = new Tex { W = b.Width, H = b.Height, Px = new int[b.Width * b.Height] };
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < t.H; y++) Marshal.Copy(d.Scan0 + y * d.Stride, t.Px, y * t.W, t.W);
            b.UnlockBits(d); return t;
        }
    }

    public sealed class Part
    {
        public string Name, Parent, Image, Kind = "part"; public double Ax, Ay, Px, Py, Rot, Sx = 1, Sy = 1, Lift, Lag, Amp, Len, Phase, Dir, Waves = 1; public int Z;
        public string Mask, Pupil; public double Travel, Tx, Ty, Cx, Cy; // eyes
        public Tex Tex, MaskTex, PupilTex;
    }

    public sealed class Clip
    {
        public string Name, Pose, Stance = "stand"; public double Length = 3; public bool Loop = true, Sudden, Cut; /// <summary>Moments when the clip strikes the screen: time, and where from the feet, in art units.</summary>
        public double[][] Impact; public List<KeyValuePair<double, string>> Say;
        public Dictionary<string, double[][]> Tracks = new Dictionary<string, double[][]>();
        public Dictionary<string, object> Raw;
        public double At(string key, double t, double usual)
        {
            double[][] k; if (!Tracks.TryGetValue(key, out k)) return usual;
            if (Loop) t = t % Length; else t = Math.Min(t, Length);
            if (t <= k[0][0]) return k[0][1];
            for (int i = 1; i < k.Length; i++) if (t <= k[i][0])
                { double u = (t - k[i - 1][0]) / Math.Max(1e-6, k[i][0] - k[i - 1][0]); u = u * u * (3 - 2 * u); return k[i - 1][1] + (k[i][1] - k[i - 1][1]) * u; }
            return k[k.Length - 1][1];
        }
        /// <summary>Like At, but moves on through each point instead of stopping there. Only turning points are flat.</summary>
        public double Flow(string key, double t)
        {
            double[][] k = Tracks[key]; int n = k.Length; if (n == 1) return k[0][1]; if (Loop) t = t % Length; else t = Math.Min(t, Length); if (t <= k[0][0]) return k[0][1]; if (t >= k[n - 1][0]) return k[n - 1][1];
            int i = 1; while (k[i][0] < t) i++; double h = Math.Max(1e-6, k[i][0] - k[i - 1][0]), u = (t - k[i - 1][0]) / h, a = Slope(k, i - 1) * h, b = Slope(k, i) * h, p = k[i - 1][1], q = k[i][1], u2 = u * u, u3 = u2 * u;
            return p * (2 * u3 - 3 * u2 + 1) + a * (u3 - 2 * u2 + u) + q * (3 * u2 - 2 * u3) + b * (u3 - u2);
        }
        /// <summary>The blows that land between two moments. A looping clip strikes again on every round.</summary>
        public IEnumerable<double[]> Struck(double from, double to)
        { if (Impact == null || to <= from) return new double[0][]; return Impact.Where(h => Loop ? Math.Floor((to - h[0]) / Length) > Math.Floor((Math.Max(from, -1e-6) - h[0]) / Length) : from < h[0] && to >= h[0]); }
        double Slope(double[][] k, int i)
        {
            int n = k.Length; double before, after; if (i == 0 || i == n - 1) { if (!Loop) return 0; before = Rate(k, n - 1); after = Rate(k, 1); } else { before = Rate(k, i); after = Rate(k, i + 1); }
            return before * after <= 0 ? 0 : 2 * before * after / (before + after);
        }
        static double Rate(double[][] k, int i) { return (k[i][1] - k[i - 1][1]) / Math.Max(1e-6, k[i][0] - k[i - 1][0]); }
        /// <summary>What she says at this moment, if anything.</summary>
        public string WordsAt(double t) { string w = null; if (Say != null) foreach (var s in Say) if (t >= s.Key) w = s.Value; return w; }
    }

    /// <summary>Everything that makes one PerchPixie itself, read from its folder (REQ-028).</summary>
    public sealed class Character
    {
        public string Folder, Name; public double Unit; public int CanvasW, CanvasH, GroundX, GroundY, Height; public int Outline;
        public List<Part> Parts = new List<Part>(); public Dictionary<string, Clip> Clips = new Dictionary<string, Clip>(); public Dictionary<string, List<Part>> Poses = new Dictionary<string, List<Part>>();
        public int[] Palette; public byte[] Nearest; // 32x32x32 colours to palette places
        readonly Dictionary<string, Tex> pictures = new Dictionary<string, Tex>();
        public Skin Skin = new Skin(); public Part Fountain; public double[] Mouth, HandNear, HandFar; public double Crown, Tip = 150, Grow = 1; public CodeBody Body; public string[] Idles; public double[] Ease = Joints.Ease();

        public Character(string folder)
        {
            Folder = folder;
            var j = (Dictionary<string, object>)new JavaScriptSerializer { MaxJsonLength = 1 << 26 }.DeserializeObject(File.ReadAllText(Path.Combine(folder, "character.json")));
            Name = (string)j["name"]; Unit = D(j["unit"]); var c = (object[])j["canvas"]; CanvasW = (int)D(c[0]); CanvasH = (int)D(c[1]);
            var g = (object[])j["ground"]; GroundX = (int)D(g[0]); GroundY = (int)D(g[1]); Height = (int)D(j["height"]); Outline = Hex((string)j["outline"]);
            Skin.Lid = Hex((string)j["lid"]); Skin.LidPainted = Hex((string)j["lidPainted"]); Skin.Line = Outline;
            object own; if (j.TryGetValue("tip", out own)) Tip = D(own); if (j.TryGetValue("grow", out own)) Grow = D(own); if (j.TryGetValue("ease", out own)) foreach (var kv in (Dictionary<string, object>)own) Ease[Joints.Named[kv.Key]] = D(kv.Value); if (j.TryGetValue("idles", out own)) Idles = ((object[])own).Cast<string>().ToArray();
            Parts = ReadParts((object[])j["parts"]);
            foreach (var kv in (Dictionary<string, object>)j["clips"]) Clips[kv.Key] = ReadClip(kv.Key, (Dictionary<string, object>)kv.Value);
            object poses; if (j.TryGetValue("poses", out poses)) foreach (var kv in (Dictionary<string, object>)poses) Poses[kv.Key] = ReadParts((object[])kv.Value);
            Palette = ((object[])j["palette"]).Select(o => Hex((string)o)).ToArray(); BuildNearest();
            foreach (var p in Parts) LoadPictures(p);
            Mouth = Pair(j["mouth"]); HandNear = Pair(j["handNear"]); HandFar = Pair(j["handFar"]); Crown = D(j["crown"]);
            if (j.TryGetValue("drawnBy", out own)) { Body = new CodeBody(this, Drawings[(string)own]()); Fountain = CodeDrawn.Fountain(); }
            object f; if (j.TryGetValue("fountain", out f)) { Fountain = ReadParts(new[] { f })[0]; LoadPictures(Fountain); }
        }
        /// <summary>Characters drawn by code instead of from pictures.</summary>
        static readonly Dictionary<string, Func<ICodeDrawn>> Drawings = new Dictionary<string, Func<ICodeDrawn>> { { "virgo", () => new Virgo() }, { "taurus", () => new Taurus() } };
        /// <summary>The drawing code for a character drawn by code, by the name its character.json gives.</summary>
        public static ICodeDrawn Drawing(string name) { return Drawings[name](); }
        public Clip Get(string name) { Clip c; return Clips.TryGetValue(name, out c) ? c : Clips["rest"]; }
        /// <summary>How long a movement takes from where he is now: leaving takes longer when he has to get up first.</summary>
        public double LengthOf(string clip) { return (Body == null ? Get(clip) : Body.Seated(Get(clip))).Length; }

        /// <summary>The parts for a clip: a painted pose if it has one, otherwise the puppet.</summary>
        public List<Part> PartsFor(Clip c)
        {
            List<Part> p; if (c.Pose == null || !Poses.TryGetValue(c.Pose, out p)) return Parts;
            foreach (var x in p) LoadPictures(x); return p;
        }
        void LoadPictures(Part p) { p.Tex = Picture(p.Image); p.MaskTex = Picture(p.Mask); p.PupilTex = Picture(p.Pupil); }
        Tex Picture(string name)
        {
            if (name == null) return null; Tex t;
            if (!pictures.TryGetValue(name, out t)) pictures[name] = t = Tex.Load(Path.Combine(Folder, name.Replace('/', '\\')));
            return t;
        }

        public static double D(object o) { return Convert.ToDouble(o, CultureInfo.InvariantCulture); }
        static double[] Pair(object o) { return ((object[])o).Select(D).ToArray(); }
        static int Hex(string s) { return unchecked((int)0xFF000000) | int.Parse(s.TrimStart('#'), NumberStyles.HexNumber); }
        static List<Part> ReadParts(object[] a)
        {
            var list = new List<Part>();
            foreach (Dictionary<string, object> d in a)
            {
                var p = new Part(); foreach (var kv in d)
                    switch (kv.Key)
                    {
                        case "at": p.Ax = D(((object[])kv.Value)[0]); p.Ay = D(((object[])kv.Value)[1]); break;
                        case "pivot": p.Px = D(((object[])kv.Value)[0]); p.Py = D(((object[])kv.Value)[1]); break;
                        case "center": p.Cx = D(((object[])kv.Value)[0]); p.Cy = D(((object[])kv.Value)[1]); break;
                        default: var f = typeof(Part).GetField(char.ToUpper(kv.Key[0]) + kv.Key.Substring(1)); f.SetValue(p, Convert.ChangeType(kv.Value, f.FieldType, CultureInfo.InvariantCulture)); break;
                    }
                list.Add(p);
            }
            return list;
        }
        static Clip ReadClip(string name, Dictionary<string, object> d)
        {
            var c = new Clip { Name = name, Raw = d };
            foreach (var kv in d)
                switch (kv.Key)
                {
                    case "length": c.Length = D(kv.Value); break;
                    case "loop": c.Loop = (bool)kv.Value; break;
                    case "pose": c.Pose = (string)kv.Value; break;
                    case "stance": c.Stance = (string)kv.Value; break;
                    case "sudden": c.Sudden = (bool)kv.Value; break;
                    case "cut": c.Cut = (bool)kv.Value; break;
                    case "impact": c.Impact = ((object[])kv.Value).Select(q => ((object[])q).Select(D).ToArray()).ToArray(); break;
                    case "say": c.Say = ((object[])kv.Value).Select(q => new KeyValuePair<double, string>(D(((object[])q)[0]), (string)((object[])q)[1])).ToList(); break;
                    default:
                        var a = kv.Value as object[];
                        c.Tracks[kv.Key] = a == null ? new[] { new[] { 0, D(kv.Value) } } : a.Select(p => ((object[])p).Select(D).ToArray()).ToArray(); break;
                }
            return c;
        }

        void BuildNearest()
        {
            Nearest = new byte[32768]; var lab = Palette.Select(Lab).ToArray();
            for (int i = 0; i < 32768; i++)
            {
                var l = Lab(((i >> 10) * 255 / 31) << 16 | ((i >> 5 & 31) * 255 / 31) << 8 | (i & 31) * 255 / 31); double best = 1e18;
                for (int k = 0; k < lab.Length; k++)
                { double a = l[0] - lab[k][0], b = l[1] - lab[k][1], c = l[2] - lab[k][2], q = a * a + b * b * 1.6 + c * c * 1.6; if (q < best) { best = q; Nearest[i] = (byte)k; } }
            }
        }
        static double[] Lab(int c) // Oklab
        {
            Func<int, double> lin = v => { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); };
            double r = lin(c >> 16 & 255), g = lin(c >> 8 & 255), b = lin(c & 255);
            double l = Math.Pow(.4122214708 * r + .5363325363 * g + .0514459929 * b, 1 / 3.0), m = Math.Pow(.2119034982 * r + .6806995451 * g + .1073969566 * b, 1 / 3.0), s = Math.Pow(.0883024619 * r + .2817188376 * g + .6299787005 * b, 1 / 3.0);
            return new[] { .2104542553 * l + .7936177850 * m - .0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + .4505937099 * s, .0259040371 * l + .7827717662 * m - .8086757660 * s };
        }
    }

    public sealed class Skin { public int Lid, LidPainted, Line; }
}
