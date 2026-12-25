using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerchPixies.Core;

/// What the pet remembers is never lost: busy, damaged and half-finished files. Made-up text only.
public static class SavedFileTests
{
    sealed class Folder : IDisposable
    {
        public readonly string Dir = Path.Combine(Path.GetTempPath(), "pp-saved-" + Guid.NewGuid().ToString("N")), F; public int Troubles; readonly Action<Exception> was = SavedFile.Trouble;
        public Folder() { Directory.CreateDirectory(Dir); F = Path.Combine(Dir, "x.json"); SavedFile.Trouble = e => Troubles++; }
        public void Dispose() { SavedFile.Trouble = was; Directory.Delete(Dir, true); }
        public string[] Names { get { return Directory.GetFiles(Dir).Select(Path.GetFileName).OrderBy(n => n).ToArray(); } }
        /// Another program has the file open and lets nobody read or write it.
        public FileStream Hold() { return new FileStream(F, FileMode.Open, FileAccess.Read, FileShare.Delete); }
    }
    static readonly DateTime Now = new DateTime(2026, 12, 23, 10, 0, 0);

    [Covers("REQ-050 REQ-050.1")] public static void a_busy_file_is_not_a_damaged_one()
    {
        using (var d = new Folder())
        {
            new Pouch(d.F).Add("made up", Now, null, 0); Pouch p; using (d.Hold()) { p = new Pouch(d.F); Check.Is(0, p.Held.Count, "cannot be read yet"); p.Add("another", Now, null, 0); p.Beat(); }
            Check.Is("x.json", string.Join(" ", d.Names), "nothing set aside"); Check.Is(1, new Pouch(d.F).Held.Count, "nor written over unread"); p.Beat();
            Check.Is("made up|another", string.Join("|", p.Held.Select(t => t.Text)), "both, once it opens"); Check.Is(2, new Pouch(d.F).Held.Count, "and both saved"); Check.Is(1, d.Troubles, "noted once");
        }
    }
    [Covers("REQ-050.1")] public static void a_save_that_fails_is_tried_again()
    {
        using (var d = new Folder())
        {
            var p = new Pouch(d.F); p.Add("made up", Now, null, 0); using (new FileStream(d.F, FileMode.Open, FileAccess.Read, FileShare.Read)) { p.Add("another", Now, null, 0); p.Beat(); Check.Is(1, new Pouch(d.F).Held.Count, "the old one is still whole"); }
            p.Beat(); Check.Is(2, new Pouch(d.F).Held.Count, "saved later"); Check.Is("x.json", string.Join(" ", d.Names), "nothing left lying about");
        }
    }
    [Covers("REQ-050.1 REQ-081")] public static void damaged_files_are_all_kept()
    {
        using (var d = new Folder())
        {
            foreach (var half in new[] { "{\"WaterMinutes\":45,\"TasksFi", "", "\0\0\0\0" }) { File.WriteAllText(d.F, half); var s = Settings.Load(d.F); Check.Is(90, s.WaterMinutes, "the usual settings"); Check.True(!s.IsNew(), "not the first day"); s.Save(); Check.Is(90, Settings.Load(d.F).WaterMinutes, "works again"); }
            Check.Is("x.json x.json.damaged x.json.damaged2 x.json.damaged3", string.Join(" ", d.Names), "each kept, none replaced");
        }
    }
    [Covers("REQ-092 REQ-050.1")] public static void a_tick_waits_for_the_planner_to_let_go()
    {
        using (var d = new Folder())
        { File.WriteAllText(d.F, "one\n"); var f = new SavedFile(d.F); using (d.Hold()) { f.Add("two\n"); f.Add("three\n"); } f.Beat(); f.Beat(); Check.Is("one\ntwo\nthree\n", File.ReadAllText(d.F), "in order, once"); }
    }
    [Covers("REQ-081")] public static void knows_the_first_day()
    { using (var d = new Folder()) { var s = Settings.Load(d.F); Check.True(s.IsNew(), "no file yet"); Check.Is(0, d.Names.Length, "and looking makes none"); s.Save(); Check.True(!Settings.Load(d.F).IsNew(), "the second day"); } }
}

public static class PresenceTests
{
    /// The pet with its comings and goings, joined the way the program joins them.
    class Stay
    {
        public Brain B = new Brain(new Random(1)) { X = 500 }; public Presence P; public BrainIn I = new BrainIn { CursorDistance = 900, FloorLeft = 0, FloorRight = 1000, Hour = 12, Animations = true }; public List<string> Log = new List<string>(); public bool Animations = true;
        public Stay(bool shows = true) { P = new Presence(B, shows, shows, () => Animations); P.Gone += w => Log.Add(w.ToString()); P.Greeted += s => Log.Add(s); Run(1); }
        public Stay Run(double seconds) { for (double t = 0; t < seconds; t += .05) { P.Beat(); B.Tick(P.Hidden ? 0 : .05, I); } return this; }
        public string Said { get { var s = string.Join(" ", Log); Log.Clear(); return s; } }
    }
    [Covers("REQ-001.1")] public static void quit_is_never_lost()
    {
        foreach (var first in new[] { Wish.Hide, Wish.Switch }) { var s = new Stay(); s.P.Leave(first); s.Run(.5); s.P.Leave(Wish.Quit); s.Run(.5); Check.Is("", s.Said, "still plays its way out"); s.Run(4); Check.Is("Quit", s.Said, "quits after " + first); Check.True(!s.P.Hidden || first != Wish.Hide, "and does not hide as well"); }
    }
    [Covers("REQ-001.1")] public static void a_smaller_wish_does_not_undo_a_bigger_one()
    { var s = new Stay(); s.P.Leave(Wish.Switch); s.P.Leave(Wish.Hide); s.Run(4); Check.Is("Switch", s.Said, "still switches"); s = new Stay(); s.P.Leave(Wish.Quit); s.P.Leave(Wish.Switch); s.Run(4); Check.Is("Quit", s.Said, "still quits"); }
    [Covers("REQ-001.1")] public static void asking_twice_does_not_wait()
    { var s = new Stay(); s.P.Leave(Wish.Quit); s.Run(.2); Check.Is("", s.Said, "on the way"); s.P.Leave(Wish.Quit); Check.Is("Quit", s.Said, "at once"); s.Run(4); Check.Is("", s.Said, "and only once"); }
    [Covers("REQ-001.1 REQ-006.3")] public static void hides_and_comes_back()
    {
        var s = new Stay(); s.P.Leave(Wish.Hide); s.Run(1); Check.True(!s.P.Hidden, "still going"); s.Run(4); Check.Is("Hide", s.Said, "gone"); Check.True(s.P.Hidden && !s.P.FullScreen, "out of sight");
        Check.True(s.P.Call(), "the icon brings him back"); Check.True(!s.P.Hidden, "here"); s.Run(.1); Check.Is("appear", s.B.Clip, "with his own way in"); Check.True(!s.P.Call(), "the icon does something else now");
        s.Run(5); s.P.Leave(Wish.Hide); s.Run(5); Check.True(s.P.Return() && !s.P.Hidden && !s.P.Return(), "so does starting him again");
    }
    [Covers("REQ-006 REQ-006.3")] public static void full_screen_hides_until_called()
    {
        var s = new Stay(); s.P.Screen(true); Check.True(s.P.Hidden && s.P.FullScreen, "gone at once"); Check.True(s.P.Call() && !s.P.Hidden && !s.P.FullScreen, "called over it"); s.P.Screen(true); Check.True(!s.P.Hidden, "stays while it lasts");
        s.P.Screen(false); Check.True(!s.P.Hidden, "stays after it"); s.P.Screen(true); Check.True(s.P.Hidden, "hides for the next one"); s.P.Screen(false); Check.True(!s.P.Hidden, "back by himself"); Check.Is("", s.Said, "nobody asked him to go");
        s.P.Leave(Wish.Hide); s.Run(5); s.P.Screen(true); s.P.Screen(false); Check.True(s.P.Hidden, "Hide for now outlasts it"); s.P.Screen(true); s.P.Call(); Check.True(!s.P.Hidden, "one click is enough for both"); s.P.Screen(false); Check.True(!s.P.Hidden, "and it holds");
    }
    [Covers("REQ-001.1 REQ-006")] public static void full_screen_cuts_the_show_short()
    { var s = new Stay(); s.P.Leave(Wish.Quit); s.Run(.3); s.P.Screen(true); s.P.Beat(); Check.Is("Quit", s.Said, "no show, just go"); s = new Stay(); s.P.Come(); s.Run(.3); s.P.Screen(true); s.P.Beat(); Check.True(!s.B.Passing, "nor on the way in"); }
    [Covers("REQ-001.1 REQ-024")] public static void no_show_without_animations()
    { var s = new Stay { Animations = false }; s.P.Come(); Check.True(!s.B.Passing, "just there"); s.P.Leave(Wish.Quit); Check.Is("Quit", s.Said, "just gone"); s = new Stay(false); s.P.Leave(Wish.Hide); Check.Is("Hide", s.Said, "nor for a character without one"); }
    [Covers("REQ-001.1")] public static void greets_on_arrival()
    { var s = new Stay(); s.P.Come(); s.P.Greet("hello"); s.Run(1); Check.Is("", s.Said, "not on the way in"); s.Run(4); Check.Is("hello", s.Said, "once here"); s.P.Greet("again"); Check.Is("again", s.Said, "at once when here"); s.P.Come(); s.P.Greet("never"); s.P.Leave(Wish.Quit); s.Run(5); Check.Is("Quit", s.Said, "not when leaving"); }
}

public static class MomentTests
{
    static readonly BrainIn Far = new BrainIn { CursorDistance = 900, FloorLeft = -9999, FloorRight = 9999, Hour = 12, Animations = true };
    /// Carries the pet to the right at 60 art units a second, then holds it still; gives the mood of every drawing.
    static List<Mood> Carry(double step, double px)
    { var b = new Brain(new Random(1)) { X = 100 }; var m = new Moment(b, new Random(2)); var all = new List<Mood>(); for (double t = 0; t < 6; t += step) { if (t < 1) b.X += 60 * px * step; b.Tick(0, Far); all.Add(m.Next(t, step, px)); } return all; }
    [Covers("REQ-027")] public static void the_mane_lags_swings_past_and_settles()
    { var a = Carry(.03, 2); Check.Near(60, a[10].Pull, .5, "pulled at walking speed"); Check.True(a.Min(m => m.HeadSwing) < -2, "lags behind"); Check.True(a.Skip(34).Max(m => m.HeadSwing) > .5, "swings past"); Check.Near(0, a.Last().HeadSwing, .1, "settles"); }
    [Covers("REQ-027")] public static void looks_the_same_at_any_size_and_rate()
    { var a = Carry(.03, 1); Check.Near(a.Min(m => m.HeadSwing), Carry(.03, 3).Min(m => m.HeadSwing), .01, "any size"); Check.Near(a.Min(m => m.HeadSwing), Carry(1 / 15.0, 1).Min(m => m.HeadSwing), .8, "a film of 15 pictures a second"); }
    [Covers("REQ-027")] public static void blinks_now_and_then_unless_still()
    {
        var b = new Brain(new Random(1)); var m = new Moment(b, new Random(2)); int blinks = 0; double was = 0; for (double t = 0; t < 120; t += .03) { b.Tick(.03, Far); var x = m.Next(t, .03, 1); if (x.Blink > was) blinks++; was = x.Blink; } Check.True(blinks > 20 && blinks < 60, "about every four seconds: " + blinks);
        b.Tick(.03, new BrainIn { Animations = false }); bool any = false; for (double t = 120; t < 140; t += .03) any |= m.Next(t, .03, 1).Blink > 0; Check.True(!any, "never without animations");
    }
    [Covers("REQ-020.1 REQ-027 REQ-028.4")] public static void left_is_left_on_the_screen()
    {
        foreach (int way in new[] { 1, -1 })
        {
            var b = new Brain(new Random(1)) { X = 100, Facing = way }; var m = new Moment(b, new Random(2)); var i = new BrainIn { CursorDistance = 40, CursorX = 200 * way, FloorLeft = -9999, FloorRight = 9999, Hour = 12, Animations = true }; Mood x = null; double least = 0; for (double t = 0; t < 1; t += .03) { b.X += 60 * way * .03; b.Tick(.001, i); x = m.Next(t, .03, 1); least = Math.Min(least, x.HeadSwing); }
            Check.True(x.GazeX * way > .8, "looks where the cursor is"); Check.Near(60 * way, x.Pull, 1, "pulled the way he goes"); Check.True(least < -2, "his mane lags behind him either way"); Check.True(x.Seen(x.GazeX, true) > .8, "ahead, in a picture that is going to be mirrored"); Check.Is(x.GazeX, x.Seen(x.GazeX, false), "as it is, in one that is not");
        }
    }
    [Covers("REQ-074 REQ-075")] public static void the_fountain_rises_sprays_and_sinks()
    {
        var b = new Brain(new Random(1)); var m = new Moment(b, new Random(2)); b.Perform(Nudge.Water); var seen = new List<string>(); double t = 0; Mood x = null; Action<double> run = s => { for (double e = t + s; t < e; t += .05) { b.Tick(.05, Far); x = m.Next(t, .05, 1); string k = x.Jet + (x.FountainSide == b.Facing ? " ahead" : " behind"); if (x.FountainUp > 0 && (seen.Count == 0 || seen.Last() != k)) seen.Add(k); } };
        run(299); Check.Near(0, x.FountainUp, 1e-9, "not while he droops"); run(20); Check.Near(1, x.FountainUp, 1e-9, "up"); Check.Is("1 behind", seen[0], "sprays him from behind"); Check.Is("2 ahead", seen.Last(), "drinks from it in front"); b.FountainClicked(); run(.1); Check.Is(0, x.Jet, "off"); run(2); Check.Near(0, x.FountainUp, 1e-9, "sunk away");
    }
    [Covers("REQ-021 NFR-002")] public static void draws_often_only_when_something_moves()
    { var b = new Brain(new Random(1)); var m = new Moment(b, new Random(2)); b.Tick(.03, Far); Check.Near(.03, m.Wait(false, .14), 1e-9, "something new"); m.Next(0, .03, 1); Check.Near(.14, m.Wait(false, .14), 1e-9, "calm"); Check.Near(.03, m.Wait(true, .14), 1e-9, "carried"); b.Tick(.03, new BrainIn { Animations = false }); Check.Near(.25, m.Wait(false, .03), 1e-9, "without animations"); }
}
