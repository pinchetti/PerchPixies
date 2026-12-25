using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace PerchPixies.Core
{
    /// <summary>One copied thing, held in memory only (REQ-032).</summary>
    public sealed class ClipItem
    {
        public string Text;                              // null for images
        public byte[] Png;                               // null for text
        public Dictionary<string, byte[]> Styled = new Dictionary<string, byte[]>(); // rich versions of the text
        public string[] Files;                           // where the copied files are; never what is in them
        public object Thumb;                             // a small picture, made by the shell
        string key;

        public bool IsImage { get { return Png != null; } }
        public static ClipItem FromText(string s) { return new ClipItem { Text = s, key = "t" + s }; }
        public static ClipItem FromPng(byte[] png)
        {
            using (var h = SHA256.Create()) return new ClipItem { Png = png, key = "i" + Convert.ToBase64String(h.ComputeHash(png)) };
        }
        public bool IsFiles { get { return Files != null && Png == null; } }
        public static ClipItem FromFiles(string[] files) { return new ClipItem { Files = files, key = "f" + string.Join("|", files).ToLowerInvariant() }; }
        /// <summary>The first name, and how many more there are.</summary>
        public string FileLabel()
        {
            string p = Files[0].TrimEnd('\\', '/'); int cut = Math.Max(p.LastIndexOf('\\'), p.LastIndexOf('/')); string n = cut >= 0 && cut < p.Length - 1 ? p.Substring(cut + 1) : p;
            return Files.Length == 1 ? n : OneLine(n, 24) + " + " + (Files.Length - 1) + " more";
        }
        public bool Empty { get { return !IsImage && !IsFiles && string.IsNullOrWhiteSpace(Text); } }
        public bool Same(ClipItem o) { return key == o.key; }

        public static string OneLine(string s, int max)
        {
            var b = new StringBuilder(); bool gap = false;
            foreach (char c in s)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c)) { gap = b.Length > 0; continue; }
                if (gap) { b.Append(' '); gap = false; }
                b.Append(c);
                if (b.Length > max) break;
            }
            if (b.Length <= max) return b.ToString();
            int cut = max - 1; if (char.IsHighSurrogate(b[cut - 1])) cut--;
            return b.ToString(0, cut) + "…";
        }
    }

    public sealed class ClipRing
    {
        readonly int max; readonly List<ClipItem> items = new List<ClipItem>();
        public ClipRing(int max) { this.max = max; }
        public IList<ClipItem> Items { get { return items; } }
        public void Add(ClipItem i)
        {
            if (i.Empty) return;
            items.RemoveAll(o => o.Same(i)); items.Insert(0, i);
            if (items.Count > max) items.RemoveRange(max, items.Count - max);
        }
        public ClipItem Load(int index) { var i = items[index]; items.RemoveAt(index); items.Insert(0, i); return i; }
        public void Clear() { items.Clear(); }
        public void Forget(Predicate<ClipItem> which) { items.RemoveAll(which); }
    }

    public static class ClipRules
    {
        public const string Excluded = "ExcludeClipboardContentFromMonitorProcessing", History = "CanIncludeInClipboardHistory", Ignore = "Clipboard Viewer Ignore";
        /// <summary>False when the copying app asked for privacy.</summary>
        public static bool MayKeep(IEnumerable<string> formats, int? historyFlag)
        {
            var f = new HashSet<string>(formats);
            if (f.Contains(Excluded) || f.Contains(Ignore)) return false;
            return !(f.Contains(History) && (historyFlag ?? 0) == 0);
        }
        /// <summary>When a copy holds both words and a picture, the picture is what was meant if the words are blank or only a web address. Cells from a table stay words.</summary>
        public static bool PictureWins(string words)
        {
            if (words == null) return true; string s = words.Replace('\uFFFC', ' ').Trim('\0', ' ', '\r', '\n', '\t'); if (s == "") return true; foreach (char c in s) if (char.IsWhiteSpace(c)) return false;
            return s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || s.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) || s.StartsWith("file:///", StringComparison.OrdinalIgnoreCase);
        }
    }

    public sealed class ListModel
    {
        readonly double[] size; int wheel;
        public int Count { get { return size.Length; } }
        public int Selected { get; private set; }
        public ListModel(int count) { size = new double[count]; Settle(); }
        public void Select(int i) { if (Count > 0) Selected = Math.Max(0, Math.Min(Count - 1, i)); }
        public void Scroll(int delta) { wheel += delta; int n = wheel / 120; wheel -= n * 120; if (n != 0) Select(Selected - n); }
        public double TargetSize(int i) { int d = Math.Abs(i - Selected); return d == 0 ? 15 : d == 1 ? 10 : 8; }
        public double Size(int i) { return size[i]; }
        public void Settle() { for (int i = 0; i < Count; i++) size[i] = TargetSize(i); }
        public bool Moving { get { return Enumerable.Range(0, Count).Any(i => Math.Abs(size[i] - TargetSize(i)) > 0.05); } }
        public void Step(double dt) { double k = 1 - Math.Exp(-dt * 18); for (int i = 0; i < Count; i++) size[i] += (TargetSize(i) - size[i]) * k; }
    }

    public enum ListEnd { None, Load, Cancel }
    public enum ListKey { Up, Down, Enter, Esc }

    public sealed class ListSession
    {
        readonly bool byCtrlClick;
        public readonly ListModel Model;
        public ListSession(int count, bool openedByCtrlClick) { Model = new ListModel(count); byCtrlClick = openedByCtrlClick; }
        ListEnd Load() { return Model.Count > 0 ? ListEnd.Load : ListEnd.Cancel; }
        public ListEnd CtrlReleased() { return byCtrlClick ? Load() : ListEnd.None; }
        public ListEnd Click(int item) { if (item < 0) return ListEnd.Cancel; Model.Select(item); return Load(); }
        public ListEnd Key(ListKey k)
        {
            switch (k)
            {
                case ListKey.Up: Model.Select(Model.Selected - 1); return ListEnd.None;
                case ListKey.Down: Model.Select(Model.Selected + 1); return ListEnd.None;
                case ListKey.Enter: return Load();
                default: return ListEnd.Cancel;
            }
        }
    }

    public enum HookAct { Pass, PassAndTell, Swallow, SwallowAndOpen }
    public enum MouseCombo { CtrlRight, CtrlMiddle, CtrlShiftRight, Off }

    /// <summary>Decides, for every mouse message on the PC, whether it goes on to the app underneath.</summary>
    public sealed class HookLogic
    {
        public volatile MouseCombo Combo = MouseCombo.CtrlRight;
        public volatile bool Paused; // a full-screen app is in front
        int owedUp; // the release that belongs to a press we kept

        public HookAct Mouse(int msg, bool ctrl, bool listOpen, bool shift = false)
        {
            if (msg == 0x200) return HookAct.Pass;
            if (msg == owedUp) { owedUp = 0; return HookAct.Swallow; }
            if (msg == 0x20A) return listOpen ? HookAct.Swallow : HookAct.Pass;
            int down = Combo == MouseCombo.CtrlMiddle ? 0x207 : 0x204;
            if (msg == down && ctrl && !Paused && Combo != MouseCombo.Off && (Combo != MouseCombo.CtrlShiftRight || shift))
            { owedUp = down + 1; return HookAct.SwallowAndOpen; }
            bool press = msg == 0x201 || msg == 0x204 || msg == 0x207 || msg == 0x20B;
            return press && listOpen ? HookAct.PassAndTell : HookAct.Pass;
        }
    }
}
