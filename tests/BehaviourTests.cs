using System;
using System.Collections.Generic;
using System.Linq;
using PerchPixies.Core;

public static class CareTests
{
    static readonly DateTime T0 = new DateTime(2026, 12, 23, 9, 0, 0);
    static Care New() { return new Care(new Settings()); }
    // One tick a second of ordinary use, collecting what came up
    static List<Nudge> Use(Care c, double minutes, double idle = 0, bool locked = false)
    { var seen = new List<Nudge>(); for (int i = 0; i < minutes * 60; i++) { c.Tick(1, idle, locked); Nudge n; while ((n = c.Take()) != Nudge.None) seen.Add(n); } return seen; }

    [Covers("REQ-072")] public static void a_stretch_after_60_minutes()
    {
        var c = New(); Check.Is(0, Use(c, 59.9).Count, "nothing before the hour");
        Check.True(Use(c, 0.2).SequenceEqual(new[] { Nudge.Stretch }), "one stretch at the hour"); Check.Is(0, Use(c, 20).Count, "not again straight away");
    }
    [Covers("REQ-073")] public static void droopy_after_90_minutes()
    { var c = New(); var s = Use(c, 90.1); Check.Is(1, s.Count(n => n == Nudge.Water), "one water nudge at 90 minutes"); }
    [Covers("REQ-076 REQ-077")] public static void a_drink_restarts_the_count()
    { var c = New(); Use(c, 80); c.HadDrink(); Check.Is(0, Use(c, 89).Count(n => n == Nudge.Water), "count restarted"); Check.Is(1, Use(c, 2).Count(n => n == Nudge.Water), "90 minutes after the drink"); }
    [Covers("REQ-073 REQ-076")] public static void water_waits_for_the_fountain_click()
    { var c = New(); Use(c, 90.1); Check.Is(0, Use(c, 300).Count(n => n == Nudge.Water), "never doubles up while waiting"); }
    [Covers("REQ-078")] public static void a_stretch_restarts_the_count()
    { var c = New(); Use(c, 50); c.HadStretch(); Check.Is(0, Use(c, 59).Count(n => n == Nudge.Stretch), "restarted"); }
    [Covers("REQ-079")] public static void counts_pause_when_locked_or_unused()
    {
        var c = New(); Use(c, 59); Check.Is(0, Use(c, 60, 0, true).Count, "locked"); Check.Is(0, Use(c, 60, 400).Count, "unused for over 5 minutes");
        Check.Is(1, Use(c, 1.1).Count, "carries on where it was");
        var d = New(); Check.Is(1, Use(d, 61, 200).Count, "a short pause still counts as use");
    }
    [Covers("REQ-079.1")] public static void a_restart_keeps_the_count()
    {
        var t = new DateTime(2030, 1, 1, 9, 0, 0); var c = New(); Use(c, 80); c.Remember(t); var d = new Care(c.S); d.Resume(t.AddMinutes(20)); Check.Is(1, Use(d, 11).Count(n => n == Nudge.Water), "80 minutes before the restart and 10 after it");
        var late = new Care(c.S); late.Resume(t.AddHours(5)); Check.Is(0, Use(late, 11).Count, "a new day starts afresh"); var odd = New(); odd.S.CountedAt = "nonsense"; odd.S.WaterSoFar = 9999; odd.Resume(t); Check.Is(0, Use(odd, 11).Count, "an unreadable time is no time");
    }
    [Covers("REQ-070")] public static void focus_lasts_20_minutes()
    { var c = New(); c.StartFocus(); Check.True(c.Focusing, "started"); Check.Is(0, Use(c, 19.9).Count, "quiet"); Check.True(Use(c, 0.2).SequenceEqual(new[] { Nudge.FocusDone }), "done"); Check.True(!c.Focusing, "ended"); }
    [Covers("REQ-071")] public static void focus_holds_the_others_until_after()
    {
        var c = New(); c.S.StretchMinutes = 5; c.S.WaterMinutes = 6; c.StartFocus();
        Check.Is(0, Use(c, 19).Count, "nothing during focus"); Check.True(Use(c, 1.1).SequenceEqual(new[] { Nudge.FocusDone, Nudge.Stretch, Nudge.Water }), "then one at a time, in order");
    }
    [Covers("REQ-070")] public static void stopping_focus_early_is_quiet()
    { var c = New(); c.StartFocus(); Use(c, 5); c.StopFocus(); Check.True(!c.Focusing, "stopped"); Check.Is(0, Use(c, 20).Count(n => n == Nudge.FocusDone), "no fanfare"); }
    [Covers("REQ-081")] public static void each_reminder_can_be_off()
    {
        var c = New(); c.S.StretchOn = false; Check.True(Use(c, 91).SequenceEqual(new[] { Nudge.Water }), "stretch off, water on");
        var d = New(); d.S.WaterOn = false; Check.True(Use(d, 91).All(n => n == Nudge.Stretch), "water off, stretch on");
    }
    [Covers("REQ-082")] public static void times_can_change()
    { var c = New(); c.S.WaterMinutes = 30; Check.Is(1, Use(c, 30.1).Count(n => n == Nudge.Water), "30 minute water"); Check.Is(20, new Settings().FocusMinutes, "focus default"); Check.Is(60, new Settings().StretchMinutes, "stretch default"); Check.Is(90, new Settings().WaterMinutes, "water default"); }
}

public static class BrainTests
{
    class World
    {
        public Brain B; public BrainIn I = new BrainIn { CursorDistance = 900, Animations = true, FloorLeft = 0, FloorRight = 1500, Hour = 12 };
        public World(int seed = 1) { B = new Brain(new Random(seed)); B.X = 700; }
        public void Run(double seconds, Action each = null, double dt = 0.05) { for (double t = 0; t < seconds; t += dt) { B.Tick(dt, I); if (each != null) each(); } }
    }
    [Covers("REQ-065")] public static void waits_while_someone_works()
    {
        var w = new World(); w.B.Length = c => c == "waiting" ? 30 : 3; w.I.AgentsBusy = true; w.Run(16); Check.Is("waiting", w.B.Clip, "sits down to wait soon after it starts");
        double n = 0, sat = 0; var seen = new HashSet<string>(); w.Run(3600, () => { n++; if (w.B.Clip == "waiting") sat++; seen.Add(w.B.Clip); }); Check.True(sat / n > .05 && sat / n < .25, "looks in now and then, not all day: " + sat / n); Check.True(seen.Contains("walk") && seen.Contains("idle_look"), "and lives his life in between");
        int guard = 0; while (w.B.Clip != "waiting" && guard++ < 9000) w.B.Tick(.05, w.I); w.Run(1); w.B.WindowOpened(); w.Run(.2); Check.Is("curious", w.B.Clip, "looks up"); w.Run(3); Check.Is("waiting", w.B.Clip, "without leaving his seat");
        w.I.AgentsBusy = false; w.Run(.2); Check.True(w.B.Clip != "waiting", "up as soon as it is finished"); w.I.AgentsBusy = true;
        w.I.CursorDistance = 20; w.Run(2); Check.True(w.B.Clip.StartsWith("attention"), "the cursor still gets attention: " + w.B.Clip); w.I.CursorDistance = 900; w.I.NeedsYou = true; w.Run(6); Check.Is("needs_you", w.B.Clip, "a question comes first"); w.I.NeedsYou = false;
        w.I.AgentsBusy = false; seen.Clear(); w.Run(300, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("walk"), "gets up afterwards");
    }
    [Covers("REQ-064.1")] public static void the_showpiece_comes_once_or_twice_an_hour()
    {
        var w = new World(4); w.B.Stunt = "charge"; w.B.Length = c => c == "charge" ? 10 : 3; var at = new List<double>(); double t = 0; string was = ""; w.Run(4 * 3600, () => { t += .05; if (w.B.Clip == "charge" && was != "charge") at.Add(t); was = w.B.Clip; });
        Check.True(at.Count >= 5 && at.Count <= 9, "in four hours: " + at.Count); Check.True(at[0] > 590 && at[0] < 1300, "not straight away"); for (int k = 1; k < at.Count; k++) Check.True(at[k] - at[k - 1] > 1490, "well apart");
        var v = new World(); v.B.Stunt = "charge"; v.I.Animations = false; v.Run(4000, () => Check.True(v.B.Clip != "charge", "not with animations off")); var plain = new World(); plain.Run(4000, () => Check.True(plain.B.Clip != "charge", "only for who has one"));
    }
    [Covers("REQ-061 REQ-064.1")] public static void a_finished_agent_sometimes_gets_the_showpiece()
    {
        int big = 0, small = 0; for (int seed = 0; seed < 60; seed++) { var w = new World(seed); w.B.Stunt = "charge"; w.Run(1); w.B.AgentFinished(false); w.Run(.2); if (w.B.Clip == "charge") big++; else if (w.B.Clip == "all_done") small++; } Check.Is(60, big + small, "always one of the two"); Check.True(big >= 10 && big <= 32, "about one in three: " + big);
        for (int seed = 0; seed < 30; seed++) { var w = new World(seed); w.B.Stunt = "charge"; w.Run(1); w.B.AgentFinished(true); w.Run(.2); Check.Is("all_done", w.B.Clip, "never while focusing"); w.B.Show("charge"); w.Run(12); w.B.AgentFinished(false); w.Run(.2); Check.Is("all_done", w.B.Clip, "nor right after the last one"); }
    }
    [Covers("REQ-002")] public static void walks_sometimes_and_rests_between()
    {
        var w = new World(); double walking = 0, total = 0, lo = 1e9, hi = -1; int starts = 0; bool was = false;
        w.Run(600, () => { total++; bool now = w.B.Clip == "walk"; if (now) walking++; if (now && !was) starts++; was = now; lo = Math.Min(lo, w.B.X); hi = Math.Max(hi, w.B.X); });
        Check.True(starts >= 3 && starts <= 40, "several walks in 10 minutes, got " + starts); Check.True(walking / total < 0.5, "rests more than it walks");
        Check.True(lo >= 0 && hi <= 1500, "stays on the taskbar"); Check.True(hi - lo > 100, "really goes somewhere");
    }
    [Covers("REQ-003")] public static void stops_walking_near_the_cursor_and_for_2_seconds_after()
    {
        var w = new World(); w.Run(120, () => { }); int guard = 0; while (w.B.Clip != "walk" && guard++ < 9000) w.B.Tick(0.05, w.I);
        Check.Is("walk", w.B.Clip, "found a walk"); double x = w.B.X; w.I.CursorDistance = 100; w.B.Tick(0.05, w.I);
        Check.True(w.B.Clip != "walk", "stops at once"); w.Run(3, () => Check.Is(x, w.B.X, "stands still"));
        w.I.CursorDistance = 900; w.Run(1.9, () => Check.True(w.B.Clip != "walk", "still waiting"));
    }
    [Covers("REQ-020.1")] public static void stands_to_attention_and_watches_when_close()
    { var w = new World(); w.I.CursorDistance = 139; w.Run(0.1); w.Run(10, () => { Check.Is(Gaze.Cursor, w.B.Gaze, "eyes on the cursor the whole time"); Check.Is("attention", w.B.Clip, "to attention"); }); }
    /// Cursor at an angle from his eyes, near enough to be watched
    static void Aim(World w, double degrees, double side = 1) { double a = degrees * Math.PI / 180; w.I.CursorDistance = 50; w.I.CursorX = side * (6 + 200 * Math.Cos(a)); w.I.CursorY = 98 + 200 * Math.Sin(a); w.Run(.2); }
    [Covers("REQ-020.1")] public static void looks_far_up_and_down()
    {
        var w = new World(); Aim(w, 85); Check.Is("look_up", w.B.Look, "cursor above"); Check.True(w.B.GazeY < -.8, "eyes up"); Aim(w, 56); Check.Is("look_up", w.B.Look, "no flicker at the edge"); Aim(w, 40); Check.Is("look_upish", w.B.Look, "above and to the side"); Aim(w, 56); Check.Is("look_upish", w.B.Look, "no flicker coming back");
        Aim(w, 0); Check.Is(null, w.B.Look, "level"); Check.True(w.B.GazeX > .8, "straight ahead"); Aim(w, -50); Check.Is("look_down", w.B.Look, "below"); w.I.CursorX = 6; w.I.CursorY = 98; w.Run(.2); Check.Is(null, w.B.Look, "on his nose"); w.I.CursorDistance = 900; w.Run(5); Check.True(w.B.Look == null && w.B.GazeY == 0 && w.B.Lean == 0, "looks away again");
    }
    [Covers("REQ-020.1")] public static void turns_to_face_the_cursor()
    {
        var w = new World(); Aim(w, 0, -1); Check.Is(-1, w.B.Facing, "to the left"); Check.True(w.B.GazeX < -.8, "and so do his eyes"); w.I.CursorX = 20; w.Run(.2); Check.Is(-1, w.B.Facing, "does not dither right above him"); Aim(w, 0); Check.Is(1, w.B.Facing, "to the right");
        w.I.Dragging = true; w.I.CursorX = -200; w.Run(.2); Check.Is(1, w.B.Facing, "not while carried");
    }
    [Covers("REQ-020.3")] public static void turns_to_a_new_window()
    { var w = new World(); w.I.WindowX = -600; w.B.WindowOpened(); w.Run(.3); Check.Is("curious", w.B.Clip, "curious"); Check.Is(-1, w.B.Facing, "looks that way"); Check.True(w.B.GazeX < -.9 && w.B.GazeY < 0, "eyes there, and up a little"); }
    [Covers("REQ-074")] public static void the_fountain_starts_behind_and_ends_in_front()
    {
        var w = new World(); int side = 0, before = w.B.Facing; w.B.Perform(Nudge.Water); w.Run(320, () => { if (w.B.Clip == "sprayed") { side = w.B.FountainSide; Check.Is(-before, side, "behind him"); Check.Is(before, w.B.Facing, "back turned"); } });
        Check.True(side != 0, "sprayed"); w.I.CursorDistance = 40; w.I.CursorX = -side * 200; w.Run(2, () => Check.Is(side, w.B.Facing, "turned to it, whatever the cursor does"));
        var v = new World(); v.B.HappyDrink(); v.Run(1); Check.Is(v.B.Facing, v.B.FountainSide, "asked for: in front at once");
    }
    [Covers("REQ-020")] public static void minds_its_own_business_when_far()
    { var w = new World(3); double looking = 0, n = 0; w.Run(300, () => { n++; if (w.B.Gaze == Gaze.Cursor) looking++; }); Check.Is(0.0, looking, "a still, distant cursor is never followed"); }
    [Covers("REQ-020.2")] public static void curious_glances_as_the_cursor_leaves()
    {
        var w = new World(); w.I.CursorLeaving = true; var at = new List<double>(); var len = new List<double>(); double t = 0, began = -1;
        w.Run(600, () => { t += 0.05; bool g = w.B.Gaze == Gaze.Cursor; if (g && began < 0) { began = t; at.Add(t); } if (!g && began >= 0) { len.Add(t - began); began = -1; } });
        Check.True(at.Count >= 8, "glances happen, got " + at.Count); foreach (var l in len) Check.True(l > 0.9 && l < 3.1, "1 to 3 seconds, got " + l);
        var gaps = at.Zip(at.Skip(1), (a, b) => b - a).ToList(); foreach (var g in gaps) Check.True(g > 19.9 && g < 75, "20 to 60 second gaps, got " + g); Check.True(gaps.Max() - gaps.Min() > 3, "irregular");
    }
    [Covers("REQ-020.3")] public static void looks_at_a_new_window_but_not_too_often()
    {
        var w = new World(); w.B.WindowOpened(); double t = 0, first = -1; w.Run(1, () => { t += 0.05; if (first < 0 && w.B.Gaze == Gaze.Window) first = t; }); Check.True(first > 0, "looks within a second");
        w.Run(5); int again = 0; w.Run(20, () => { w.B.WindowOpened(); if (w.B.Gaze == Gaze.Window) again++; }); Check.Is(0, again, "not again within 30 seconds");
        w.Run(6); w.B.WindowOpened(); bool ok = false; w.Run(1, () => ok |= w.B.Gaze == Gaze.Window); Check.True(ok, "again after 30 seconds");
    }
    [Covers("REQ-021")] public static void hover_reacts_at_once()
    { var w = new World(); w.Run(5); w.I.CursorDistance = 0; w.I.Hover = true; w.B.Tick(0.05, w.I); Check.True(w.B.HoverLift > 0, "reacts on the very next tick"); }
    [Covers("REQ-022")] public static void a_click_gets_a_reaction()
    { var w = new World(); w.I.CursorDistance = 0; w.I.Hover = true; w.B.Tick(0.05, w.I); w.B.Clicked(); w.B.Tick(0.05, w.I); Check.Is("clicked", w.B.Clip, "click reaction"); w.Run(2); Check.Is("attention", w.B.Clip, "then back to attention"); }
    [Covers("REQ-023")] public static void sits_and_does_push_ups()
    { var w = new World(); var seen = new HashSet<string>(); w.Run(1800, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("idle_sit"), "sits"); Check.True(seen.Contains("idle_pushups"), "push-ups"); }
    [Covers("REQ-023")] public static void idles_vary_and_never_repeat()
    {
        var w = new World(); var order = new List<string>(); string last = ""; w.Run(900, () => { if (w.B.Clip != last) { last = w.B.Clip; if (last.StartsWith("idle_")) order.Add(last); } });
        Check.True(order.Distinct().Count() >= 3, "at least three kinds"); for (int i = 1; i < order.Count; i++) Check.True(order[i] != order[i - 1], "never twice in a row");
    }
    [Covers("REQ-024")] public static void no_walking_when_windows_animations_are_off()
    { var w = new World(); w.I.Animations = false; double x = w.B.X; var clips = new HashSet<string>(); w.Run(600, () => { Check.Is(x, w.B.X, "never travels"); Check.True(w.B.Still, "poses are held"); clips.Add(w.B.Clip); }); Check.True(clips.Count > 1, "still changes pose"); Check.True(!clips.Contains("walk"), "no walk"); }

    [Covers("REQ-074 REQ-075 REQ-076")] public static void the_whole_water_scene()
    {
        var w = new World(); var seen = new List<string>(); Action note = () => { if (seen.Count == 0 || seen.Last() != w.B.Clip) seen.Add(w.B.Clip); };
        w.B.Perform(Nudge.Water); w.Run(299, () => { note(); Check.True(!w.B.Fountain, "no fountain in the first 5 minutes"); }); Check.True(seen.Contains("droopy"), "droopy first");
        seen.Clear(); w.Run(30, note); Check.True(w.B.Fountain, "fountain is showing");
        Check.True(string.Join(",", seen).EndsWith("sprayed,shake,turn,drink"), "sprayed, shakes, turns, drinks; got " + string.Join(",", seen));
        w.I.CursorDistance = 50; w.Run(600, () => Check.Is("drink", w.B.Clip, "keeps drinking, even with the cursor close"));
        bool restarted = false; w.B.DrinkFinished += () => restarted = true; w.B.FountainClicked(); w.Run(0.1); Check.True(restarted, "water count restarts"); w.Run(3); Check.True(!w.B.Fountain, "fountain gone"); Check.True(w.B.Clip != "drink", "stops drinking");
    }
    [Covers("REQ-077")] public static void had_a_drink_skips_the_droop()
    { var w = new World(); var seen = new HashSet<string>(); w.B.HappyDrink(); w.Run(8, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("drink"), "drinks"); Check.True(!seen.Contains("droopy") && !seen.Contains("sprayed") && !seen.Contains("shake"), "no droop, spray or shake"); Check.True(w.B.Clip != "drink", "and stops by itself"); }
    [Covers("REQ-077")] public static void had_a_drink_ends_a_droop()
    { var w = new World(); w.B.Perform(Nudge.Water); w.Run(5); w.B.HappyDrink(); w.Run(10); Check.True(w.B.Clip != "droopy", "no longer droopy"); w.Run(400, () => Check.True(!w.B.Fountain, "no fountain later")); }
    [Covers("REQ-072 REQ-078")] public static void stretches_big()
    { var w = new World(); w.B.Perform(Nudge.Stretch); w.Run(0.2); Check.Is("stretch", w.B.Clip, "stretching"); w.Run(8); Check.True(w.B.Clip != "stretch", "ends"); }
    [Covers("REQ-070")] public static void works_during_focus()
    { var w = new World(); w.I.Focusing = true; w.Run(2); w.Run(60, () => Check.Is("work", w.B.Clip, "head down")); w.I.Focusing = false; w.B.Perform(Nudge.FocusDone); w.Run(0.2); Check.Is("focus_done", w.B.Clip, "shows it is done"); }
    [Covers("REQ-061")] public static void a_short_all_done()
    { var w = new World(); w.B.AllDone(); w.Run(0.2); Check.Is("all_done", w.B.Clip, "celebrates"); w.Run(5); Check.True(w.B.Clip != "all_done", "short"); }
    [Covers("REQ-052")] public static void holds_the_note_out_until_answered()
    { var w = new World(); w.I.NoteOut = true; w.Run(1); w.Run(600, () => Check.Is("note_out", w.B.Clip, "keeps holding it")); w.I.NoteOut = false; w.Run(0.2); Check.True(w.B.Clip != "note_out", "puts it away"); }
    [Covers("REQ-043")] public static void holds_up_the_selected_item()
    { var w = new World(); w.I.HoldingItem = true; w.Run(0.1); Check.Is("hold_up", w.B.Clip, "holds it up"); }
    [Covers("REQ-080")] public static void yawns_and_curls_up_at_night()
    {
        var w = new World(); w.I.Hour = 23; var seen = new HashSet<string>(); w.Run(900, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("yawn"), "yawns"); Check.True(seen.Contains("asleep"), "sleeps when left alone");
        var d = new World(); seen.Clear(); d.Run(900, () => seen.Add(d.B.Clip)); Check.True(!seen.Contains("yawn") && !seen.Contains("asleep"), "never by day"); Check.True(Brain.IsNight(22) && Brain.IsNight(5) && !Brain.IsNight(6) && !Brain.IsNight(21), "10 pm to 6 am");
    }
    [Covers("REQ-007")] public static void drag_and_drop()
    { var w = new World(); w.I.Dragging = true; w.I.DragX = 1100; w.I.DragHeight = 300; w.Run(0.1); Check.Is(1100.0, w.B.X, "stays with the cursor"); Check.Is(300.0, w.B.Height, "in the air"); w.I.Dragging = false; w.Run(3); Check.Is(0.0, w.B.Height, "back on the taskbar"); Check.Near(1100, w.B.X, 0.01, "where it was let go"); }
    [Covers("REQ-007 REQ-001")] public static void dropped_past_the_edge_lands_inside()
    { var w = new World(); w.I.Dragging = true; w.I.DragX = 2100; w.I.DragHeight = 50; w.Run(0.1); w.I.Dragging = false; w.Run(3); Check.True(w.B.X <= 1500, "inside the taskbar"); }
    [Covers("REQ-027")] public static void the_mane_shows_the_mood()
    { var w = new World(); w.Run(2); double rest = w.B.ManeLift; w.B.Perform(Nudge.Water); w.Run(5); Check.True(w.B.ManeLift < rest - 0.3, "droops when thirsty"); var v = new World(); v.I.NeedsYou = true; v.Run(3); Check.True(v.B.ManeLift > rest + 0.2, "lifts when it wants attention"); }
}

/// The reminders, the pouch, the sessions and the brain together, joined the way the program joins them.
public static class WaitingTests
{
    class Desk : IDisposable
    {
        readonly string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-wait-" + Guid.NewGuid().ToString("N") + ".json");
        public Settings S = new Settings(); public Pouch P; public Waiting W; public Brain B = new Brain(new Random(1)) { X = 700 }; public DateTime Now = new DateTime(2026, 12, 23, 9, 0, 0); public bool Hidden, On, Moving, Locked;
        public BrainIn I = new BrainIn { CursorDistance = 900, Animations = true, FloorLeft = 0, FloorRight = 1500, Hour = 12 }; public List<string> Clips = new List<string>(), Said = new List<string>(); public List<Nudge> Acted = new List<Nudge>();
        public Desk() { P = new Pouch(file); W = new Waiting(S, P, new DayPlan(S, file + ".today")); B.DrinkFinished += W.HadDrink; }
        public void Run(double seconds)
        {
            for (int n = 0; n < seconds; n++)
            {
                Now = Now.AddSeconds(1); W.Beat(1, 0, Locked, Now); I.Focusing = W.Focusing; if (!W.Thirsty && B.Thirsty && !B.Fountain) B.ForgetWater();
                if (Hidden) { W.Hide(); B.Tick(0, I); continue; }
                for (int k = 0; k < 10; k++)
                {
                    I.CursorDistance = On ? 0 : 900; I.Hover = On; string s = W.Looked(On, Moving); if (s != "") Said.Add(s); I.NeedsYou = W.NeedsYou; I.NoteOut = W.Held != null;
                    var a = W.Next(!B.Busy, Now); if (a != Nudge.None) { Acted.Add(a); B.Perform(a); } B.Tick(.1, I); if (Clips.Count == 0 || Clips.Last() != B.Clip) Clips.Add(B.Clip);
                }
            }
        }
        public void Hook(string e, string project = "demo") { W.Heard(e + "|C:\\a\\" + project + "|" + project, Now); }
        public List<Symbol> Symbols() { var seen = new List<Symbol>(); for (double t = 0; t < 12; t += .1) { var s = W.SymbolAt(t); if (seen.Count == 0 || seen.Last() != s) seen.Add(s); } return seen; }
        public void Dispose() { foreach (var f in new[] { file, file + ".today", file + ".plan", file + ".ticks" }) System.IO.File.Delete(f); }
        /// A planner's file for today: made-up tasks a, b, c... of one hour each.
        public void Plan(string date, params string[] ids)
        {
            S.TasksFile = file + ".plan"; var rows = ids.Select(i => "{\"id\":\"" + i[0] + "\",\"title\":\"made up " + i[0] + "\",\"hours\":1,\"link\":\"" + (i.Contains("!") ? "https://example.com" : "claude://code/new?q=x") + "\"" + (i.Contains("~") ? ",\"quiet\":[[\"09:00\",\"17:00\"]]" : "") + "}");
            System.IO.File.WriteAllText(S.TasksFile, "{\"date\":\"" + date + "\",\"done_file\":" + new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(file + ".ticks") + ",\"tasks\":[" + string.Join(",", rows) + "]}");
        }
        public string Ticks { get { return System.IO.File.Exists(file + ".ticks") ? System.IO.File.ReadAllText(file + ".ticks") : ""; } set { System.IO.File.WriteAllText(file + ".ticks", value); } }
        public void Restart() { W = new Waiting(S, P, new DayPlan(S, file + ".today")); }
        /// Answers every task that comes up until the time given; says what came and when.
        public string Day(int hour, string say) { var came = new List<string>(); while (Now.Hour < hour) { Run(60); if (Task != null) { came.Add(Task + Now.ToString("HH:mm")); Answer(say); } } return string.Join(" ", came); }
        /// The letter of the task held out, or the text of the thought, or null.
        public string Task { get { return W.Held != null && W.Held.About is PlanTask ? ((PlanTask)W.Held.About).Id : null; } } public string Out { get { return W.Held != null && W.Held.About is Thought ? W.Held.Text : null; } }
        /// Clicks a button on the card that is held out.
        public void Answer(string say) { W.Answer(W.Held, W.Held.InHand.Single(a => a.Say == say), Now); }
        public string Names { get { return string.Join(",", W.Tasks(Now).Select(t => t.Name)); } }
        public string Tasks { get { return string.Concat(W.Tasks(Now).Select(t => ((PlanTask)t.About).Id)); } }
    }

    [Covers("REQ-060 REQ-062")] public static void waves_until_looked_at()
    {
        using (var d = new Desk())
        {
            d.Hook("Notification"); d.Run(60); Check.Is("needs_you", d.B.Clip, "waves"); Check.Is(0, d.Said.Count, "keeps the name for when it is looked at");
            d.On = d.Moving = true; d.Run(1); Check.Is("demo needs you", string.Join(",", d.Said), "names the project once"); d.On = false; d.Run(4); Check.True(d.B.Clip != "needs_you", "then stops");
        }
    }
    [Covers("REQ-060 REQ-062")] public static void waves_even_with_the_cursor_left_lying_on_it()
    {
        using (var d = new Desk())
        {
            d.On = true; d.Run(5); d.Hook("Notification"); d.Clips.Clear(); d.Run(30); Check.Is("needs_you", string.Join(",", d.Clips), "waves the whole time"); Check.Is(0, d.Said.Count, "nobody is looking yet");
            d.Moving = true; d.Run(1); Check.Is("demo needs you", string.Join(",", d.Said), "the cursor moves: says who"); d.Run(3); Check.Is("attention", d.B.Clip, "and stops waving");
        }
    }
    [Covers("REQ-006 REQ-060")] public static void a_wave_outlasts_a_full_screen_window()
    { using (var d = new Desk()) { d.On = d.Moving = true; d.Run(3); d.Hidden = true; d.Run(2); d.Hook("Notification"); d.Run(60); d.On = d.Moving = false; d.Hidden = false; d.Run(2); Check.Is("needs_you", d.B.Clip, "still wants an answer afterwards"); } }
    [Covers("REQ-081 REQ-060")] public static void turning_the_agents_off_stops_the_wave()
    { using (var d = new Desk()) { d.Hook("UserPromptSubmit", "two"); d.Hook("Notification"); d.Run(3); d.S.ClaudeOn = false; d.Run(2); Check.True(d.B.Clip != "needs_you" && !d.W.AgentsBusy(d.Now), "quiet at once"); } }
    const string Today = "2026-12-23";
    static Desk Quiet() { var d = new Desk(); d.S.WaterOn = d.S.StretchOn = false; return d; }
    static double[] Gaps(string came) { var t = came.Split(' ').Select(c => TimeSpan.Parse(c.Substring(1)).TotalMinutes).ToList(); return t.Skip(1).Select((x, n) => x - t[n]).ToArray(); }
    [Covers("REQ-090")] public static void tasks_are_spread_over_the_day_best_first()
    {
        using (var d = Quiet()) { d.Plan(Today, "a", "b", "c", "d", "e"); string came = d.Day(20, "Not today"); Check.Is("abcde", new string(came.Where(char.IsLetter).ToArray()), "in order, once each: " + came); Check.True(came.StartsWith("a09:0") && Gaps(came).All(g => g >= 120 && g <= 150), "evenly spread: " + came); }
        using (var d = Quiet()) { d.Now = d.Now.AddHours(8); d.Plan(Today, "a", "b", "c", "d", "e"); string came = d.Day(20, "Not today"); Check.True(Gaps(came).All(g => g >= 45) && came.StartsWith("a17:0"), "a late start does not crowd them: " + came); d.Run(3600); Check.True(d.Task == null, "nothing after hours"); }
    }
    [Covers("REQ-091 REQ-092")] public static void each_answer_to_a_task_counts()
    {
        using (var d = Quiet())
        {
            d.Plan(Today, "a", "b", "c"); d.Run(10); Check.Is("a", d.Task, "first"); Check.Is("note_out", d.B.Clip, "held out"); d.Answer("Later"); Check.Is("bca", d.Tasks, "later: goes to the back");
            while (d.Task == null) d.Run(60); Check.Is("b", d.Task, "the next"); d.Answer("Done"); Check.Is("{\"item_id\":\"b\",\"date\":\"2026-12-23\",\"done\":true}\n", d.Ticks, "ticked off in the planner"); Check.Is("ca", d.Tasks, "gone");
            d.Restart(); d.Run(10); Check.Is("ca", d.Tasks, "remembered after a restart"); Check.True(d.Task == null, "and not asked again at once"); d.W.Answer(d.W.Tasks(d.Now)[0], d.W.Tasks(d.Now)[0].InMenu[0], d.Now); var from = d.Now; while (d.Task == null) d.Run(60); Check.Is("a", d.Task, "started from the menu, so not suggested"); Check.True((d.Now - from).TotalMinutes >= 60, "left in peace while it is done");
        }
    }
    [Covers("REQ-092")] public static void a_tick_in_the_planner_puts_the_task_away()
    {
        using (var d = Quiet())
        {
            d.Plan(Today, "a", "b"); d.Run(10); d.Ticks = "not json\n{\"item_id\":\"b\",\"date\":\"2026-12-22\",\"done\":true}\n{\"item_id\":\"a\",\"date\":\"2026-12-23\",\"done\":true}\n"; d.Run(8); Check.Is("b", d.Task, "a was ticked there, b only yesterday");
            d.Plan("2026-12-22", "a", "b"); System.IO.File.SetLastWriteTimeUtc(d.S.TasksFile, DateTime.UtcNow.AddMinutes(1)); d.Run(8); Check.True(d.Task == null && d.Tasks == "", "yesterday's plan is ignored"); System.IO.File.WriteAllText(d.S.TasksFile, "{half"); System.IO.File.SetLastWriteTimeUtc(d.S.TasksFile, DateTime.UtcNow.AddMinutes(2)); d.Run(8); Check.True(d.Task == null, "a damaged file does no harm");
        }
    }
    [Covers("REQ-093 REQ-071 REQ-081")] public static void tasks_wait_for_a_good_moment()
    {
        using (var d = Quiet()) { d.Plan(Today, "a", "b"); d.W.StartFocus(); d.Run(600); Check.True(d.Task == null, "not while focusing"); d.W.StopFocus(); d.Run(10); Check.Is("a", d.Task, "afterwards"); d.Run(601); Check.True(d.Task == null, "unanswered: makes way"); Check.Is("ba", d.Tasks, "and comes back later"); }
        using (var d = Quiet()) { d.Plan(Today, "a"); d.Locked = true; d.Run(60); Check.True(d.Task == null, "not to an empty chair"); d.Locked = false; d.Run(10); Check.True(d.Task != null, "on coming back"); d.Hidden = true; d.Run(5); Check.True(d.Task == null && d.Symbols().Contains(Symbol.Bell), "hidden: a bell"); d.Hidden = false; d.Run(3); Check.True(d.Task != null, "and out again"); d.S.TasksOn = false; d.Run(2); Check.True(d.Task == null, "turned off"); }
        using (var d = Quiet()) { d.Plan(Today, "a~", "b"); string came = d.Day(20, "Not today"); Check.True(came.StartsWith("b09:0") && came.Contains("a17:0"), "each task keeps its quiet hours: " + came); }
        using (var d = Quiet()) { d.P.Add("made up", d.Now, d.Now.AddMinutes(1), 0); d.Plan(Today, "a"); d.Run(70); Check.True(d.Task != null && d.Out == null, "one thing in hand"); d.Answer("Later"); d.Run(5); Check.True(d.Out != null, "then the thought"); }
    }
    [Covers("REQ-095 REQ-096")] public static void a_typed_list_is_suggested_and_carried_over()
    {
        using (var d = Quiet())
        {
            d.W.AddTask("  made up one ", d.Now); d.W.AddTask("made up two", d.Now); d.W.AddTask("   ", d.Now); Check.Is("made up one,made up two", d.Names, "listed as typed"); d.Run(600); Check.True(d.Task == null, "not straight away"); d.Run(2200); Check.Is("Next up: made up one", d.W.Held.Says(d.Now), "suggested later"); Check.True(d.W.Held.InHand.All(a => a.Link == null), "nothing to start");
            d.Answer("Done"); d.W.AddTask("made up three", d.Now); d.Restart(); d.Run(10); Check.Is("made up two,made up three", d.Names, "outlasts a restart"); d.W.Answer(d.W.Tasks(d.Now)[1], d.W.Tasks(d.Now)[1].InMenu.Single(a => a.Say == "Not today"), d.Now); Check.Is("made up two", d.Names, "not today");
            d.Now = d.Now.Date.AddDays(1).AddHours(9); d.Run(10); Check.Is("made up two,made up three", d.Names, "what was not done moves on, what was done does not"); d.W.Answer(d.W.Tasks(d.Now)[0], d.W.Tasks(d.Now)[0].InMenu.Single(a => a.Say == "Take it off the list"), d.Now); d.Now = d.Now.AddDays(3); d.Run(10); Check.Is("made up three", d.Names, "taken off for good, the other still there days later");
        }
        using (var d = Quiet()) { d.Plan(Today, "a", "b"); d.Run(10); d.Answer("Later"); d.W.AddTask("made up mine", d.Now); d.Run(10); Check.Is("made up mine,made up b,made up a", d.Names, "beside a planner's file"); d.W.Answer(d.W.Tasks(d.Now)[0], d.W.Tasks(d.Now)[0].InMenu.Single(a => a.Say == "Done"), d.Now); Check.Is("", d.Ticks, "the planner is not told about it"); }
    }
    [Covers("REQ-097")] public static void the_day_ends_with_a_recap()
    {
        using (var d = Quiet())
        {
            d.Plan(Today, "a", "b"); d.W.AddTask("made up mine", d.Now); d.W.AddTask("made up other", d.Now); d.W.Answer(d.W.Tasks(d.Now)[0], d.W.Tasks(d.Now)[0].InMenu.Single(a => a.Say == "Done"), d.Now); d.Ticks = "{\"item_id\":\"a\",\"date\":\"2026-12-23\",\"done\":true}\n";
            d.W.Agenda.Take("one", new List<CalEvent> { new CalEvent { Title = "made up call", Start = d.Now.Date.AddDays(1).AddHours(9.5), End = d.Now.Date.AddDays(1).AddHours(10), Uid = "x" } }); d.Now = d.Now.Date.AddHours(20); d.Locked = true; d.Run(30); Check.True(d.W.Held == null, "not to an empty chair"); d.Locked = false; d.Run(10);
            Check.Is(Nudge.Recap, d.W.Held.Nudge, "the recap"); Check.Is("You got 2 of 4 done today.", d.W.Held.Says(d.Now), "how it went"); Check.Is("Done: made up mine, made up a\nOn to tomorrow: made up other\nStill open: made up b\nTomorrow starts with made up call at 9:30 am", d.W.Held.Small(d.Now), "what, and what is next");
            d.Answer("Thanks"); d.Run(60); Check.True(d.W.Held == null, "once"); d.Restart(); d.Run(60); Check.True(d.W.Held == null, "also after a restart"); Check.Is("You got 2 of 4 done today.", d.W.Recap(d.Now).Says(d.Now), "but still there to ask for");
        }
        using (var d = Quiet()) { d.Now = d.Now.Date.AddHours(20); d.Run(60); Check.True(d.W.Held == null, "nothing on the list, nothing to say"); d.W.AddTask("made up", d.Now); d.S.RecapOn = false; d.Run(60); Check.True(d.W.Held == null, "turned off"); d.S.RecapOn = true; d.Run(5); Check.Is(Nudge.Recap, d.W.Held.Nudge, "turned on"); d.Run(601); Check.True(d.W.Held == null, "unanswered: put away"); d.Run(900); Check.True(d.W.Held == null, "and not brought back"); }
    }
    static CalEvent At(Desk d, double minutes, double lasts = 30, string title = "made up call", string link = null, bool free = false) { var t = d.Now.AddMinutes(minutes); return new CalEvent { Title = title, Start = t, End = t.AddMinutes(lasts), Uid = title, Link = link, Free = free }; }
    [Covers("REQ-100 REQ-101")] public static void says_when_something_is_about_to_start()
    {
        using (var d = Quiet())
        {
            d.W.Agenda.Take("one", new List<CalEvent> { At(d, 20, link: "https://zoom.us/j/1"), At(d, 20.0), At(d, 5000) }); d.W.Agenda.Take("two", new List<CalEvent> { At(d, 20) }); d.Run(9 * 60); Check.True(d.W.Held == null, "not yet"); d.Run(62); Check.Is("made up call starts in 10 minutes", d.W.Held.Says(d.Now), "ten minutes before"); Check.Is("note_out", d.B.Clip, "held out");
            d.Run(240); Check.Is("made up call starts in 6 minutes", d.W.Held.Says(d.Now), "counts down"); Check.Is("9:20 am to 9:50 am", d.W.Held.Small(d.Now), "from when to when"); Check.Is("Join,OK", string.Join(",", d.W.Held.InHand.Select(a => a.Say)), "with the way in"); Check.Is("https://zoom.us/j/1", d.W.Held.InHand[0].Link, "the link"); d.Answer("OK"); d.Run(1200); Check.True(d.W.Held == null, "once, though it is in two calendars");
        }
        using (var d = Quiet()) { d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5) }); d.Run(3); Check.True(d.W.Held != null, "made at the last minute"); d.Run(302); Check.Is("made up call is starting now", d.W.Held.Says(d.Now), "now"); d.Run(200); Check.True(d.W.Held == null, "goes away by itself"); d.Run(60); Check.True(d.W.Held == null, "for good"); }
        using (var d = Quiet()) { var e = At(d, 5); d.W.Agenda.Take("one", new List<CalEvent> { e }); d.Run(3); d.W.Agenda.Take("one", new List<CalEvent>()); d.Run(3); Check.True(d.W.Held == null, "called off"); e.Start = e.Start.AddMinutes(30); d.W.Agenda.Take("one", new List<CalEvent> { e }); d.Run(3); Check.True(d.W.Held == null, "moved"); d.Run(25 * 60); Check.True(d.W.Held != null, "said at its new time"); d.S.CalendarOn = false; d.Run(2); Check.True(d.W.Held == null, "turned off"); }
        using (var d = Quiet()) { d.S.CalendarMinutes = 2; d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5) }); d.Run(170); Check.True(d.W.Held == null, "the time is yours to choose"); d.Run(20); Check.True(d.W.Held != null, "two minutes"); }
    }
    [Covers("REQ-101")] public static void an_event_goes_before_everything_else()
    {
        using (var d = Quiet()) { d.Plan(Today, "a"); d.P.Add("made up thought", d.Now, d.Now.AddSeconds(5), 0); d.W.Agenda.Take("one", new List<CalEvent> { At(d, 11) }); d.Run(20); Check.True(d.W.Held != null && d.W.Held.Nudge != Nudge.Event, "something else is out"); d.Run(60); Check.Is(Nudge.Event, d.W.Held.Nudge, "makes way"); d.Answer("OK"); d.Run(3); Check.Is("made up thought", d.Out, "and comes back"); }
        using (var d = Quiet()) { d.W.StartFocus(); d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5) }); d.Run(5); Check.True(d.W.Held != null, "also during focus"); }
        using (var d = Quiet()) { d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5) }); d.Hidden = true; d.Run(5); Check.True(d.Symbols().Contains(Symbol.Bell), "hidden: a bell"); d.Hidden = false; d.Run(3); Check.True(d.W.Held != null, "and out"); }
        using (var d = Quiet()) { d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5) }); d.W.Beat(1, 0, false, d.Now); Check.Is(Nudge.None, d.W.Next(false, d.Now), "not while he comes or goes"); Check.Is(Nudge.Event, d.W.Next(false, d.Now, true), "but in the middle of a drink he will"); }
    }
    [Covers("REQ-103")] public static void no_task_during_a_meeting()
    {
        using (var d = Quiet()) { d.Plan(Today, "a", "b"); d.W.Agenda.Take("one", new List<CalEvent> { At(d, 5, 30) }); d.Run(3); d.Answer("OK"); d.Run(34 * 60 - 10); Check.True(d.W.Held == null, "not before it or during it"); d.Run(120); Check.Is("a", d.Task, "afterwards"); }
        using (var d = Quiet()) { d.Plan(Today, "a"); d.W.Agenda.Take("one", new List<CalEvent> { At(d, -60, 600, "all afternoon"), At(d, -5, 60, "not really busy", null, true) }); d.Run(5); Check.Is("a", d.Task, "a whole working day, or something that takes no time, is no meeting"); }
    }
    [Covers("REQ-091")] public static void only_links_into_claude_are_kept()
    { using (var d = Quiet()) { d.Plan(Today, "a!", "b"); d.Run(10); Check.True(d.W.Tasks(d.Now)[0].InMenu.All(a => a.Link == null) && d.W.Tasks(d.Now)[1].InMenu[0].Link == "claude://code/new?q=x", "a web address is dropped"); } }
    [Covers("REQ-061")] public static void says_when_a_turn_is_finished()
    { using (var d = new Desk()) { Check.True(!d.W.Heard("UserPromptSubmit|C:\\a\\demo|1", d.Now) && d.W.Heard("Stop|C:\\a\\demo|1", d.Now) && !d.W.Heard("nonsense", d.Now), "only the end of a turn"); } }

    [Covers("REQ-006.1")] public static void each_reminder_has_its_symbol()
    { Check.Is(Symbol.Drop, Waiting.SymbolFor(Nudge.Water), "water"); Check.Is(Symbol.Bell, Waiting.SymbolFor(Nudge.Thought), "timed thought"); Check.Is(Symbol.Stretch, Waiting.SymbolFor(Nudge.Stretch), "stretch"); }
    [Covers("REQ-006.2 REQ-006.3")] public static void hidden_reminders_take_turns_and_come_back_one_at_a_time()
    {
        using (var d = new Desk())
        {
            Check.Is(Symbol.None, d.W.SymbolAt(3), "nothing waiting, no symbol"); d.S.StretchMinutes = 2; d.S.WaterMinutes = 1; d.P.Add("made up", d.Now, d.Now.AddSeconds(90), 0); d.Hidden = true; d.Run(125);
            Check.Is("Drop,Bell,Stretch,Drop", string.Join(",", d.Symbols().Take(4)), "in turn, no doubles"); Check.Is(0, d.Acted.Count, "nothing is acted out while hidden");
            d.S.StretchMinutes = 60; d.Hidden = false; d.Run(30); Check.Is("Water,Thought", string.Join(",", d.Acted), "nothing else while the thought is out"); Check.Is("made up", d.Out, "held out"); d.Answer("Done"); d.Run(10); Check.Is("Water,Thought,Stretch", string.Join(",", d.Acted), "then the last one"); Check.Is(0, d.P.Held.Count, "and the thought is gone");
        }
    }
    [Covers("REQ-006.1 REQ-073")] public static void a_thirsty_pet_shows_its_drop_when_hidden()
    { using (var d = new Desk()) { d.S.WaterMinutes = 1; d.Run(70); Check.Is("droopy", d.B.Clip, "droopy"); d.Hidden = true; d.Run(5); Check.Is(Symbol.Drop, d.W.SymbolAt(0), "the drop"); d.W.HadDrink(); Check.Is(Symbol.None, d.W.SymbolAt(0), "gone after a drink"); } }
    [Covers("REQ-006.4")] public static void symbols_pulse_only_with_animations_on()
    { double a = Waiting.Pulse(0.0, true), b = Waiting.Pulse(0.6, true); Check.True(Math.Abs(a - b) > 0.1, "pulses"); for (double t = 0; t < 3; t += 0.1) Check.Is(1.0, Waiting.Pulse(t, false), "steady"); }

    [Covers("REQ-052 REQ-053 REQ-006.1")] public static void a_note_that_is_out_waits_again_when_hidden()
    {
        using (var d = new Desk())
        {
            d.P.Add("made up", d.Now, d.Now.AddSeconds(5), 0); d.Run(8); Check.Is("note_out", d.B.Clip, "held out"); d.Hidden = true; d.Run(3); Check.True(d.Out == null, "put away"); Check.Is(Symbol.Bell, d.W.SymbolAt(0), "a bell instead");
            d.Hidden = false; d.Run(3); Check.Is("note_out", d.B.Clip, "out again"); d.Answer("10 more minutes"); d.Run(500); Check.True(d.Out == null, "ten minutes of peace"); d.Run(120); Check.True(d.Out != null, "then back"); d.Answer("1 more hour"); d.Run(3500); Check.True(d.Out == null, "an hour of peace");
        }
    }
    [Covers("REQ-052 REQ-055")] public static void a_note_answered_in_the_menu_is_put_away()
    {
        using (var d = new Desk())
        {
            var one = d.P.Add("made up", d.Now, d.Now.AddSeconds(5), 0); d.Run(8); d.P.PutOff(one, d.Now, 10); d.Run(2); Check.True(d.Out == null && d.B.Clip != "note_out", "put off"); d.Run(700); Check.True(d.Out == "made up", "back when due"); d.P.Drop(one); d.Run(2); Check.True(d.Out == null, "let go");
        }
    }
    static string Says(List<Choice> all) { return string.Join("|", all.Select(a => a.Say)); }
    [Covers("REQ-052 REQ-055 REQ-091 REQ-092 REQ-094")] public static void every_card_brings_its_own_words_and_answers()
    {
        using (var d = Quiet())
        {
            d.P.Add("made up", d.Now, d.Now.AddMinutes(1), 60); d.P.Add("no time", d.Now, null, 0); d.Run(65); var c = d.W.Held; Check.Is("made up", c.Text, "the thought"); Check.Is("Done|10 more minutes|1 more hour", Says(c.InHand), "on the bubble"); Check.Is("", c.Small(d.Now), "on time"); Check.True(c.Small(d.Now.AddMinutes(30)).Contains("late"), "and late if it stays");
            var menu = d.W.Thoughts(d.Now); Check.Is("made up|no time", string.Join("|", menu.Select(m => m.Name)), "in the pouch, first due first"); Check.True(menu[0].When != "" && menu[1].When == "" && menu[0].Same(c), "with its time"); Check.Is("Done, let it go|Remind me in 10 minutes|Remind me in 1 hour", Says(menu[1].InMenu), "in the menu");
            d.Plan(Today, "a", "b!"); d.Run(10); var t = d.W.Tasks(d.Now); Check.Is("Next up: made up a", t[0].Text, "the task"); Check.Is("Start|Later|Not today|Done", Says(t[0].InHand), "on the bubble"); Check.Is("Start|Done|Not today", Says(t[0].InMenu), "in the menu"); Check.Is("Later|Not today|Done", Says(t[1].InHand), "nothing to start"); Check.Is("Done", string.Join("|", t[0].InHand.Concat(menu[0].InHand).Where(a => a.Finishes).Select(a => a.Say).Distinct()), "only done is done");
        }
    }
    [Covers("REQ-052 REQ-055")] public static void done_comes_back_next_time_but_let_go_is_gone()
    {
        using (var d = Quiet())
        {
            d.P.Add("made up", d.Now, d.Now.AddMinutes(1), 60); d.Run(65); d.Answer("Done"); d.Run(5); Check.True(d.W.Held == null && d.P.Held.Count == 1, "done for this hour"); d.Run(3600); Check.Is("made up", d.Out, "back the next");
            var c = d.W.Thoughts(d.Now)[0]; d.W.Answer(c, c.InMenu[1], d.Now); Check.True(d.W.Held == null, "put off in the menu: out of his hand at once"); c = d.W.Thoughts(d.Now)[0]; d.W.Answer(c, c.InMenu[0], d.Now); d.Run(8000); Check.True(d.P.Held.Count == 0 && d.W.Held == null, "let go for good");
        }
    }
    [Covers("REQ-071")] public static void focus_holds_reminders_but_not_timed_thoughts()
    {
        using (var d = new Desk())
        {
            d.S.StretchMinutes = 5; d.P.Add("made up", d.Now, d.Now.AddMinutes(3), 0); d.W.StartFocus(); d.Run(4 * 60); Check.Is("Thought", string.Join(",", d.Acted), "a time the user set still counts"); d.Answer("Done"); d.Run(15 * 60); Check.Is(1, d.Acted.Count, "the rest is held"); d.S.StretchMinutes = 60; d.Run(75); Check.Is("Thought,FocusDone,Stretch", string.Join(",", d.Acted), "and comes afterwards");
        }
    }
    [Covers("REQ-074 REQ-076")] public static void clicking_the_fountain_away_restarts_the_count()
    { using (var d = new Desk()) { d.S.WaterMinutes = 10; d.Run(10 * 60 + 320); Check.True(d.B.Fountain, "the fountain came"); d.B.FountainClicked(); Check.True(!d.W.Thirsty, "that counts as a drink"); d.Run(9 * 60); Check.Is(1, d.Acted.Count(a => a == Nudge.Water), "not again yet"); d.Run(80); Check.Is(2, d.Acted.Count(a => a == Nudge.Water), "ten minutes later"); } }
    [Covers("REQ-081")] public static void water_turned_off_and_on_again_still_reminds()
    { using (var d = new Desk()) { d.S.WaterMinutes = 10; d.Run(11 * 60); Check.Is("droopy", d.B.Clip, "thirsty"); d.S.WaterOn = false; d.Run(3); Check.True(d.B.Clip != "droopy" && !d.W.Thirsty, "off at once"); d.S.WaterOn = true; d.Run(10 * 60); Check.Is("droopy", d.B.Clip, "on again: a full count later"); } }
}

public static class FullScreenTests
{
    [Covers("REQ-006 REQ-033")] public static void full_screen_apps_keep_their_own_clicks()
    { var h = new HookLogic { Paused = true }; Check.Is(HookAct.Pass, h.Mouse(0x204, true, false), "press"); Check.Is(HookAct.Pass, h.Mouse(0x205, true, false), "release"); }
    [Covers("REQ-006")] public static void a_press_we_kept_is_still_finished_if_full_screen_starts()
    { var h = new HookLogic(); h.Mouse(0x204, true, false); h.Paused = true; Check.Is(HookAct.Swallow, h.Mouse(0x205, true, false), "its release"); }
}

public static class ComingAndGoingTests
{
    static BrainIn Quiet() { return new BrainIn { CursorDistance = 900, FloorLeft = 0, FloorRight = 1000, Hour = 12, Animations = true }; }
    static void Run(Brain b, BrainIn i, double seconds) { for (double t = 0; t < seconds; t += .05) b.Tick(.05, i); }
    [Covers("REQ-001.1")] public static void comes_in_before_anything_else()
    {
        var b = new Brain(new Random(1)) { X = 5000 }; int arrived = 0; b.Arrived += () => arrived++; b.Arrive(); b.AllDone(); var i = Quiet(); i.CursorDistance = 10; i.Dragging = true;
        Run(b, i, 1); Check.Is("appear", b.Clip, "nothing interrupts it"); Check.True(b.Busy, "reminders hold on"); Check.Near(1000, b.X, .01, "never off the screen"); b.Clicked(); i.Dragging = false; Run(b, i, 2.3); Check.Is(1, arrived, "arrives once"); Check.Is("all_done", b.Clip, "then does what was waiting");
    }
    [Covers("REQ-001.1")] public static void goes_out_once_and_says_when()
    {
        var b = new Brain(new Random(1)) { X = 500 }; int left = 0; b.Left += () => left++; var i = Quiet(); Run(b, i, 1); b.Leave(); Run(b, i, 1); Check.Is("disappear", b.Clip, "on the way out"); Check.Is(0, left, "not gone yet"); b.Leave(); Run(b, i, 3); Check.Is(1, left, "gone, once"); Check.Is("disappear", b.Clip, "stays gone");
        b.Arrive(); Run(b, i, .1); Check.Is("appear", b.Clip, "can come back"); Check.True(!b.Leaving, "no longer leaving");
    }
    [Covers("REQ-001.1")] public static void lands_before_leaving()
    { var b = new Brain(new Random(1)) { X = 500 }; var i = Quiet(); i.Dragging = true; i.DragX = 500; i.DragHeight = 400; Run(b, i, .2); i.Dragging = false; b.Leave(); b.Tick(.05, i); Check.Is("falling", b.Clip, "falls first"); Run(b, i, 1.5); Check.Is("disappear", b.Clip, "then goes"); Check.Near(0, b.Height, .001, "from the ground"); }
}

public static class ClaudeTests
{
    [Covers("REQ-060 REQ-061")] public static void reads_the_hook_events()
    {
        Check.Is(ClaudeState.NeedsYou, ClaudeEvent.Read("Notification|C:\\work\\demo-project|s1").State, "needs an answer");
        Check.Is(ClaudeState.Done, ClaudeEvent.Read("Stop|C:\\work\\demo-project|s1").State, "finished");
        Check.Is(ClaudeState.CarriesOn, ClaudeEvent.Read("UserPromptSubmit|C:\\work\\demo-project|s1").State, "continues");
        Check.True(ClaudeEvent.Read("garbage") == null, "nonsense is ignored"); Check.True(ClaudeEvent.Read("") == null, "empty is ignored");
    }
    [Covers("REQ-062")] public static void shows_only_the_folder_name()
    { Check.Is("demo-project", ClaudeEvent.Read("Stop|C:\\work\\demo-project\\|s1").Project, "folder name only"); Check.Is("demo", ClaudeEvent.Read("Stop|/home/x/demo|s1").Project, "forward slashes too"); }
    [Covers("REQ-060")] public static void several_sessions_at_once()
    {
        var c = new ClaudeWatch(); c.Take(ClaudeEvent.Read("Notification|C:\\a\\one|s1")); c.Take(ClaudeEvent.Read("Notification|C:\\a\\two|s2"));
        c.Take(ClaudeEvent.Read("PostToolUse|C:\\a\\one|s1")); Check.True(c.NeedsYou, "the second still waits"); Check.Is("two needs you", c.Say(), "names the one waiting");
        c.Seen(); Check.True(!c.NeedsYou, "hover settles it");
    }
    [Covers("REQ-065")] public static void knows_who_is_still_working()
    {
        var c = new ClaudeWatch(); Action<string, double> say = (e, t) => c.Take(ClaudeEvent.Read(e), t); Check.True(!c.Busy(0), "nobody at first");
        say("UserPromptSubmit|C:\\a\\one|s1", 0); say("UserPromptSubmit|C:\\a\\two|s2", 5); Check.True(c.Busy(10), "two at work"); say("Stop|C:\\a\\one|s1", 20); Check.True(c.Busy(21), "the other still works"); say("Stop|C:\\a\\two|s2", 30); Check.True(!c.Busy(31), "both finished");
        say("PostToolUse|C:\\a\\one|s1", 40); Check.True(c.Busy(41), "a tool means work"); say("PermissionRequest|C:\\a\\one|s1", 50); Check.True(!c.Busy(51), "waiting for the user is not working"); say("PostToolUse|C:\\a\\one|s1", 60); c.Seen(); Check.True(c.Busy(61), "looking at him changes nothing about the work");
        say("SessionEnd|C:\\a\\one|s1", 70); Check.True(!c.Busy(71), "closed"); say("UserPromptSubmit|C:\\a\\one|s1", 100); Check.True(c.Busy(1000), "long work is still work"); Check.True(!c.Busy(2000), "half an hour of silence means it was stopped");
    }
    [Covers("REQ-065 REQ-060 REQ-061")] public static void understands_hermes()
    {
        var c = new ClaudeWatch(); Action<string> say = e => c.Take(ClaudeEvent.Read(e + "|C:\\a\\demo|h1"), 1);
        say("pre_llm_call"); Check.True(c.Busy(2), "a question starts the work"); say("post_tool_call"); Check.True(c.Busy(2), "still at it"); c.Take(ClaudeEvent.Read("pre_approval_request|C:\\a\\demo|"), 1); Check.True(c.NeedsYou, "wants a yes, and sends no session number"); c.Take(ClaudeEvent.Read("post_approval_response|C:\\a\\demo|"), 1); Check.True(!c.NeedsYou && c.Busy(2), "carries on");
        say("post_llm_call"); say("on_session_end"); Check.True(!c.Busy(2), "finished"); Check.Is("demo is done", c.Say(), "Hermes ends every turn twice; the news survives it"); say("pre_llm_call"); say("on_session_end"); Check.True(!c.Busy(2), "interrupted"); Check.Is("", c.Say(), "with nothing to report");
    }
    [Covers("REQ-062")] public static void says_who_finished()
    { var c = new ClaudeWatch(); c.Take(ClaudeEvent.Read("Stop|C:\\a\\one|s1")); Check.Is("one is done", c.Say(), "finished"); c.Seen(); Check.Is("", c.Say(), "only once"); }
}

public static class PlaceTests
{
    [Covers("NFR-005 REQ-029")] public static void whole_pixels_at_every_scale()
    {
        foreach (int dpi in new[] { 96, 120, 144, 192, 240, 288 }) for (int size = 0; size < Place.Heights.Length; size++)
            { double z; int p = Place.PixelSize(dpi, size, 144, out z); Check.True(p >= 1 && z > 0 && z <= 1.5, "whole pixel at " + dpi); Check.Near(Place.Heights[size] * dpi / 96.0, p * z * 144, p * z * 144 * .001 + .01, "height at " + dpi + " size " + size); }
    }
    static Place Standing(Brain b, int dpi) { var p = new Place(b); p.Measure(new Box(0, 0, 3840, 2160), 2100, dpi, 0, 144); b.X = 1000; return p; }
    [Covers("NFR-005 REQ-004 REQ-022")] public static void a_click_finds_him_at_every_scale()
    {
        foreach (int dpi in new[] { 96, 144, 192, 240 }) foreach (double up in new[] { 0.0, 300 })
        {
            var b = new Brain(new Random(1)); var p = Standing(b, dpi); b.Height = up; int gx = 20, gy = 30, w = 40 * p.Cell, h = 32 * p.Cell; var pic = new int[w * h]; for (int y = 0; y < p.Cell; y++) for (int x = 0; x < p.Cell; x++) pic[(10 * p.Cell + y) * w + 20 * p.Cell + x] = 1; // one art pixel, straight above his feet
            int sx = 1000, sy = (int)(2100 - up) - 20 * p.Cell; Check.True(p.OnPicture(sx, sy, pic, w, h, gx, gy) && p.OnPicture(sx + p.Cell - 1, sy + p.Cell - 1, pic, w, h, gx, gy), "on it at " + dpi); Check.True(!p.OnPicture(sx - 1, sy, pic, w, h, gx, gy) && !p.OnPicture(sx, sy + p.Cell, pic, w, h, gx, gy) && !p.OnPicture(-5000, 9000, pic, w, h, gx, gy), "beside it at " + dpi);
        }
    }
    [Covers("NFR-005 REQ-003")] public static void screen_and_art_units_agree()
    {
        foreach (int dpi in new[] { 96, 144, 192 })
        {
            var b = new Brain(new Random(1)); var p = Standing(b, dpi); b.Height = 40; var s = p.At(30, 98); var u = p.Units(s.X, s.Y); Check.Near(30, u.X, 1e-9, "across"); Check.Near(98, u.Y, 1e-9, "up"); b.Facing = -1; Check.Near(p.At(-4, 150).X, p.Ahead(4, 150).X, 1e-9, "ahead is to the left now");
            var mid = p.At(0, 62); Check.Is(0.0, p.Away((int)mid.X, (int)mid.Y), "on top of him"); Check.Near(500 - 55 * p.Px, p.Away((int)mid.X + 500, (int)Math.Round(mid.Y)), 1, "beside him"); Check.True(p.Left > 0 && p.Right < 3840 && p.Usual > p.Left && p.Usual < p.Right, "room to walk");
        }
    }
    [Covers("REQ-007")] public static void carried_by_where_he_was_grabbed()
    { var b = new Brain(new Random(1)); var p = Standing(b, 144); p.Grab(1012, 2050); var c = p.Carried(1012, 2050); Check.Is(1000.0, c.X, "no jump"); Check.Is(0.0, c.Y, "still on the edge"); c = p.Carried(1212, 1850); Check.Is(1200.0, c.X, "along"); Check.Is(200.0, c.Y, "up"); }
    [Covers("REQ-075 REQ-076")] public static void the_fountain_is_clicked_on_its_own_side()
    {
        var b = new Brain(new Random(1)); var p = Standing(b, 96); var i = new BrainIn { CursorDistance = 900, Animations = true, FloorRight = 3840, Hour = 12 }; Check.True(!p.OnFountain(1000 + (int)(66 * p.Px)), "none yet"); b.Perform(Nudge.Water); for (double t = 0; t < 320; t += .05) b.Tick(.05, i);
        int by = (int)(66 * p.Px) * b.FountainSide; Check.True(b.Fountain && p.OnFountain((int)b.X + by) && !p.OnFountain((int)b.X - by) && !p.OnFountain((int)b.X), "only where it stands"); Check.Is(b.FountainSide, b.Facing, "and he drinks towards it");
    }
    [Covers("NFR-005 REQ-033")] public static void the_list_stays_on_screen()
    {
        var screen = new Box(0, 0, 1920, 1080);
        foreach (var p in new[] { new[] { 5, 5 }, new[] { 1915, 1075 }, new[] { 900, 500 }, new[] { 1915, 5 } })
        { var b = Place.Near(p[0], p[1], 300, 200, screen); Check.True(b.L >= 0 && b.T >= 0 && b.L + b.W <= 1920 && b.T + b.H <= 1080, "inside for " + p[0] + "," + p[1]); }
        var left = Place.Near(-1900, 500, 300, 200, new Box(-1920, 0, 1920, 1080)); Check.True(left.L >= -1920 && left.L + left.W <= 0, "a screen to the left of the main one");
    }
    [Covers("REQ-006")] public static void full_screen_is_the_whole_monitor()
    {
        var mon = new Box(0, 0, 1920, 1080); Check.True(Place.Covers(new Box(0, 0, 1920, 1080), mon), "exact"); Check.True(Place.Covers(new Box(-2, -2, 1924, 1084), mon), "slightly over");
        Check.True(!Place.Covers(new Box(-8, -8, 1936, 1048), mon), "maximised leaves the taskbar"); Check.True(!Place.Covers(new Box(100, 100, 800, 600), mon), "ordinary window");
    }
}

public static class SettingsTests
{
    [Covers("REQ-034 REQ-081 REQ-082")] public static void settings_are_remembered()
    {
        string f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pp-set-" + Guid.NewGuid().ToString("N") + ".json");
        try { var s = Settings.Load(f); s.WaterMinutes = 45; s.StretchOn = false; s.Combo = MouseCombo.CtrlMiddle; s.X = 321; s.Painted = true; s.Save(); var t = Settings.Load(f); Check.Is(45, t.WaterMinutes, "minutes"); Check.Is(false, t.StretchOn, "off"); Check.Is(MouseCombo.CtrlMiddle, t.Combo, "combination"); Check.Is(321.0, t.X, "place"); Check.Is(true, t.Painted, "look");
            System.IO.File.WriteAllText(f, "nonsense"); Check.Is(90, Settings.Load(f).WaterMinutes, "a damaged file gives the usual settings"); }
        finally { System.IO.File.Delete(f); System.IO.File.Delete(f + ".damaged"); }
    }
}
