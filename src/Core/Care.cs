using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PerchPixies.Core
{
    public sealed class Settings
    {
        public int FocusMinutes = 20, StretchMinutes = 60, WaterMinutes = 90;
        public bool StretchOn = true, WaterOn = true, FocusOn = true, ClaudeOn = true, NightOn = true;
        public MouseCombo Combo = MouseCombo.CtrlRight;
        public bool Painted, ShakeOn = true; public int Size; // which of Place.Heights
        public double X = -1; public string Character = "johnny";

        public static Settings Load(string file)
        {
            try { if (File.Exists(file)) return new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(file)) ?? new Settings(); }
            catch (Exception) { }
            return new Settings();
        }
        public void Save(string file)
        { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, new JavaScriptSerializer().Serialize(this)); }
    }

    public enum Nudge { None, Stretch, Water, FocusDone, Thought }

    /// <summary>Counts PC use and says when it is time to stretch, drink or stop focusing.</summary>
    public sealed class Care
    {
        public readonly Settings S; const double Away = 300;
        double stretch, water, focus; bool waterAsked; readonly Queue<Nudge> ready = new Queue<Nudge>(), held = new Queue<Nudge>();
        public Care(Settings s) { S = s; }
        public bool Focusing { get; private set; }
        public double FocusLeft { get { return Math.Max(0, S.FocusMinutes * 60 - focus); } }

        public void Tick(double seconds, double idleSeconds, bool locked)
        {
            if (Focusing)
            {
                focus += seconds;
                if (focus >= S.FocusMinutes * 60) { Focusing = false; if (S.FocusOn) ready.Enqueue(Nudge.FocusDone); Release(); }
            }
            if (locked || idleSeconds > Away) return;
            stretch += seconds; water += seconds;
            if (stretch >= S.StretchMinutes * 60) { stretch = 0; if (S.StretchOn) Ask(Nudge.Stretch); }
            if (!waterAsked && water >= S.WaterMinutes * 60) { if (S.WaterOn) { waterAsked = true; Ask(Nudge.Water); } else water = 0; }
        }
        void Ask(Nudge n) { var q = Focusing ? held : ready; if (!q.Contains(n)) q.Enqueue(n); }
        void Release() { while (held.Count > 0) ready.Enqueue(held.Dequeue()); }
        void Cancel(Queue<Nudge> q, Nudge n) { var keep = q.Where(x => x != n).ToList(); q.Clear(); keep.ForEach(q.Enqueue); }
        public Nudge Take() { return ready.Count > 0 ? ready.Dequeue() : Nudge.None; }
        public void HadDrink() { water = 0; waterAsked = false; Cancel(ready, Nudge.Water); Cancel(held, Nudge.Water); }
        public void HadStretch() { stretch = 0; Cancel(ready, Nudge.Stretch); Cancel(held, Nudge.Stretch); }
        public void StartFocus() { Focusing = true; focus = 0; }
        public void StopFocus() { Focusing = false; Release(); }
    }

    public enum Symbol { None, Drop, Bell, Stretch }

    /// <summary>Reminders that came up while the pet was hidden (REQ-006).</summary>
    public sealed class Waiting
    {
        readonly List<Nudge> list = new List<Nudge>(); const double Turn = 1.8;
        public int Count { get { return list.Count; } }
        public void Add(Nudge n) { if (n != Nudge.None && !list.Contains(n)) list.Add(n); }
        public void Remove(Nudge n) { list.Remove(n); }
        public Nudge Next() { if (list.Count == 0) return Nudge.None; var n = list[0]; list.RemoveAt(0); return n; }
        public static Symbol SymbolFor(Nudge n) { return n == Nudge.Water ? Symbol.Drop : n == Nudge.Stretch ? Symbol.Stretch : n == Nudge.None ? Symbol.None : Symbol.Bell; }
        public Symbol SymbolAt(double t)
        { var s = list.Select(SymbolFor).Distinct().ToList(); return s.Count == 0 ? Symbol.None : s[(int)(t / Turn) % s.Count]; }
        public static double Pulse(double t, bool animations) { return animations ? 0.80 + 0.20 * Math.Cos(t * Math.PI * 2 / 1.2) : 1.0; }
    }

    public enum ClaudeState { NeedsYou, Done, CarriesOn }

    public sealed class ClaudeEvent
    {
        public ClaudeState State; public string Project, Session;
        /// <summary>The session is busy: what comes next is its own work, not an answer.</summary>
        public bool Working;
        /// <summary>Hermes says this after every turn, right behind its "finished". It ends the work and takes nothing back.</summary>
        public bool TurnOver;
        /// <summary>Reads "event|folder|session", from Claude Code or, in small letters, from Hermes. Only the folder's own name is kept (REQ-062).</summary>
        public static ClaudeEvent Read(string line)
        {
            var p = (line ?? "").Split('|'); if (p.Length != 3) return null;
            ClaudeState s;
            switch (p[0])
            {
                case "Notification": case "PermissionRequest": case "PreToolUse": s = ClaudeState.NeedsYou; break;
                case "pre_approval_request": s = ClaudeState.NeedsYou; break;
                case "Stop": case "post_llm_call": s = ClaudeState.Done; break;
                case "UserPromptSubmit": case "PostToolUse": case "SessionEnd": case "pre_llm_call": case "post_tool_call": case "on_session_end": case "post_approval_response": s = ClaudeState.CarriesOn; break;
                default: return null;
            }
            return new ClaudeEvent { State = s, TurnOver = p[0] == "on_session_end", Working = s == ClaudeState.CarriesOn && p[0] != "SessionEnd" && p[0] != "on_session_end" && p[0] != "post_approval_response" /* Hermes sends its approvals without a session number */, Project = p[1].TrimEnd('\\', '/').Split('\\', '/').Last(), Session = p[2] };
        }
    }

    public sealed class ClaudeWatch
    {
        readonly Dictionary<string, ClaudeEvent> open = new Dictionary<string, ClaudeEvent>();
        public bool NeedsYou { get { return open.Values.Any(e => e.State == ClaudeState.NeedsYou); } }
        readonly Dictionary<string, double> working = new Dictionary<string, double>(); const double Forgotten = 1800;
        /// <summary>Whether anyone is still working. A session not heard from for half an hour was closed without saying so.</summary>
        public bool Busy(double now) { return working.Values.Any(t => now - t < Forgotten); }
        public void Take(ClaudeEvent e, double now = 0) { ClaudeEvent was; if (e.Working) working[e.Session] = now; else working.Remove(e.Session); if (e.TurnOver && open.TryGetValue(e.Session, out was) && was.State == ClaudeState.Done) return; if (e.State == ClaudeState.CarriesOn) open.Remove(e.Session); else open[e.Session] = e; }
        public void Seen() { open.Clear(); }
        public string Say()
        {
            var ask = open.Values.Where(e => e.State == ClaudeState.NeedsYou).Select(e => e.Project).Distinct().ToList();
            var done = open.Values.Where(e => e.State == ClaudeState.Done).Select(e => e.Project).Distinct().ToList();
            if (ask.Count > 0) return string.Join(" and ", ask) + (ask.Count == 1 ? " needs you" : " need you");
            return done.Count == 0 ? "" : string.Join(" and ", done) + (done.Count == 1 ? " is done" : " are done");
        }
    }

    public struct Box { public int L, T, W, H; public Box(int l, int t, int w, int h) { L = l; T = t; W = w; H = h; } }

    public static class Place
    {
        /// <summary>His heights to choose from, in pixels at 100% scaling. The first is the usual one.</summary>
        public static readonly int[] Heights = { 66, 44, 99, 176 };
        /// <summary>Screen pixels per art pixel: always whole, so the pixel grid stays even. Zoom then draws him on fewer art pixels to reach the wanted height.</summary>
        public static int PixelSize(int dpi, int chosen, int artHeight, out double zoom)
        {
            double want = Heights[Math.Max(0, Math.Min(Heights.Length - 1, chosen))] * dpi / 96.0; int p = Math.Max(1, (int)Math.Floor(want / artHeight + 0.5));
            zoom = Math.Min(1.5, want / p / artHeight); return p;
        }
        /// <summary>Which way to look, from the angle to the cursor in degrees (up is positive). Sticks a little, so he does not flicker between two looks.</summary>
        public static string LookFor(double angle, string now)
        {
            double up = now == "look_up" ? 52 : 60, ish = now == "look_upish" || now == "look_up" ? 18 : 25, down = now == "look_down" ? -22 : -30;
            return angle >= up ? "look_up" : angle >= ish ? "look_upish" : angle <= down ? "look_down" : null;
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
