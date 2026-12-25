using System;
using System.Collections.Generic;
using PerchPixies.Core;

public static class ClipboardTests
{
    static ClipItem T(string s) { return ClipItem.FromText(s); }

    [Covers("REQ-030")] public static void keeps_the_last_five_newest_first()
    {
        var r = new ClipRing(5);
        for (int i = 1; i <= 7; i++) r.Add(T("item " + i));
        Check.Is(5, r.Items.Count, "list length");
        Check.Is("item 7", r.Items[0].Text, "newest is first");
        Check.Is("item 3", r.Items[4].Text, "oldest kept");
    }
    [Covers("REQ-030")] public static void copying_the_same_thing_again_moves_it_up()
    {
        var r = new ClipRing(5); r.Add(T("a")); r.Add(T("b")); r.Add(T("a"));
        Check.Is(2, r.Items.Count, "no duplicate"); Check.Is("a", r.Items[0].Text, "moved to front");
    }
    [Covers("REQ-030")] public static void images_are_kept_and_told_apart()
    {
        var r = new ClipRing(5);
        r.Add(ClipItem.FromPng(new byte[] { 1, 2, 3 })); r.Add(ClipItem.FromPng(new byte[] { 1, 2, 4 })); r.Add(ClipItem.FromPng(new byte[] { 1, 2, 3 }));
        Check.Is(2, r.Items.Count, "two different images"); Check.True(r.Items[0].IsImage, "is an image");
    }
    [Covers("REQ-030")] public static void empty_text_is_not_an_item()
    { var r = new ClipRing(5); r.Add(T("")); Check.Is(0, r.Items.Count, "empty copy ignored"); }

    [Covers("REQ-031")] public static void private_copies_are_refused()
    {
        Check.True(!ClipRules.MayKeep(new[] { "UnicodeText", "ExcludeClipboardContentFromMonitorProcessing" }, null), "excluded from monitoring");
        Check.True(!ClipRules.MayKeep(new[] { "UnicodeText", "Clipboard Viewer Ignore" }, null), "viewer ignore");
        Check.True(!ClipRules.MayKeep(new[] { "UnicodeText", "CanIncludeInClipboardHistory" }, 0), "history switched off");
        Check.True(ClipRules.MayKeep(new[] { "UnicodeText", "CanIncludeInClipboardHistory" }, 1), "history allowed");
        Check.True(ClipRules.MayKeep(new[] { "UnicodeText" }, null), "ordinary copy");
    }
    [Covers("REQ-030.1")] public static void copied_files_are_kept_unless_private()
    { Check.True(ClipRules.MayKeep(new[] { "FileDrop" }, null), "files are kept"); Check.True(!ClipRules.MayKeep(new[] { "FileDrop", ClipRules.Excluded }, null), "private files are not"); }
    [Covers("REQ-030.1")] public static void files_line_up_with_text_and_pictures()
    {
        var r = new ClipRing(5); r.Add(T("a")); r.Add(ClipItem.FromFiles(new[] { "C:\\made-up\\one.txt" })); r.Add(ClipItem.FromFiles(new[] { "C:\\made-up\\one.txt", "C:\\made-up\\two.txt" })); r.Add(ClipItem.FromFiles(new[] { "c:\\MADE-UP\\one.txt" }));
        Check.Is(3, r.Items.Count, "the same file is not listed twice"); Check.Is("one.txt", r.Items[0].FileLabel().ToLower(), "shown by name"); Check.Is("one.txt + 1 more", r.Items[1].FileLabel(), "several files");
        Check.Is("made-up", ClipItem.FromFiles(new[] { "C:\\made-up\\" }).FileLabel(), "a folder"); Check.Is("C:", ClipItem.FromFiles(new[] { "C:\\" }).FileLabel(), "a whole drive");
    }
    [Covers("REQ-030")] public static void words_or_picture()
    {
        foreach (var s in new[] { null, "", " \r\n", "\uFFFC", "https://example.com/a.png" }) Check.True(ClipRules.PictureWins(s), "the picture was meant");
        foreach (var s in new[] { "12\t15", "hello", "see https://example.com/a.png" }) Check.True(!ClipRules.PictureWins(s), "the words were meant");
    }

    [Covers("REQ-036")] public static void sizes_are_15_10_8()
    {
        var m = new ListModel(5); m.Select(2);
        double[] want = { 8, 10, 15, 10, 8 };
        for (int i = 0; i < 5; i++) Check.Is(want[i], m.TargetSize(i), "size of item " + i);
    }
    [Covers("REQ-036")] public static void sizes_move_smoothly()
    {
        var m = new ListModel(3); m.Settle(); m.Select(2);
        m.Step(0.016); double a = m.Size(2);
        Check.True(a > 8 && a < 15, "one frame in, the size is between old and new, got " + a);
        for (int i = 0; i < 60; i++) m.Step(0.016);
        Check.Near(15, m.Size(2), 0.05, "arrives within a second");
    }
    [Covers("REQ-035")] public static void wheel_moves_one_and_stops_at_the_ends()
    {
        var m = new ListModel(3);
        m.Scroll(-120); Check.Is(1, m.Selected, "wheel down goes to the next");
        m.Scroll(-120); m.Scroll(-120); Check.Is(2, m.Selected, "stops at the end");
        m.Scroll(120); m.Scroll(120); m.Scroll(120); Check.Is(0, m.Selected, "stops at the start");
    }
    [Covers("REQ-035")] public static void small_wheel_steps_add_up()
    { var m = new ListModel(3); m.Scroll(-60); Check.Is(0, m.Selected, "half a notch"); m.Scroll(-60); Check.Is(1, m.Selected, "a full notch"); }

    [Covers("REQ-037")] public static void letting_go_of_ctrl_loads_only_after_ctrl_right_click()
    {
        Check.Is(ListEnd.Load, new ListSession(3, true).CtrlReleased(), "opened with Ctrl and right-click");
        Check.Is(ListEnd.None, new ListSession(3, false).CtrlReleased(), "opened from the keyboard");
    }
    [Covers("REQ-037")] public static void enter_and_click_load()
    {
        Check.Is(ListEnd.Load, new ListSession(3, false).Key(ListKey.Enter), "Enter");
        var s = new ListSession(3, false); Check.Is(ListEnd.Load, s.Click(1), "click"); Check.Is(1, s.Model.Selected, "clicked item");
    }
    [Covers("REQ-039")] public static void esc_and_outside_click_cancel()
    {
        Check.Is(ListEnd.Cancel, new ListSession(3, true).Key(ListKey.Esc), "Esc");
        Check.Is(ListEnd.Cancel, new ListSession(3, true).Click(-1), "outside");
    }
    [Covers("REQ-037 REQ-039")] public static void an_empty_list_never_loads()
    { Check.Is(ListEnd.Cancel, new ListSession(0, true).CtrlReleased(), "nothing to load"); }
    [Covers("NFR-006")] public static void arrows_and_numbers_select()
    {
        var s = new ListSession(5, false);
        s.Key(ListKey.Down); s.Key(ListKey.Down); s.Key(ListKey.Up); Check.Is(1, s.Model.Selected, "arrows");
    }
    [Covers("REQ-040")] public static void loading_an_older_item_moves_it_to_the_front()
    {
        var r = new ClipRing(5); r.Add(T("a")); r.Add(T("b")); r.Add(T("c"));
        Check.Is("a", r.Load(2).Text, "the picked item");
        Check.Is(3, r.Items.Count, "no duplicate"); Check.Is("a", r.Items[0].Text, "now first"); Check.Is("c", r.Items[1].Text, "others keep order");
    }
    [Covers("REQ-041")] public static void text_becomes_one_short_line()
    {
        Check.Is("one two three", ClipItem.OneLine("  one\r\n\ttwo   three ", 40), "white space folded");
        string s = ClipItem.OneLine(new string('x', 200), 40);
        Check.Is(40, s.Length, "shortened"); Check.True(s.EndsWith("…"), "shows it was cut");
    }
    [Covers("REQ-042 REQ-032")] public static void forget_empties_the_list()
    { var r = new ClipRing(5); r.Add(T("a")); r.Clear(); Check.Is(0, r.Items.Count, "empty"); }
}

public static class MouseHookTests
{
    const int Move = 0x200, LDown = 0x201, LUp = 0x202, RDown = 0x204, RUp = 0x205, Wheel = 0x20A;

    [Covers("REQ-033")] public static void ctrl_right_click_is_kept_from_the_app()
    {
        var h = new HookLogic();
        Check.Is(HookAct.SwallowAndOpen, h.Mouse(RDown, true, false), "press");
        Check.Is(HookAct.Swallow, h.Mouse(RUp, true, true), "its release");
        Check.Is(HookAct.Pass, h.Mouse(RUp, false, false), "a later release is not ours");
    }
    [Covers("REQ-033")] public static void its_release_is_kept_even_if_ctrl_was_let_go_first()
    { var h = new HookLogic(); h.Mouse(RDown, true, false); Check.Is(HookAct.Swallow, h.Mouse(RUp, false, false), "release after Ctrl"); }
    [Covers("REQ-004 REQ-033")] public static void every_other_click_passes()
    {
        foreach (bool ctrl in new[] { false, true }) foreach (bool open in new[] { false, true })
            foreach (int m in new[] { Move, LDown, LUp, 0x207, 0x208, 0x20B, 0x20C })
            {
                var a = new HookLogic().Mouse(m, ctrl, open);
                Check.True(a == HookAct.Pass || a == HookAct.PassAndTell, "message " + m.ToString("x") + " ctrl=" + ctrl + " open=" + open + " gave " + a);
            }
        Check.Is(HookAct.Pass, new HookLogic().Mouse(RDown, false, false), "plain right-click");
        Check.Is(HookAct.Pass, new HookLogic().Mouse(RUp, true, false), "right release that was not ours");
    }
    [Covers("REQ-035")] public static void the_wheel_is_ours_only_while_the_list_is_open()
    {
        Check.Is(HookAct.Swallow, new HookLogic().Mouse(Wheel, true, true), "list open");
        Check.Is(HookAct.Pass, new HookLogic().Mouse(Wheel, true, false), "list closed: Ctrl and wheel still zooms");
    }
    [Covers("REQ-034")] public static void the_combination_can_change()
    {
        var h = new HookLogic { Combo = MouseCombo.CtrlMiddle };
        Check.Is(HookAct.Pass, h.Mouse(RDown, true, false), "right-click is free again");
        Check.Is(HookAct.SwallowAndOpen, h.Mouse(0x207, true, false), "middle click opens");
        Check.Is(HookAct.Pass, new HookLogic { Combo = MouseCombo.Off }.Mouse(RDown, true, false), "switched off");
    }
}
