using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace PerchPixies.Core
{
    public sealed class Settings
    {
        public int FocusMinutes = 20, StretchMinutes = 60, WaterMinutes = 90;
        public bool StretchOn = true, WaterOn = true, FocusOn = true, ClaudeOn = true, NightOn = true, TasksOn = true, CalendarOn = true, RecapOn = true;
        public string TasksFile = ""; public int TasksFrom = 9, TasksUntil = 20; // see DayPlan; the hours between which tasks are suggested, after which comes the recap
        public int CalendarMinutes = 10; // how long before an event to say so, see Agenda
        public MouseCombo Combo = MouseCombo.CtrlRight;
        public bool Painted, ShakeOn = true; public int Size; // which of Place.Heights
        public double StretchSoFar, WaterSoFar; public string CountedAt = ""; // seconds of PC use, and when that was: see Care.Resume
        public double X = -1; public string Character = "johnny";

        SavedFile saved;
        public static Settings Load(string file) { var s = new Settings(); s.saved = new SavedFile(file, s.Take); return s; }
        void Take(string text) { var was = new JavaScriptSerializer().Deserialize<Settings>(text); if (was == null) throw new FormatException(); foreach (var f in typeof(Settings).GetFields()) f.SetValue(this, f.GetValue(was)); }
        public void Save() { saved.Write(() => new JavaScriptSerializer().Serialize(this)); }
        /// <summary>Never saved before: the pet's first day.</summary>
        public bool IsNew() { return saved.IsNew; }
        public void Beat() { saved.Beat(); }
    }

    public enum Nudge { None, Stretch, Water, FocusDone, Thought, Task, Event, Recap }

    /// <summary>Counts PC use and says when it is time to stretch, drink or stop focusing.</summary>
    public sealed class Care
    {
        public readonly Settings S; public const double Away = 300;
        double stretch, water, focus; bool waterAsked; readonly Queue<Nudge> ready = new Queue<Nudge>(), held = new Queue<Nudge>();
        public Care(Settings s) { S = s; }
        public bool Focusing { get; private set; }
        /// <summary>Asked for a drink, and none had yet.</summary>
        public bool Thirsty { get { return waterAsked; } }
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
        /// <summary>Picks up the counts of a program that stopped not long ago. After a longer break they start afresh (REQ-079.1).</summary>
        public void Resume(DateTime now)
        { DateTime was; if (!DateTime.TryParse(S.CountedAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out was) || was > now || now - was > TimeSpan.FromHours(4)) return; stretch = Math.Max(stretch, S.StretchSoFar); water = Math.Max(water, S.WaterSoFar); }
        public void Remember(DateTime now) { S.StretchSoFar = Math.Round(stretch); S.WaterSoFar = Math.Round(water); S.CountedAt = now.ToString("s", CultureInfo.InvariantCulture); }
        public Nudge Take() { return ready.Count > 0 ? ready.Dequeue() : Nudge.None; }
        public void HadDrink() { water = 0; waterAsked = false; Cancel(ready, Nudge.Water); Cancel(held, Nudge.Water); }
        public void HadStretch() { stretch = 0; Cancel(ready, Nudge.Stretch); Cancel(held, Nudge.Stretch); }
        public void StartFocus() { Focusing = true; focus = 0; }
        public void StopFocus() { Focusing = false; Release(); }
    }
}
