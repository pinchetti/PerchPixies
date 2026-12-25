using System;
using System.Collections.Generic;
using System.Linq;
using PerchPixies.Core;

/// Made-up calendars, read as they come from Google, Outlook and Apple.
public static class CalendarTests
{
    static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
    const string Berlin = "BEGIN:VTIMEZONE\nTZID:Europe/Berlin\nBEGIN:DAYLIGHT\nTZOFFSETFROM:+0100\nTZOFFSETTO:+0200\nDTSTART:19700329T020000\nRRULE:FREQ=YEARLY;BYMONTH=3;BYDAY=-1SU\nEND:DAYLIGHT\nBEGIN:STANDARD\nTZOFFSETFROM:+0200\nTZOFFSETTO:+0100\nDTSTART:19701025T030000\nRRULE:FREQ=YEARLY;BYMONTH=10;BYDAY=-1SU\nEND:STANDARD\nEND:VTIMEZONE\n";
    static string Cal(string inside, string name = "Made up") { return ("BEGIN:VCALENDAR\nX-WR-CALNAME:" + name + "\n" + inside + "END:VCALENDAR\n").Replace("\n", "\r\n"); }
    static string Event(string lines, string uid = "u1") { return "BEGIN:VEVENT\nUID:" + uid + "\nSUMMARY:Made up\n" + lines + "\nEND:VEVENT\n"; }
    static List<CalEvent> Read(string inside, string from, string to, string name = "Made up") { return Ics.Read(Cal(inside, name), DateTime.Parse(from), DateTime.Parse(to), NewYork); }
    static string Starts(IEnumerable<CalEvent> all) { return string.Join(" ", all.Select(e => e.Start.ToString("MMdd'T'HHmm"))); }

    [Covers("REQ-100")] public static void times_are_turned_into_this_pcs_time()
    {
        Check.Is("0704T0900", Starts(Read(Event("DTSTART:20270704T130000Z\nDTEND:20270704T133000Z"), "2027-07-01", "2027-07-09")), "world time, in summer"); Check.Is("0104T0800", Starts(Read(Event("DTSTART:20270104T130000Z"), "2027-01-01", "2027-01-09")), "and in winter");
        Check.Is("0704T0900", Starts(Read(Berlin + Event("DTSTART;TZID=Europe/Berlin:20270704T150000"), "2027-07-01", "2027-07-09")), "a zone the calendar describes"); Check.Is("0104T0900", Starts(Read(Berlin + Event("DTSTART;TZID=Europe/Berlin:20270104T150000"), "2027-01-01", "2027-01-09")), "winter there");
        Check.Is("0704T0900", Starts(Read(Event("DTSTART;TZID=\"W. Europe Standard Time\":20270704T150000"), "2027-07-01", "2027-07-09")), "a name only Windows knows"); Check.Is("0704T1500", Starts(Read(Event("DTSTART:20270704T150000"), "2027-07-01", "2027-07-09")), "no zone: as it says");
        // the two weeks in March when New York has changed its clocks and Berlin has not
        Check.Is("0310T0900 0317T1000 0324T1000 0331T0900", Starts(Read(Berlin + Event("DTSTART;TZID=Europe/Berlin:20260107T150000\nRRULE:FREQ=WEEKLY"), "2027-03-08", "2027-04-05")), "a weekly call keeps its hour in Berlin");
    }
    [Covers("REQ-100")] public static void changed_and_cancelled_days_are_respected()
    {
        string weekly = "DTSTART;TZID=Europe/Berlin:20270104T150000\nDTEND;TZID=Europe/Berlin:20270104T153000\nRRULE:FREQ=WEEKLY;BYDAY=MO,WE", all = Berlin + Event(weekly + "\nEXDATE;TZID=Europe/Berlin:20270106T150000") + Event("RECURRENCE-ID;TZID=Europe/Berlin:20270111T150000\nDTSTART;TZID=Europe/Berlin:20270112T170000") + Event("RECURRENCE-ID:20270113T140000Z\nDTSTART;TZID=Europe/Berlin:20270113T150000\nSTATUS:CANCELLED");
        Check.Is("0104T0900 0112T1100 0118T0900", Starts(Read(all, "2027-01-01", "2027-01-19")), "one left out, one moved, one cancelled"); Check.Is(30.0, (Read(all, "2027-01-01", "2027-01-05")[0].End - Read(all, "2027-01-01", "2027-01-05")[0].Start).TotalMinutes, "length");
        Check.Is("", Starts(Read(Event("STATUS:CANCELLED\nDTSTART:20270104T130000Z"), "2027-01-01", "2027-01-09")), "called off altogether");
        string guests = "DTSTART:20270104T130000Z\nATTENDEE;CN=\"Someone; else\";PARTSTAT=ACCEPTED:mailto:other@example.com\nATTENDEE;PARTSTAT=DECLINED:mailto:me@example.com"; Check.Is(0, Read(Event(guests), "2027-01-01", "2027-01-09", "me@example.com").Count, "turned down by the owner"); Check.Is(1, Read(Event(guests), "2027-01-01", "2027-01-09", "other@example.com").Count, "turned down by someone else");
    }
    [Covers("REQ-100")] public static void repeats_end_when_they_should()
    {
        Check.Is("0104T0800 0105T0800 0106T0800", Starts(Read(Event("DTSTART:20270104T130000Z\nRRULE:FREQ=DAILY;COUNT=3"), "2027-01-01", "2027-02-01")), "three times"); Check.Is("0104T0800 0105T0800", Starts(Read(Event("DTSTART:20270104T130000Z\nRRULE:FREQ=DAILY;UNTIL=20270105T130000Z"), "2027-01-01", "2027-02-01")), "until, the last one included");
        Check.Is("0126T0800 0223T0800", Starts(Read(Event("DTSTART:20200128T130000Z\nRRULE:FREQ=MONTHLY;BYDAY=-1TU"), "2027-01-01", "2027-03-01")), "the last Tuesday, years on"); Check.Is("", Starts(Read(Event("DTSTART:20200128T130000Z\nRRULE:FREQ=DAILY;COUNT=400"), "2027-01-01", "2027-03-01")), "long over");
        var odd = Read(Event("DTSTART:20270104T130000Z\nRRULE:FREQ=FORTNIGHTLY") + Event("DTSTART:rubbish", "u2") + Event("DTSTART:20270105T130000Z\nRRULE:FREQ=DAILY;BYDAY=XX", "u3") + Event("DTSTART:20270106T130000Z", "u4"), "2027-01-01", "2027-01-09"); Check.Is("0104T0800 0106T0800", Starts(odd), "odd entries do not hide the others");
        var w = System.Diagnostics.Stopwatch.StartNew(); Read(string.Concat(Enumerable.Range(0, 5000).Select(n => Event("DTSTART:20100104T130000Z\nRRULE:FREQ=DAILY", "n" + n))), "2027-01-01", "2027-01-09"); Check.True(w.Elapsed.TotalSeconds < 5, "five thousand repeating entries, took " + w.Elapsed.TotalSeconds.ToString("0.0") + " s");
        w.Restart(); Read(Event("DTSTART:20270101T130000Z\nRRULE:FREQ=YEARLY;BYMONTH=2;BYMONTHDAY=30"), "2027-01-01", "2027-01-09"); Check.True(w.Elapsed.TotalSeconds < 3, "a day that never comes");
    }
    [Covers("REQ-100")] public static void whole_days_and_texts()
    {
        var e = Read(Event("DTSTART;VALUE=DATE:20270104\nDTEND;VALUE=DATE:20270105\nTRANSP:TRANSPARENT"), "2027-01-01", "2027-01-09")[0]; Check.True(e.AllDay && e.Free && e.Start == new DateTime(2027, 1, 4), "a whole day is the same day everywhere");
        var t = Ics.Read(Cal("BEGIN:VEVENT\nUID:1\nSUMMARY:Lunch\\, the lo\n ng one\\; again\nDTSTART:20270104T130000Z\nDURATION:PT1H30M\nBEGIN:VALARM\nSUMMARY:not this\nEND:VALARM\nEND:VEVENT\n"), new DateTime(2027, 1, 1), new DateTime(2027, 1, 9), NewYork)[0]; Check.Is("Lunch, the long one; again", t.Title, "folded and escaped"); Check.Is(90.0, (t.End - t.Start).TotalMinutes, "a length instead of an end"); Check.Is("Made up", Ics.Name(Cal("")), "its name");
        foreach (var bad in new[] { "", null, "<!doctype html><title>Sign in: calendar</title>", "{\"a\":1}" }) { bool said = false; try { Ics.Read(bad, DateTime.MinValue, DateTime.MaxValue); } catch (FormatException) { said = true; } Check.True(said, "that is no calendar"); }
    }
    [Covers("REQ-104")] public static void only_well_known_meeting_links()
    {
        Func<string, string> link = l => Read(Event("DTSTART:20270104T130000Z\n" + l), "2027-01-01", "2027-01-09")[0].Link;
        Check.Is("https://us02web.zoom.us/j/123?pwd=a", link("LOCATION:https://us02web.zoom.us/j/123?pwd=a"), "Zoom"); Check.Is("https://meet.google.com/abc-defg-hij", link("X-GOOGLE-CONFERENCE:https://meet.google.com/abc-defg-hij"), "Meet"); Check.Is("https://teams.microsoft.com/l/meetup-join/x", link("DESCRIPTION:Agenda https://example.com/a\\nJoin: <https://teams.microsoft.com/l/meetup-join/x>\\, see you"), "Teams, in the text");
        foreach (var bad in new[] { "https://example.com/zoom.us", "https://zoom.us.example.com/j/1", "http://zoom.us/j/1", "https://zoom.us@example.com/j/1", "https://notzoom.us/j/1", "https://zoom.us:8443/j/1", "file:///c:/zoom.us", "https://zoom.us" }) Check.True(link("LOCATION:" + bad) == null, "never " + bad);
    }
}
