using System;
using System.IO;
using PerchPixies.Core;

public static class TimeTests
{
    static readonly DateTime Now = new DateTime(2026, 12, 23, 10, 20, 0); // a Wednesday
    static void Due(string text, DateTime want, string rest = null)
    {
        var p = TimeParser.Parse(text, Now);
        Check.Is(TimeStatus.Understood, p.Status, "'" + text + "' status");
        Check.Is(want, p.Due.Value, "'" + text + "' due");
        if (rest != null) Check.Is(rest, p.Text, "'" + text + "' note");
    }
    static DateTime D(int day, int h, int m = 0) { return new DateTime(2026, 12, day, h, m, 0); }

    [Covers("REQ-051.1")] public static void at_a_time()
    {
        Due("call the dentist at 3", D(23, 15), "call the dentist");
        Due("at 3 call the dentist", D(23, 15), "call the dentist");
        Due("tea at 3:45", D(23, 15, 45)); Due("tea at 3.45pm", D(23, 15, 45)); Due("tea at 15:30", D(23, 15, 30));
        Due("bins at 8", D(23, 20)); Due("standup at 11", D(23, 11)); Due("lunch at 12", D(23, 12)); Due("lunch at noon", D(23, 12));
        Due("stop at midnight", D(24, 0)); Due("walk 5pm", D(23, 17), "walk"); Due("walk at half past 4", D(23, 16, 30)); Due("walk at quarter to 5", D(23, 16, 45));
    }
    [Covers("REQ-051.1")] public static void a_time_already_gone_means_the_next_one()
    { Due("call at 10am", D(24, 10)); Due("call at 9am", D(24, 9)); Due("call at 10", D(23, 22)); }
    [Covers("REQ-051.1")] public static void in_a_while()
    {
        Due("oven in 20 minutes", D(23, 10, 40), "oven"); Due("oven in 20 min", D(23, 10, 40)); Due("in 20m oven", D(23, 10, 40), "oven");
        Due("ring Sam in an hour", D(23, 11, 20), "ring Sam"); Due("x in half an hour", D(23, 10, 50)); Due("x in 2 hours", D(23, 12, 20));
        Due("x in 1.5 hours", D(23, 11, 50)); Due("x in an hour and a half", D(23, 11, 50)); Due("x in twenty minutes", D(23, 10, 40)); Due("x in 2 days", D(25, 10, 20));
        Due("x in 1 hour 15 minutes", D(23, 11, 35)); Due("x in a week", D(30, 10, 20));
    }
    [Covers("REQ-051.1")] public static void on_a_day()
    {
        Due("send it tomorrow at 9", D(24, 9), "send it"); Due("send it at 9 tomorrow", D(24, 9), "send it"); Due("tomorrow send it", D(24, 9), "send it");
        Due("gym tomorrow at 2", D(24, 14)); Due("gym friday at 9", D(25, 9), "gym"); Due("gym on friday at 9", D(25, 9), "gym"); Due("gym wednesday at 9am", D(30, 9));
        Due("film tonight at 8", D(23, 20), "film"); Due("film tonight", D(23, 19), "film"); Due("x tomorrow morning", D(24, 9), "x"); Due("x tomorrow afternoon", D(24, 14), "x");
    }
    [Covers("REQ-051.1")] public static void again_and_again()
    {
        var p = TimeParser.Parse("look away every hour", Now);
        Check.Is(60, p.RepeatMinutes, "every hour"); Check.Is(D(23, 11, 20), p.Due.Value, "first one"); Check.Is("look away", p.Text, "note");
        Check.Is(30, TimeParser.Parse("x every 30 minutes", Now).RepeatMinutes, "every 30 minutes");
        var d = TimeParser.Parse("pills every day at 9", Now);
        Check.Is(1440, d.RepeatMinutes, "every day"); Check.Is(D(24, 9), d.Due.Value, "every day first");
    }
    [Covers("REQ-054 REQ-051.1")] public static void ordinary_notes_have_no_time()
    {
        foreach (var s in new[] { "buy 3 lemons", "idea: a pond in the menu", "look at the blue folder", "meet Sam at the station", "I live in 2 worlds", "chapter 5", "read every page",
            "call 0400 000 000", "the 2 of us", "put it in the box", "be at one with it", "in 2027 do it", "at 100 percent" })
            Check.Is(TimeStatus.None, TimeParser.Parse(s, Now).Status, "'" + s + "'");
    }
    [Covers("REQ-051.2")] public static void muddled_times_are_owned_up_to()
    {
        foreach (var s in new[] { "call at 25", "call at 3:75", "call at 14pm", "call later", "call in a bit", "call in a few hours", "call soon", "call next week", "call sometime tomorrow at 30" })
            Check.Is(TimeStatus.Unclear, TimeParser.Parse(s, Now).Status, "'" + s + "'");
    }
    [Covers("REQ-051")] public static void says_what_it_understood()
    {
        Check.Is("today, 3:00 pm", TimeParser.Say(D(23, 15), 0, Now), "today");
        Check.Is("tomorrow, 9:05 am", TimeParser.Say(D(24, 9, 5), 0, Now), "tomorrow");
        Check.Is("Fri 25 Dec, 9:00 am", TimeParser.Say(D(25, 9), 0, Now), "later");
        Check.Is("every hour, first at 11:20 am", TimeParser.Say(D(23, 11, 20), 60, Now), "repeating");
        Check.Is("every day, first tomorrow, 9:00 am", TimeParser.Say(D(24, 9), 1440, Now), "every day");
    }
    [Covers("REQ-051.1")] public static void only_a_time_still_makes_a_note()
    { Check.Is("Reminder", TimeParser.Parse("in 20 minutes", Now).Text, "a bare time"); }
    [Covers("REQ-051.2")] public static void one_click_choices()
    {
        Check.Is(Now.AddMinutes(10), TimeParser.Choice(0, Now), "10 minutes"); Check.Is(Now.AddHours(1), TimeParser.Choice(1, Now), "1 hour");
        Check.Is(D(24, 9), TimeParser.Choice(2, Now), "tomorrow morning");
        Check.Is(D(23, 9), TimeParser.Choice(2, D(23, 1)), "after midnight, tomorrow morning is this morning");
    }
}

public static class PouchTests
{
    static readonly DateTime Now = new DateTime(2026, 12, 23, 10, 0, 0);
    static string Tmp() { return Path.Combine(Path.GetTempPath(), "pp-test-" + Guid.NewGuid().ToString("N") + ".json"); }

    [Covers("REQ-050")] public static void thoughts_survive_a_restart()
    {
        string f = Tmp();
        try
        {
            var a = new Pouch(f); a.Add("made-up thought é \"quoted\"", Now, null, 0); a.Add("second", Now, Now.AddHours(1), 60);
            var b = new Pouch(f);
            Check.Is(2, b.Held.Count, "both kept"); Check.Is("made-up thought é \"quoted\"", b.Held[0].Text, "text"); Check.Is(Now.AddHours(1), b.Held[1].Due.Value, "due time"); Check.Is(60, b.Held[1].RepeatMinutes, "repeat");
        }
        finally { File.Delete(f); }
    }
    [Covers("REQ-050")] public static void a_damaged_file_is_set_aside_not_lost()
    {
        string f = Tmp();
        try { File.WriteAllText(f, "{ not json"); var p = new Pouch(f); Check.Is(0, p.Held.Count, "starts empty"); Check.True(File.Exists(f + ".damaged"), "old file kept"); p.Add("x", Now, null, 0); Check.Is(1, new Pouch(f).Held.Count, "works again"); }
        finally { File.Delete(f); File.Delete(f + ".damaged"); }
    }
    [Covers("REQ-052")] public static void due_until_done_or_put_off()
    {
        string f = Tmp();
        try
        {
            var p = new Pouch(f); var t = p.Add("x", Now, Now.AddMinutes(5), 0);
            Check.True(p.NextDue(Now) == null, "not yet"); Check.True(p.NextDue(Now.AddMinutes(5)) == t, "on time");
            Check.True(p.NextDue(Now.AddHours(3)) == t, "stays until answered");
            p.PutOff(t, Now.AddMinutes(5), 10); Check.True(p.NextDue(Now.AddMinutes(14)) == null, "put off"); Check.True(p.NextDue(Now.AddMinutes(15)) == t, "back after 10");
            p.Done(t, Now.AddMinutes(16)); Check.Is(0, p.Held.Count, "done is gone"); Check.Is(0, new Pouch(f).Held.Count, "gone from the file too");
        }
        finally { File.Delete(f); }
    }
    [Covers("REQ-052 REQ-051.1")] public static void repeating_thoughts_come_round_again()
    {
        string f = Tmp();
        try
        {
            var p = new Pouch(f); var t = p.Add("x", Now, Now.AddHours(1), 60); p.Done(t, Now.AddHours(5).AddMinutes(10));
            Check.Is(1, p.Held.Count, "still held"); Check.Is(Now.AddHours(6), t.Due.Value, "next one in the future, no pile-up");
        }
        finally { File.Delete(f); }
    }
    [Covers("REQ-053")] public static void late_thoughts_say_so()
    {
        string f = Tmp();
        try
        {
            var p = new Pouch(f); var t = p.Add("x", Now, Now.AddMinutes(5), 0);
            Check.Is("", Pouch.LateNote(t, Now.AddMinutes(5)), "on time says nothing");
            Check.Is("This was for 10:05 am. Sorry I'm late!", Pouch.LateNote(t, Now.AddHours(2)), "late today");
            Check.Is("This was for yesterday, 10:05 am. Sorry I'm late!", Pouch.LateNote(t, Now.AddDays(1)), "late since yesterday");
        }
        finally { File.Delete(f); }
    }
    [Covers("REQ-054")] public static void untimed_thoughts_never_interrupt()
    { string f = Tmp(); try { var p = new Pouch(f); p.Add("x", Now, null, 0); Check.True(p.NextDue(Now.AddYears(1)) == null, "never due"); } finally { File.Delete(f); } }
}
