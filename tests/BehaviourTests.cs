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
        var w = new World(); w.I.AgentsBusy = true; w.Run(3); var seen = new HashSet<string>(); w.Run(300, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("waiting") && !seen.Contains("walk") && !seen.Any(s => s.StartsWith("idle_")), "stays on the seat: " + string.Join(" ", seen));
        w.I.CursorDistance = 20; w.Run(2); Check.True(w.B.Clip.StartsWith("attention"), "the cursor still gets attention: " + w.B.Clip); w.I.CursorDistance = 900; w.B.NeedsYou(true); w.Run(6); Check.Is("needs_you", w.B.Clip, "a question comes first"); w.B.NeedsYou(false);
        w.I.AgentsBusy = false; seen.Clear(); w.Run(300, () => seen.Add(w.B.Clip)); Check.True(seen.Contains("walk"), "gets up afterwards");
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
    [Covers("REQ-060 REQ-062")] public static void waves_until_hovered()
    { var w = new World(); w.B.NeedsYou(true); w.Run(1); w.Run(60, () => Check.Is("needs_you", w.B.Clip, "waves")); w.I.CursorDistance = 0; w.I.Hover = true; w.Run(0.2); w.I.CursorDistance = 900; w.I.Hover = false; w.Run(3); Check.True(w.B.Clip != "needs_you", "stops once hovered"); }
    [Covers("REQ-060")] public static void stops_waving_when_the_session_carries_on()
    { var w = new World(); w.B.NeedsYou(true); w.Run(1); w.B.NeedsYou(false); w.Run(0.2); Check.True(w.B.Clip != "needs_you", "stops"); }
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
    { var w = new World(); w.Run(2); double rest = w.B.ManeLift; w.B.Perform(Nudge.Water); w.Run(5); Check.True(w.B.ManeLift < rest - 0.3, "droops when thirsty"); var v = new World(); v.B.NeedsYou(true); v.Run(3); Check.True(v.B.ManeLift > rest + 0.2, "lifts when it wants attention"); }
}

public static class HiddenTests
{
    [Covers("REQ-006.1")] public static void each_reminder_has_its_symbol()
    { Check.Is(Symbol.Drop, Waiting.SymbolFor(Nudge.Water), "water"); Check.Is(Symbol.Bell, Waiting.SymbolFor(Nudge.Thought), "timed thought"); Check.Is(Symbol.Stretch, Waiting.SymbolFor(Nudge.Stretch), "stretch"); }
    [Covers("REQ-006.2")] public static void symbols_take_turns()
    {
        var w = new Waiting(); w.Add(Nudge.Water); w.Add(Nudge.Thought); w.Add(Nudge.Stretch); w.Add(Nudge.Water);
        var seen = new List<Symbol>(); for (double t = 0; t < 12; t += 0.1) { var s = w.SymbolAt(t); if (seen.Count == 0 || seen.Last() != s) seen.Add(s); }
        Check.True(seen.Take(4).SequenceEqual(new[] { Symbol.Drop, Symbol.Bell, Symbol.Stretch, Symbol.Drop }), "in turn, no doubles; got " + string.Join(",", seen));
        Check.Is(Symbol.None, new Waiting().SymbolAt(3), "nothing waiting, no symbol");
    }
    [Covers("REQ-006.3")] public static void waiting_reminders_come_back_one_at_a_time()
    { var w = new Waiting(); w.Add(Nudge.Water); w.Add(Nudge.Stretch); Check.Is(Nudge.Water, w.Next(), "first"); Check.Is(Nudge.Stretch, w.Next(), "second"); Check.Is(Nudge.None, w.Next(), "then none"); }
    [Covers("REQ-006.4")] public static void symbols_pulse_only_with_animations_on()
    { double a = Waiting.Pulse(0.0, true), b = Waiting.Pulse(0.6, true); Check.True(Math.Abs(a - b) > 0.1, "pulses"); for (double t = 0; t < 3; t += 0.1) Check.Is(1.0, Waiting.Pulse(t, false), "steady"); }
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
    [Covers("REQ-020.1")] public static void looks_far_up_and_down()
    {
        Check.Is("look_up", Place.LookFor(85, null), "cursor above"); Check.Is("look_upish", Place.LookFor(40, null), "above and to the side"); Check.Is(null, Place.LookFor(0, null), "level"); Check.Is("look_down", Place.LookFor(-50, null), "below");
        Check.Is("look_up", Place.LookFor(56, "look_up"), "no flicker at the edge"); Check.Is("look_upish", Place.LookFor(56, "look_upish"), "no flicker coming back");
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
        try { var s = Settings.Load(f); s.WaterMinutes = 45; s.StretchOn = false; s.Combo = MouseCombo.CtrlMiddle; s.X = 321; s.Painted = true; s.Save(f); var t = Settings.Load(f); Check.Is(45, t.WaterMinutes, "minutes"); Check.Is(false, t.StretchOn, "off"); Check.Is(MouseCombo.CtrlMiddle, t.Combo, "combination"); Check.Is(321.0, t.X, "place"); Check.Is(true, t.Painted, "look");
            System.IO.File.WriteAllText(f, "nonsense"); Check.Is(90, Settings.Load(f).WaterMinutes, "a damaged file gives the usual settings"); }
        finally { System.IO.File.Delete(f); }
    }
}
