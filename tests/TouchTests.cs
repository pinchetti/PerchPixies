using System;
using System.Collections.Generic;
using System.Linq;
using PerchPixies.Core;

/// Made-up mouse paths played on a pet standing at 1000 on a 4K screen.
public static class TouchTests
{
    class Hand
    {
        public readonly Brain B = new Brain(new Random(1)) { X = 1000 }; public readonly Place P; public readonly Touch T; public readonly BrainIn I = new BrainIn { CursorDistance = 900, Animations = true, FloorLeft = 90, FloorRight = 3700, Hour = 12 }; public double Now = 50; public bool On = true; public int X = 1000, Y = 2000; public readonly List<Gesture> Did = new List<Gesture>();
        public Hand(int dpi = 144) { P = new Place(B); P.Measure(new Box(0, 0, 3840, 2160), 2100, dpi, 0, 144); T = new Touch(B, P); Look(); }
        public void Look(double seconds = .03) { Now += seconds; var g = T.Look(X, Y, On, Now, I); if (g != Gesture.None) Did.Add(g); }
        public Hand To(int x, int y, double seconds = .03) { X = x; Y = y; var g = T.Pull(x, y); if (g != Gesture.None) Did.Add(g); Look(seconds); return this; }
        public Gesture Click() { T.Press(X, Y); Look(); return T.Release(); }
        /// Back and forth over him, so many times.
        public int Rub(int times, double seconds, int wide = 6) { Did.Clear(); for (int i = 0; i < times; i++) To(1000 + (i % 2 == 0 ? wide : -wide), Y, seconds); return Did.Count(g => g == Gesture.Stroke); }
    }

    [Covers("REQ-022")] public static void stroking_is_back_and_forth()
    {
        Check.Is(1, new Hand().Rub(4, .3), "four turns"); Check.Is(0, new Hand().Rub(3, .3), "three are not enough"); Check.Is(3, new Hand().Rub(12, .3), "and again after that");
        Check.Is(0, new Hand().Rub(12, 1.3), "too slow"); var past = new Hand(); for (int i = 0; i < 40; i++) past.To(900 + i * 5, 2000); Check.Is(0, past.Did.Count, "only passing over him");
        var beside = new Hand { On = false }; Check.Is(0, beside.Rub(12, .3), "beside him"); var held = new Hand(); held.T.Press(1000, 2000); Check.Is(0, held.Rub(12, .3, 2), "with the button down");
    }
    [Covers("REQ-022 REQ-007")] public static void a_shaky_click_is_still_a_click()
    {
        foreach (int dpi in new[] { 96, 144, 240 })
        {
            var h = new Hand(dpi); int far = (int)Math.Max(10, 7 * h.P.Px); h.T.Press(h.X, h.Y); h.To(1000 + far, 2000); Check.Is(0, h.Did.Count, "not lifted yet at " + dpi); Check.Is(Gesture.Click, h.T.Release(), "a click at " + dpi);
            h = new Hand(dpi); h.T.Press(h.X, h.Y); h.To(1000 + far, 1999); Check.Is("Lift", string.Join(" ", h.Did), "lifted once at " + dpi); h.To(1000, 2000); Check.True(h.T.Carrying, "stays in the hand, even back where it began"); Check.Is(Gesture.Drop, h.T.Release(), "put down"); Check.Is(Gesture.None, h.T.Release(), "only once");
        }
    }
    [Covers("REQ-007")] public static void goes_where_the_hand_goes()
    { var h = new Hand(); h.T.Press(1000, 2000); h.To(1200, 1900); Check.True(h.I.Dragging, "carried"); Check.Near(1200, h.I.DragX, 1e-9, "along"); Check.Near(100, h.I.DragHeight, 1e-9, "up"); h.T.Release(); h.Look(); Check.True(!h.I.Dragging, "and let go"); }
    [Covers("REQ-001.1")] public static void nothing_to_touch_while_he_comes_and_goes()
    { var h = new Hand(); h.B.Arrive(); h.Look(); Check.True(!h.I.Hover && !h.T.Press(1000, 2000), "not yet"); Check.Is(Gesture.None, h.T.Release(), "so no click"); Check.Is(0, h.Rub(12, .3), "nor a stroke"); }
    [Covers("REQ-076")] public static void the_fountain_is_clicked_not_carried()
    {
        var h = new Hand(); h.B.Perform(Nudge.Water); for (double t = 0; t < 320; t += .05) h.B.Tick(.05, h.I); h.X = (int)(h.B.X + 66 * h.P.Px * h.B.FountainSide); h.Y = 2050; Check.True(h.B.Fountain, "it is there");
        Check.Is(Gesture.Fountain, h.Click(), "clicked"); h.T.Press(h.X, h.Y); h.To(h.X + 300, h.Y); Check.Is(Gesture.Fountain, h.T.Release(), "dragging at it does not pick him up"); h.X = (int)h.B.X; Check.Is(Gesture.Click, h.Click(), "he himself is still himself");
    }
    [Covers("REQ-020.2")] public static void a_cursor_going_away_counts_a_moment_longer()
    {
        var h = new Hand { On = false }; Check.True(!h.I.CursorLeaving, "not at first sight"); for (int i = 0; i < 10; i++) h.To(1400 + i * 20, 1500); Check.True(h.I.CursorLeaving, "leaving"); h.Look(.3); Check.True(h.I.CursorLeaving, "just stopped"); h.Look(.2); Check.True(!h.I.CursorLeaving, "lies still");
        for (int i = 0; i < 10; i++) h.To(1600 - i * 20, 1500, .06); Check.True(!h.I.CursorLeaving, "coming nearer");
    }
    [Covers("REQ-062")] public static void only_a_free_hand_that_moves_is_looking()
    { var h = new Hand(); h.Look(); Check.True(!h.T.Moved, "lies still"); h.To(1002, 2000); Check.True(h.T.Moved, "moves"); h.T.Press(1002, 2000); h.To(1004, 2000); Check.True(!h.T.Moved, "not while pressing"); }
}
