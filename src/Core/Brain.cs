using System;
using System.Collections.Generic;

namespace PerchPixies.Core
{
    public enum Gaze { None, Cursor, Window }

    /// <summary>What the pet can sense on each tick. CursorX, CursorY and WindowX are in art units from between his feet, right and up (see Place).</summary>
    public sealed class BrainIn
    {
        public double CursorDistance, CursorX, CursorY = 98, WindowX, FloorLeft, FloorRight, DragX, DragHeight, WalkSpeed = 40, NearPixels = 140;
        public bool CursorLeaving, Hover, Animations, Focusing, NoteOut, HoldingItem, Dragging, AgentsBusy, NeedsYou; public int Hour; public bool NightOn = true;
    }

    /// <summary>Chooses what the pet does. Knows clip names, never pictures, so any character can fill them in.</summary>
    public sealed class Brain
    {
        enum Water { None, Droopy, Sprayed, Shake, Turn, Drink, Happy, Leave }
        const double DroopSeconds = 300, Linger = 2, SleepAfter = 90;
        public string[] Idles = { "idle_look", "idle_sway", "idle_scratch", "idle_hop", "idle_sit", "idle_pushups" };
        /// <summary>His showpiece, or null: done of his own accord once or twice an hour, and now and then when an agent finishes (REQ-064.1).</summary>
        public string Stunt;
        /// <summary>How often he goes for a walk: 2 is twice as often as 1.</summary>
        public double Restless = 1;

        readonly Random rnd; readonly Queue<string> shows = new Queue<string>();
        Water water; double waterT, showT, near = 99, alone, restT, idleT = 3, glanceIn, glanceT, windowT, windowQuiet, yawnIn, fall, walkTo, seatIn, stuntIn; string show, idle, lastIdle; bool walking, falling;

        public double X, Height, ManeLift, HoverLift; public int Facing = 1; // Facing: 1 to the right
        public string Clip { get; private set; }
        public double ClipTime { get; private set; }
        public Gaze Gaze { get; private set; }
        public bool Still { get; private set; }
        /// <summary>Where the eyes point: -1 to 1, right on the screen and down. Lean tips the whole head after them.</summary>
        public double GazeX { get; private set; } public double GazeY { get; private set; } public double Lean { get; private set; }
        /// <summary>The look to draw instead of Clip, for a character that has one: far enough up to show the underside of the jaw (REQ-020.1).</summary>
        public string Look { get; private set; }
        /// <summary>The side the fountain stands on: it comes up behind him and sprays his head; once he turns round it is in front (REQ-074).</summary>
        public int FountainSide { get; private set; }
        public Func<string, double> Length = DefaultLength;
        public event Action DrinkFinished = delegate { };

        public Brain(Random r) { rnd = r; Clip = "rest"; FountainSide = 1; restT = Between(8, 25); glanceIn = Between(5, 20); yawnIn = Between(20, 60); stuntIn = Between(600, 1200); }
        double Between(double a, double b) { return a + rnd.NextDouble() * (b - a); }
        public static bool IsNight(int hour) { return hour >= 22 || hour < 6; }
        static double DefaultLength(string c)
        {
            switch (c) { case "clicked": case "shake": case "sprayed": return 1.6; case "turn": return 1; case "landed": return 0.5; case "stretch": case "yawn": return 4; case "drink": return 5; default: return 3; }
        }

        // Coming and going
        enum Way { None, In, Out, Gone }
        Way way; double wayT;
        /// <summary>On the way in or out: nothing else happens until that is over.</summary>
        public bool Passing { get { return way != Way.None; } }
        public bool Leaving { get { return way == Way.Out || way == Way.Gone; } }
        public event Action Arrived = delegate { }, Left = delegate { };
        public void Arrive() { way = Way.In; wayT = 0; Clip = ""; idle = show = null; walking = falling = false; Height = 0; }
        /// <summary>Drops the entrance or exit and carries on as usual.</summary>
        public void SkipIn() { way = Way.None; }
        public void Leave() { if (Leaving) return; way = Way.Out; wayT = 0; }

        // The water scene
        public bool Fountain { get { return water >= Water.Sprayed && water <= Water.Drink || water == Water.Leave; } }
        public bool FountainLeaving { get { return water == Water.Leave; } }
        public bool Thirsty { get { return water != Water.None && water != Water.Happy && water != Water.Leave; } }
        public double WaterTime { get { return waterT; } }
        void Go(Water w) { water = w; waterT = 0; }
        public void FountainClicked() { if (!Fountain || water == Water.Leave) return; Go(Water.Leave); DrinkFinished(); }
        public void HappyDrink() { Go(Water.Happy); }
        public void ForgetWater() { water = Water.None; }

        public void Perform(Nudge n)
        {
            if (n == Nudge.Water && !Thirsty) Go(Water.Droopy);
            else if (n == Nudge.Stretch) shows.Enqueue("stretch");
            else if (n == Nudge.FocusDone) shows.Enqueue("focus_done");
        }
        /// <summary>Whether something is being acted out, so the next waiting reminder should hold on.</summary>
        public bool Busy { get { return Passing || show != null || shows.Count > 0 || Fountain || water == Water.Happy; } }
        /// <summary>An agent has finished its turn. Usually a short cheer, sometimes the showpiece, though never twice within ten minutes or during a focus session.</summary>
        public void AgentFinished(bool focusing) { if (Stunt != null && !focusing && !Still && sinceStunt > 600 && rnd.Next(3) == 0) shows.Enqueue(Stunt); else AllDone(); }
        double sinceStunt = 601;
        public void AllDone() { shows.Enqueue("all_done"); }
        public void Show(string clip) { shows.Enqueue(clip); }
        public void Clicked() { if (Passing) return; show = "clicked"; showT = 0; }
        public void Petted() { if (show == null && !Passing) { show = "petted"; showT = 0; } }
        public void WindowOpened() { if (windowQuiet <= 0) { windowQuiet = 30; windowT = 2; } }

        public void Tick(double dt, BrainIn i)
        {
            Still = !i.Animations;
            bool close = i.CursorDistance <= i.NearPixels;
            near = close ? 0 : near + dt; alone = close || i.Dragging ? 0 : alone + dt;
            HoverLift = i.Hover ? Math.Min(1, HoverLift + dt * 8) : Math.Max(0, HoverLift - dt * 4);
            windowQuiet -= dt; windowT -= dt; waterT += dt; stuntIn -= dt; sinceStunt += dt; if (Stunt != null && Clip == Stunt) { sinceStunt = 0; if (stuntIn < 1500) stuntIn = Between(1500, 3000); }
            if (close && !i.Dragging && !Fountain && Clip != "walk") Face(i.CursorX);
            Glance(dt, i, close);
            AdvanceWater();

            string want = Choose(dt, i, close);
            if (want != Clip) { Clip = want; ClipTime = 0; } else ClipTime += dt;

            bool eyes = close && Clip != "asleep";
            Gaze = Passing ? Gaze.None : eyes || glanceT > 0 ? Gaze.Cursor : windowT > 0 ? Gaze.Window : Gaze.None;
            LookAt(i); PlaceFountain();
            double mood = i.NeedsYou || Clip == "needs_you" || Clip == "note_out" ? 1 : Thirsty && water <= Water.Droopy ? -1 : Clip == "asleep" ? -0.5 : close ? 0.35 : 0;
            ManeLift += (mood - ManeLift) * (1 - Math.Exp(-dt * 2.5));
        }

        /// <summary>Turns towards something, unless it is right above him.</summary>
        void Face(double x) { if (Math.Abs(x) > 34) Facing = x > 0 ? 1 : -1; }
        const double Eyes = 98, Ahead = 6;
        void LookAt(BrainIn i)
        {
            if (Gaze == Gaze.None) { GazeX = GazeY = Lean = 0; Look = null; return; }
            double x = Gaze == Gaze.Window ? i.WindowX : i.CursorX, up = (Gaze == Gaze.Window ? Eyes + 60 : i.CursorY) - Eyes; if (Clip == "curious") Face(x - Facing * Ahead);
            x -= Facing * Ahead; GazeX = Math.Tanh(x / 90); GazeY = Math.Tanh(-up / 90); Lean = 0; if (Clip != "attention" && Clip != "curious") { Look = null; return; }
            // near the cursor, or glancing at it, his whole head goes
            double angle = Math.Atan2(up, Math.Max(.5, Math.Abs(x))) * 180 / Math.PI; Look = Math.Abs(x) < 30 && Math.Abs(up) < 30 ? null : LookFor(angle, Look);
            Lean = Look == "look_up" ? (75 - angle) * .2 : Look == "look_upish" ? (40 - angle) * .35 : Look == "look_down" ? (-45 - angle) * .15 : 0;
        }
        /// <summary>Which way to look, from the angle to the cursor in degrees (up is positive). Sticks a little, so he does not flicker between two looks.</summary>
        static string LookFor(double angle, string now)
        {
            double up = now == "look_up" ? 52 : 60, ish = now == "look_upish" || now == "look_up" ? 18 : 25, down = now == "look_down" ? -22 : -30;
            return angle >= up ? "look_up" : angle >= ish ? "look_upish" : angle <= down ? "look_down" : null;
        }
        void PlaceFountain()
        {
            if (Clip == "sprayed" && ClipTime < .1) FountainSide = -Facing; else if (Clip == "drink" && !Fountain && ClipTime < .1) FountainSide = Facing;
            if (Clip == "drink" && Fountain || Clip == "turn" && ClipTime > .34) Facing = FountainSide;
        }

        void Glance(double dt, BrainIn i, bool close)
        {
            if (glanceT > 0) { glanceT -= dt; return; }
            glanceIn -= dt;
            if (close) { glanceIn = Math.Max(glanceIn, 5); return; }
            if (glanceIn <= 0 && i.CursorLeaving) { glanceT = Between(1.1, 2.9); glanceIn = Between(20, 60); }
        }

        void AdvanceWater()
        {
            if (water == Water.Droopy && waterT >= DroopSeconds) Go(Water.Sprayed);
            else if (water == Water.Sprayed && waterT >= Length("sprayed")) Go(Water.Shake);
            else if (water == Water.Shake && waterT >= Length("shake")) Go(Water.Turn);
            else if (water == Water.Turn && waterT >= Length("turn")) Go(Water.Drink);
            else if (water == Water.Happy && waterT >= Length("drink")) { water = Water.None; DrinkFinished(); }
            else if (water == Water.Leave && waterT >= 1.2) water = Water.None;
        }

        string Choose(double dt, BrainIn i, bool close)
        {
            if (way != Way.None) X = Math.Max(i.FloorLeft, Math.Min(i.FloorRight, X));
            if (way == Way.In) { wayT += dt; if (wayT <= Length("appear")) return Stop("appear"); way = Way.None; near = 0; Arrived(); }
            if (way != Way.None && !falling) { if (way == Way.Out) { wayT += dt; if (wayT > Length("disappear")) { way = Way.Gone; Left(); } } return Stop("disappear"); }
            if (i.Dragging) { X = i.DragX; Height = Math.Max(0, i.DragHeight); fall = 0; falling = true; walking = false; return "dragged"; }
            if (falling)
            {
                X = Math.Max(i.FloorLeft, Math.Min(i.FloorRight, X)); fall += 2600 * dt; Height -= fall * dt;
                if (Height > 0) return "falling";
                Height = 0; falling = false; show = "landed"; showT = 0;
            }
            X = Math.Max(i.FloorLeft, Math.Min(i.FloorRight, X));

            switch (water)
            {
                case Water.Sprayed: return "sprayed";
                case Water.Shake: return "shake";
                case Water.Turn: return "turn";
                case Water.Drink: case Water.Happy: return "drink";
                case Water.Leave: return "refreshed";
            }
            if (i.HoldingItem) return Stop("hold_up");
            if (show == null && shows.Count > 0) { show = shows.Dequeue(); showT = 0; }
            if (show != null) { showT += dt; if (showT <= Length(show)) return Stop(show); show = null; }
            if (i.NoteOut) return Stop("note_out");
            if (i.NeedsYou) return Stop("needs_you");
            if (close) return Stop("attention");
            if (water == Water.Droopy) return Stop("droopy");
            if (i.Focusing) return Stop("work");
            if (idle == "waiting" && i.AgentsBusy && (glanceT > 0 || windowT > 0)) { idleT -= dt; return "curious"; } // without getting up
            if (i.NightOn && IsNight(i.Hour))
            {
                yawnIn -= dt; if (yawnIn <= 0 && alone < SleepAfter) { yawnIn = Between(25, 60); show = "yawn"; showT = 0; return Stop("yawn"); }
                if (alone >= SleepAfter) return Stop("asleep");
            }
            if (glanceT > 0 || windowT > 0) return Stop("curious");
            return near < Linger ? Stop("rest") : Roam(dt, i);
        }
        string Stop(string clip) { walking = false; idle = null; return clip; }

        string Roam(double dt, BrainIn i)
        {
            if (walking)
            {
                double step = i.WalkSpeed * dt, left = walkTo - X;
                if (Math.Abs(left) <= step) { X = walkTo; walking = false; restT = Between(20, 60) / Restless; idleT = Between(3, 7); return "rest"; }
                Facing = Math.Sign(left); X += Facing * step; return "walk";
            }
            restT -= dt; idleT -= dt; seatIn = i.AgentsBusy ? seatIn - dt : 0; if (idle == "waiting" && !i.AgentsBusy) idleT = 0;
            if (idle != null) { if (idleT > 0) return idle; idle = null; idleT = Between(4, 11); return "rest"; }
            // an agent is at work: he sits down to wait for it, gets bored, goes about his own business, and looks in again later (REQ-065)
            if (i.AgentsBusy && seatIn <= 0) { idle = lastIdle = "waiting"; idleT = Length(idle); seatIn = idleT + Between(150, 300); return idle; }
            if (Stunt != null && stuntIn <= 0 && i.Animations) { show = Stunt; showT = 0; return Stop(show); }
            if (restT <= 0 && i.Animations)
            {
                double go = Between(90, 380) * i.WalkSpeed / 40 * (rnd.Next(2) == 0 ? -1 : 1);
                if (X + go < i.FloorLeft || X + go > i.FloorRight) go = -go;
                walkTo = Math.Max(i.FloorLeft, Math.Min(i.FloorRight, X + go)); walking = true; return "rest";
            }
            if (idleT <= 0)
            {
                do idle = Idles[rnd.Next(Idles.Length)]; while (idle == lastIdle);
                lastIdle = idle; idleT = Length(idle); return idle;
            }
            return "rest";
        }
    }
}
