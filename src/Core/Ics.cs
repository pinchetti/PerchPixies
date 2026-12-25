using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace PerchPixies.Core
{
    /// <summary>One happening in a calendar, in this PC's own time.</summary>
    public sealed class CalEvent
    {
        public string Title = "", Link; public DateTime Start, End; public bool AllDay;
        /// <summary>Marked as not taking up any time.</summary>
        public bool Free; public string Uid;
        /// <summary>The same happening after reading the calendar again. One that has been moved is a new one.</summary>
        public string Key { get { return Uid + "|" + Start.ToString("s", CultureInfo.InvariantCulture); } }
    }

    /// <summary>Reads a calendar in the iCalendar format (RFC 5545), which Google, Outlook, Apple, Todoist and TickTick all give out.</summary>
    public static class Ics
    {
        /// <summary>One line: its name, its settings (TZID and so on) and its value.</summary>
        sealed class Line { public string Name, Value; public Dictionary<string, string> With = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        sealed class Block : List<Line>
        {
            public readonly List<Block> Inside = new List<Block>(); public string Kind = "";
            public Line One(string name) { return Find(l => l.Name == name); }
            public string Text(string name) { var l = One(name); return l == null ? "" : Regex.Replace(l.Value, @"\\(.)", m => m.Groups[1].Value == "n" || m.Groups[1].Value == "N" ? "\n" : m.Groups[1].Value).Trim(); }
        }

        /// <summary>The calendar's own name, or "".</summary>
        public static string Name(string text) { return Parse(text).Text("X-WR-CALNAME"); }

        /// <summary>Everything between two moments, repeats included, earliest first. Throws a FormatException when the text is no calendar.</summary>
        public static List<CalEvent> Read(string text, DateTime from, DateTime to, TimeZoneInfo here = null)
        {
            here = here ?? TimeZoneInfo.Local; var cal = Parse(text); var zones = new Dictionary<string, Zone>(); foreach (var z in cal.Inside.Where(b => b.Kind == "VTIMEZONE")) try { zones[z.Text("TZID")] = new Zone(z); } catch (FormatException) { }
            string me = cal.Text("X-WR-CALNAME"); var events = cal.Inside.Where(b => b.Kind == "VEVENT" && b.One("DTSTART") != null).ToList(); var all = new List<CalEvent>();
            // single days of a repeating event that were changed: those stand on their own
            var moved = new HashSet<string>(); foreach (var e in events) if (e.One("RECURRENCE-ID") != null) try { moved.Add(e.Text("UID") + "|" + new When(e.One("RECURRENCE-ID"), zones, here).Stamp); } catch (FormatException) { }
            foreach (var e in events)
                try
                {
                    if (e.Text("STATUS").ToUpperInvariant() == "CANCELLED" || Declined(e, me)) continue; var start = new When(e.One("DTSTART"), zones, here); TimeSpan lasts = Lasts(e, start, zones, here); string uid = e.Text("UID"), title = e.Text("SUMMARY"); if (title == "") title = "Something in your calendar"; string link = Meeting(e); bool free = e.Text("TRANSP").ToUpperInvariant() == "TRANSPARENT";
                    Action<When> add = w => { var a = w.Here; var b = a + lasts; if (a < to && (b > from || a >= from)) all.Add(new CalEvent { Uid = uid, Title = title, Start = a, End = b, AllDay = w.Day, Link = link, Free = free }); };
                    if (e.One("RECURRENCE-ID") != null) { add(start); continue; }
                    var not = new HashSet<string>(Dates(e, "EXDATE", zones, here).Select(w => w.Stamp)); var seen = new HashSet<string>(); var rule = e.One("RRULE"); IEnumerable<When> on = new[] { start };
                    if (rule != null) { var r = new Rule(rule.Value); on = r.From(start.Wall, from - lasts - TimeSpan.FromDays(2), to.AddDays(2)).Select(start.At).TakeWhile(w => !r.Over(w)); }
                    foreach (var w in on.Concat(Dates(e, "RDATE", zones, here))) if (!not.Contains(w.Stamp) && !moved.Contains(uid + "|" + w.Stamp) && seen.Add(w.Stamp)) add(w);
                }
                catch (FormatException) { } // one odd entry must not hide the others
            return all.OrderBy(e => e.Start).ToList();
        }

        static Block Parse(string text)
        {
            var top = new Block(); var open = new Stack<Block>(); open.Push(top); bool began = false;
            foreach (var raw in Regex.Replace(text ?? "", "\r?\n[ \t]", "").Split('\n'))
            {
                var l = Read(raw.TrimEnd('\r')); if (l == null) continue;
                if (l.Name == "BEGIN") { if (l.Value.ToUpperInvariant() == "VCALENDAR") { began = true; continue; } var b = new Block { Kind = l.Value.ToUpperInvariant() }; open.Peek().Inside.Add(b); open.Push(b); }
                else if (l.Name == "END") { if (open.Count > 1) open.Pop(); }
                else open.Peek().Add(l);
            }
            if (!began) throw new FormatException("no calendar"); return top;
        }
        static Line Read(string s)
        {
            int colon = -1; bool quoted = false; for (int i = 0; i < s.Length && colon < 0; i++) if (s[i] == '"') quoted = !quoted; else if (s[i] == ':' && !quoted) colon = i; if (colon < 1) return null;
            var head = Regex.Split(s.Substring(0, colon), ";(?=(?:[^\"]*\"[^\"]*\")*[^\"]*$)"); var l = new Line { Name = head[0].ToUpperInvariant(), Value = s.Substring(colon + 1) };
            foreach (var p in head.Skip(1)) { int eq = p.IndexOf('='); if (eq > 0) l.With[p.Substring(0, eq)] = p.Substring(eq + 1).Trim('"'); } return l;
        }
        static IEnumerable<When> Dates(Block e, string name, Dictionary<string, Zone> zones, TimeZoneInfo here) { return e.Where(l => l.Name == name).SelectMany(l => l.Value.Split(',').Select(v => new When(new Line { Name = name, Value = v.Split('/')[0], With = l.With }, zones, here))).ToList(); }
        static TimeSpan Lasts(Block e, When start, Dictionary<string, Zone> zones, TimeZoneInfo here)
        {
            if (e.One("DTEND") != null) { var t = new When(e.One("DTEND"), zones, here).Here - start.Here; return t < TimeSpan.Zero ? TimeSpan.Zero : t; }
            var m = Regex.Match(e.Text("DURATION"), @"^\+?P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$"); Func<int, int> n = i => m.Groups[i].Success ? Whole(m.Groups[i].Value) : 0;
            return m.Success ? new TimeSpan(n(1) * 7 + n(2), n(3), n(4), n(5)) : start.Day ? TimeSpan.FromDays(1) : TimeSpan.Zero;
        }
        static int Whole(string s) { int n; if (!int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Math.Abs((long)n) > 100000) throw new FormatException("number"); return n; }
        /// <summary>Google names somebody's main calendar after their address, so it is known which guest they are.</summary>
        static bool Declined(Block e, string me) { return me.Contains("@") && e.Any(l => l.Name == "ATTENDEE" && l.With.ContainsKey("PARTSTAT") && l.With["PARTSTAT"].ToUpperInvariant() == "DECLINED" && l.Value.EndsWith(":" + me, StringComparison.OrdinalIgnoreCase)); }

        static readonly string[] Rooms = { "zoom.us", "zoomgov.com", "meet.google.com", "teams.microsoft.com", "teams.live.com", "webex.com", "whereby.com" };
        /// <summary>Anyone can send an invitation, so only links to well-known meeting services are ever offered.</summary>
        static string Meeting(Block e)
        {
            foreach (var name in new[] { "X-GOOGLE-CONFERENCE", "X-MICROSOFT-SKYPETEAMSMEETINGURL", "LOCATION", "URL", "DESCRIPTION" }) foreach (Match m in Regex.Matches(e.Text(name), "https://[^\\s<>\"'\\\\]+"))
                { Uri u; if (Uri.TryCreate(m.Value.TrimEnd('.', ',', ')', ';', ']'), UriKind.Absolute, out u) && u.Scheme == "https" && u.UserInfo == "" && u.IsDefaultPort && u.AbsolutePath.Length > 1 && Rooms.Any(r => u.Host == r || u.Host.EndsWith("." + r, StringComparison.Ordinal))) return u.AbsoluteUri; }
            return null;
        }

        /// <summary>A moment as written down, on the clock of the place it was written for.</summary>
        sealed class When
        {
            public readonly DateTime Wall; public readonly bool Day; readonly bool utc; readonly Zone zone; readonly TimeZoneInfo named, here;
            public When(Line l, Dictionary<string, Zone> zones, TimeZoneInfo here)
            {
                this.here = here; string v = l.Value.Trim(), id; Day = v.Length == 8; utc = v.EndsWith("Z", StringComparison.Ordinal); Wall = Moment(v);
                if (!utc && !Day && l.With.TryGetValue("TZID", out id) && !zones.TryGetValue(id, out zone)) try { named = TimeZoneInfo.FindSystemTimeZoneById(id); } catch (TimeZoneNotFoundException) { } catch (InvalidTimeZoneException) { }
            }
            When(When like, DateTime wall) { Wall = wall; Day = like.Day; utc = like.utc; zone = like.zone; named = like.named; here = like.here; }
            public When At(DateTime wall) { return new When(this, wall); }
            public static DateTime Moment(string v) { DateTime t; if (!DateTime.TryParseExact(v.TrimEnd('Z'), new[] { "yyyyMMdd'T'HHmmss", "yyyyMMdd", "yyyyMMdd'T'HHmm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) throw new FormatException("date"); return t; }
            static DateTime Utc(DateTime t, TimeZoneInfo z) { t = DateTime.SpecifyKind(t, DateTimeKind.Unspecified); if (z.IsInvalidTime(t)) t = t.AddHours(1); return TimeZoneInfo.ConvertTimeToUtc(t, z); }
            public DateTime AsUtc { get { return DateTime.SpecifyKind(utc ? Wall : zone != null ? Wall - zone.Offset(Wall) : Utc(Wall, named ?? here), DateTimeKind.Utc); } }
            /// <summary>On this PC's clock. A whole day is that day everywhere.</summary>
            public DateTime Here { get { return Day ? Wall : DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(AsUtc, here), DateTimeKind.Unspecified); } }
            public string Stamp { get { return Day ? Wall.ToString("yyyyMMdd", CultureInfo.InvariantCulture) : AsUtc.ToString("s", CultureInfo.InvariantCulture); } }
        }

        /// <summary>A time zone as the calendar itself describes it: Windows does not know the names most calendars use.</summary>
        sealed class Zone
        {
            sealed class Change { public DateTime Start; public TimeSpan From, To; public Rule Rule; public List<DateTime> Also; }
            readonly List<Change> changes; readonly Dictionary<int, List<KeyValuePair<DateTime, TimeSpan>>> years = new Dictionary<int, List<KeyValuePair<DateTime, TimeSpan>>>();
            public Zone(Block b)
            {
                changes = b.Inside.Where(x => x.One("DTSTART") != null && x.One("TZOFFSETTO") != null).Select(x => new Change { Start = When.Moment(x.Text("DTSTART")), To = Span(x.Text("TZOFFSETTO")), From = Span(x.One("TZOFFSETFROM") == null ? x.Text("TZOFFSETTO") : x.Text("TZOFFSETFROM")), Rule = x.One("RRULE") == null ? null : new Rule(x.One("RRULE").Value), Also = x.Where(l => l.Name == "RDATE").SelectMany(l => l.Value.Split(',')).Select(v => When.Moment(v.Split('/')[0])).ToList() }).OrderBy(c => c.Start).ToList(); if (changes.Count == 0) throw new FormatException("zone");
            }
            static TimeSpan Span(string s) { var m = Regex.Match(s, @"^([+-])(\d\d)(\d\d)(\d\d)?$"); if (!m.Success) throw new FormatException("offset"); var t = new TimeSpan(Whole(m.Groups[2].Value), Whole(m.Groups[3].Value), m.Groups[4].Success ? Whole(m.Groups[4].Value) : 0); return m.Groups[1].Value == "-" ? -t : t; }
            public TimeSpan Offset(DateTime wall)
            {
                List<KeyValuePair<DateTime, TimeSpan>> known; if (!years.TryGetValue(wall.Year, out known))
                {
                    known = new List<KeyValuePair<DateTime, TimeSpan>>(); DateTime end = new DateTime(wall.Year, 12, 31), begin = end.AddYears(-2);
                    foreach (var c in changes)
                    {
                        var on = new List<DateTime> { c.Start }; on.AddRange(c.Also); if (c.Rule != null) { var late = c.Rule.From(c.Start, begin, end).Where(t => !c.Rule.Over(t - c.From)).ToList(); on.AddRange(late.Count > 0 ? late : c.Rule.From(c.Start, c.Start, end).TakeWhile(t => !c.Rule.Over(t - c.From)).ToList()); }
                        foreach (var t in on.Where(t => t <= end)) known.Add(new KeyValuePair<DateTime, TimeSpan>(t, c.To));
                    }
                    known = known.OrderBy(k => k.Key).ToList(); years[wall.Year] = known;
                }
                var last = known.Where(k => k.Key <= wall).ToList(); return last.Count > 0 ? last[last.Count - 1].Value : changes[0].From;
            }
        }

        /// <summary>How something repeats.</summary>
        sealed class Rule
        {
            readonly string freq; readonly int every = 1, count; readonly DateTime? until; readonly bool untilDay, untilUtc; readonly List<KeyValuePair<int, DayOfWeek>> days = new List<KeyValuePair<int, DayOfWeek>>(); readonly List<int> dates = new List<int>(), months = new List<int>(), pick = new List<int>(); readonly DayOfWeek week = DayOfWeek.Monday;
            static readonly string[] Names = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };
            static DayOfWeek Named(string s) { int i = Array.IndexOf(Names, s); if (i < 0) throw new FormatException("day"); return (DayOfWeek)i; }
            public Rule(string text)
            {
                foreach (var p in text.Trim().ToUpperInvariant().Split(';').Select(x => x.Split('=')).Where(x => x.Length == 2))
                {
                    string v = p[1]; Func<List<int>> numbers = () => v.Split(',').Select(Whole).ToList();
                    switch (p[0])
                    {
                        case "FREQ": freq = v; break; case "INTERVAL": every = Math.Max(1, Whole(v)); break; case "COUNT": count = Math.Max(1, Whole(v)); break; case "WKST": week = Named(v); break;
                        case "UNTIL": until = When.Moment(v); untilDay = v.Length == 8; untilUtc = v.EndsWith("Z", StringComparison.Ordinal); break; case "BYMONTHDAY": dates = numbers(); break; case "BYMONTH": months = numbers(); break; case "BYSETPOS": pick = numbers(); break;
                        case "BYDAY": foreach (var d in v.Split(',')) { if (d.Length < 2) throw new FormatException("day"); days.Add(new KeyValuePair<int, DayOfWeek>(d.Length == 2 ? 0 : Whole(d.Substring(0, d.Length - 2)), Named(d.Substring(d.Length - 2)))); } break;
                    }
                }
            }
            /// <summary>Whether a moment is past the last one.</summary>
            public bool Over(When w) { return until != null && (untilDay ? w.Wall.Date > until.Value : (untilUtc && !w.Day ? w.AsUtc : w.Wall) > until.Value); }
            public bool Over(DateTime utc) { return until != null && utc > until.Value; }

            /// <summary>The moments themselves, on the clock they were written for. Skips the years before "from" where nothing needs counting.</summary>
            public IEnumerable<DateTime> From(DateTime start, DateTime from, DateTime to)
            {
                int n = 0; if (count > 0 || start >= from) { if (start <= to) yield return start; n = 1; if (count == 1) yield break; }
                double gone = (from - start).TotalDays, one = freq == "DAILY" ? 1 : freq == "WEEKLY" ? 7 : freq == "MONTHLY" ? 31 : freq == "YEARLY" ? 366 : 0; if (one == 0) { if (n == 0) yield return start; yield break; }
                long skip = count > 0 || gone <= 0 ? 0 : Math.Max(0, (long)(gone / one / every) - 1);
                for (long i = skip; i < skip + 40000; i++)
                {
                    DateTime first; List<DateTime> on; long step = i * every; if (step * one > 3000000) yield break;
                    if (freq == "DAILY") { first = start.Date.AddDays(step); on = new List<DateTime> { first }.Where(d => (days.Count == 0 || days.Any(k => k.Value == d.DayOfWeek)) && Date(d)).ToList(); }
                    else if (freq == "WEEKLY") { first = start.Date.AddDays(-(((int)start.DayOfWeek - (int)week + 7) % 7) + step * 7); on = Enumerable.Range(0, 7).Select(k => first.AddDays(k)).Where(d => days.Count == 0 ? d.DayOfWeek == start.DayOfWeek : days.Any(k => k.Value == d.DayOfWeek)).ToList(); }
                    else if (freq == "MONTHLY") { if (start.Year + step / 12 > 9000) yield break; first = new DateTime(start.Year, start.Month, 1).AddMonths((int)step); on = In(first, first.AddMonths(1), start); }
                    else { if (start.Year + step > 9000) yield break; first = new DateTime(start.Year + (int)step, 1, 1); on = months.Count > 0 ? months.Where(m => m >= 1 && m <= 12).OrderBy(m => m).SelectMany(m => In(first.AddMonths(m - 1), first.AddMonths(m), start)).ToList() : days.Count > 0 && dates.Count == 0 ? In(first, first.AddYears(1), start) : dates.Count > 0 ? Enumerable.Range(0, 12).SelectMany(m => In(first.AddMonths(m), first.AddMonths(m + 1), start)).ToList() : In(first.AddMonths(start.Month - 1), first.AddMonths(start.Month), start); }
                    if (first > to) yield break; if (months.Count > 0) on = on.Where(d => months.Contains(d.Month)).ToList(); if (pick.Count > 0) { var set = on; on = pick.Select(k => k > 0 ? k - 1 : set.Count + k).Where(k => k >= 0 && k < set.Count).Distinct().OrderBy(k => k).Select(k => set[k]).ToList(); }
                    foreach (var d in on) { var t = d + start.TimeOfDay; if (t <= start) continue; if (count > 0 && n >= count) yield break; n++; if (t > to) yield break; if (t >= from) yield return t; }
                }
            }
            bool Date(DateTime d) { return dates.Count == 0 || dates.Contains(d.Day) || dates.Contains(d.Day - DateTime.DaysInMonth(d.Year, d.Month) - 1); }
            /// <summary>The days of a month, or of a year, that the rule names; without any, the same date as the first.</summary>
            List<DateTime> In(DateTime a, DateTime b, DateTime start)
            {
                var all = new List<DateTime>(); for (var d = a; d < b; d = d.AddDays(1)) all.Add(d); if (days.Count == 0) return all.Where(d => dates.Count > 0 ? Date(d) : d.Day == start.Day).ToList();
                return all.Where(d => Date(d) && days.Any(k => k.Value == d.DayOfWeek && (k.Key == 0 || k.Key == (d - a).Days / 7 + 1 || -k.Key == ((b - d).Days - 1) / 7 + 1))).ToList();
            }
        }
    }
}
