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
        public bool StretchOn = true, WaterOn = true, FocusOn = true, ClaudeOn = true, NightOn = true, TasksOn = true;
        public string TasksFile = ""; public int TasksFrom = 9, TasksUntil = 20; // see DayPlan; the hours between which tasks are suggested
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

    public enum Nudge { None, Stretch, Water, FocusDone, Thought, Task }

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
        public Nudge Take() { return ready.Count > 0 ? ready.Dequeue() : Nudge.None; }
        public void HadDrink() { water = 0; waterAsked = false; Cancel(ready, Nudge.Water); Cancel(held, Nudge.Water); }
        public void HadStretch() { stretch = 0; Cancel(ready, Nudge.Stretch); Cancel(held, Nudge.Stretch); }
        public void StartFocus() { Focusing = true; focus = 0; }
        public void StopFocus() { Focusing = false; Release(); }
    }
}
