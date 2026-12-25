using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Core
{
    public enum Symbol { None, Drop, Bell, Stretch }

    /// <summary>
    /// Everything that wants the user's attention, from the moment it comes up until it is answered: stretch, water and focus,
    /// thoughts that are due, the tasks planned for today, and Claude Code or Hermes sessions. Tell it what happens; ask it what to act out. Nobody else keeps a copy.
    /// </summary>
    public sealed class Waiting
    {
        readonly Settings s; readonly Pouch pouch; readonly DayPlan plan; readonly Care care; readonly ClaudeWatch agents = new ClaudeWatch(); readonly List<Nudge> list = new List<Nudge>(); bool over; double unanswered; const double Turn = 1.8, Patience = 600;
        public Waiting(Settings s, Pouch pouch, DayPlan plan) { this.plan = plan; this.s = s; this.pouch = pouch; care = new Care(s); }
        void Add(Nudge n) { if (!list.Contains(n)) list.Add(n); }
        static double Seconds(DateTime t) { return t.Ticks / 1e7; }

        // ---- what happens ----
        /// <summary>Once a second or so.</summary>
        public void Beat(double seconds, double idleSeconds, bool locked, DateTime now)
        {
            pouch.Beat(); plan.Beat(now); care.Tick(seconds, idleSeconds, locked); Nudge n; while ((n = care.Take()) != Nudge.None) Add(n);
            // whatever has been turned off stops waiting (REQ-081)
            if (!s.WaterOn && care.Thirsty) HadDrink(); if (!s.StretchOn) list.Remove(Nudge.Stretch); if (!s.FocusOn) list.Remove(Nudge.FocusDone);
            if (Held != null && !Held.Stands(now)) Held = null; if (!Shows(Nudge.Thought) && pouch.NextDue(now) != null) Add(Nudge.Thought);
            // tasks only come up while somebody is there and not focusing, and one nobody answers makes way for the next (REQ-093)
            bool there = !locked && idleSeconds < Care.Away; if (Shows(Nudge.Task) && Focusing) Held = null;
            if (Held != null && Held.IfIgnored != null && there && (unanswered += seconds) >= Patience) Answer(Held, Held.IfIgnored, now);
            if (!Shows(Nudge.Task) && there && !Focusing && plan.Due(now) != null) Add(Nudge.Task); else list.Remove(Nudge.Task);
        }
        /// <summary>A line from a hook. True when a session has just finished its turn.</summary>
        public bool Heard(string line, DateTime now) { var e = ClaudeEvent.Read(line); if (e == null || !s.ClaudeOn) return false; agents.Take(e, Seconds(now)); return e.State == ClaudeState.Done; }
        /// <summary>Whether the cursor is on the pet. Coming onto it, or moving on it, counts as looking; a cursor left lying there does not. Gives what to say about the sessions, or "" (REQ-062).</summary>
        public string Looked(bool on, bool moved) { bool now = on && (!over || moved); over = on; if (!now || !s.ClaudeOn) return ""; string say = agents.Say(); agents.Seen(); return say; }
        public void HadDrink() { care.HadDrink(); list.Remove(Nudge.Water); }
        public void HadStretch() { care.HadStretch(); list.Remove(Nudge.Stretch); }
        public void StartFocus() { care.StartFocus(); }
        public void StopFocus() { care.StopFocus(); }
        /// <summary>The pet is out of sight: a note it was holding out waits again (REQ-053).</summary>
        public void Hide() { if (Held != null) { Add(Held.Nudge); Held = null; } }
        /// <summary>Answers a card, whether it is the one held out or one from the menu.</summary>
        public void Answer(Card card, Choice choice, DateTime now) { if (card.Same(Held)) Held = null; choice.Do(now); }

        // ---- what to act out ----
        /// <summary>The next one, if the pet has its hands free. One at a time: nothing comes while a card is out (REQ-006.3, REQ-071).</summary>
        public Nudge Next(bool free, DateTime now)
        {
            if (!free || Held != null || list.Count == 0) return Nudge.None; var n = list[0]; list.RemoveAt(0);
            if (n != Nudge.Task && n != Nudge.Thought) return n; unanswered = 0;
            if (n == Nudge.Task) { var t = plan.Due(now); Held = t == null ? null : plan.Card(t); } else { var t = pouch.NextDue(now); Held = t == null ? null : pouch.Card(t); } return Held == null ? Nudge.None : n;
        }
        /// <summary>The card in the pet's hand until it is answered, or null.</summary>
        public Card Held { get; private set; }
        bool Shows(Nudge n) { return Held != null && Held.Nudge == n; }
        /// <summary>Everything in the pouch, and what is left for today: the same cards, for the menu.</summary>
        public List<Card> Thoughts(DateTime now) { return pouch.Cards(now); }
        public List<Card> Tasks(DateTime now) { return plan.Open(now).Select(plan.Card).ToList(); }
        public bool Thirsty { get { return care.Thirsty; } }
        public bool Focusing { get { return care.Focusing; } }
        public double FocusLeft { get { return care.FocusLeft; } }
        /// <summary>A session needs an answer and nobody has looked yet.</summary>
        public bool NeedsYou { get { return s.ClaudeOn && agents.NeedsYou; } }
        public bool AgentsBusy(DateTime now) { return s.ClaudeOn && agents.Busy(Seconds(now)); }

        // ---- the taskbar icon while the pet is hidden (REQ-006) ----
        public static Symbol SymbolFor(Nudge n) { return n == Nudge.Water ? Symbol.Drop : n == Nudge.Stretch ? Symbol.Stretch : n == Nudge.None ? Symbol.None : Symbol.Bell; }
        public Symbol SymbolAt(double t)
        { var all = (Thirsty ? list.Concat(new[] { Nudge.Water }) : list).Select(SymbolFor).Distinct().ToList(); return all.Count == 0 ? Symbol.None : all[(int)(t / Turn) % all.Count]; }
        public static double Pulse(double t, bool animations) { return animations ? 0.80 + 0.20 * Math.Cos(t * Math.PI * 2 / 1.2) : 1.0; }
    }
}
