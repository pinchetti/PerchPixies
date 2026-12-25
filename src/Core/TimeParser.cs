using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace PerchPixies.Core
{
    public enum TimeStatus { None, Understood, Unclear }

    public sealed class ParsedThought
    {
        public TimeStatus Status; public DateTime? Due; public int RepeatMinutes; public string Text;
    }

    /// <summary>Finds the time inside a typed thought (REQ-051.1). Plain rules, no internet.</summary>
    public static class TimeParser
    {
        const RegexOptions O = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        const string Num = @"(?:\d+(?:\.\d+)?|an?|one|two|three|four|five|six|seven|eight|nine|ten|fifteen|twenty|thirty|forty|forty-five|fifty|sixty|ninety)";
        const string Unit = @"(?:minutes?|mins?|m|hours?|hrs?|hr|h|days?|weeks?)";
        const string DayName = @"(?:mon|tues?|wed(?:nes)?|thu(?:rs?)?|fri|sat(?:ur)?|sun)(?:day)?";
        static readonly string[] Words = { "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };

        static readonly Regex In = new Regex(@"\bin\s+(?:(?<half>half\s+an?\s+hour)|(?<n>" + Num + @")\s*(?<u>" + Unit + @")\b(?<ah>\s+and\s+a\s+half)?(?:\s+(?:and\s+)?(?<n2>\d+)\s*(?<u2>minutes?|mins?|m)\b)?)", O);
        static readonly Regex Every = new Regex(@"\bevery\s+(?:(?<half>half\s+(?:an?\s+)?hour)|(?:(?<n>" + Num + @")\s*)?(?<u>" + Unit + @")\b|(?<dn>" + DayName + @")\b)|\b(?<daily>daily|hourly)\b", O);
        static readonly Regex Vague = new Regex(@"\b(?:in\s+a\s+(?:bit|while|moment|sec(?:ond)?)|in\s+a\s+(?:few|couple(?:\s+of)?)\s+\w+|later(?:\s+(?:on|today))?|soon|some\s?time|next\s+(?:week|month|year))\s*$|\bsome\s?time\s+(?:today|tomorrow|this|next)\b", O);
        static readonly Regex Day = new Regex(@"\b(?:(?<rel>today|tomorrow|tonight|this\s+(?:morning|afternoon|evening))(?:\s+(?<part>morning|afternoon|evening|night))?|(?:(?:on|this|next)\s+)?(?<dn>(?:mon|tues|wednes|thurs|fri|satur|sun)day)(?:\s+(?<part>morning|afternoon|evening|night))?)\b", O);
        const string Ap = @"(?:\s*(?<ap>[ap])\.?m\b\.?)";
        static readonly Regex Clock = new Regex(
            @"\bat\s+(?:(?<word>noon|midday|midnight)\b|(?<rel>half\s+past|quarter\s+past|quarter\s+to)\s+(?<h>\d{1,2})\b" + Ap + @"?|(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?(?![\d:])" + Ap + @"?(?!\s*(?:percent|%|degrees|dollars|x\b)))" +
            @"|\b(?<h>\d{1,2})(?:[:.](?<m>\d{2}))?" + Ap + @"|\b(?<h>\d{1,2}):(?<m>\d{2})\b", O);

        public static ParsedThought Parse(string text, DateTime now)
        {
            string left = (text ?? "").Trim(); var r = new ParsedThought { Text = left };
            var bad = new ParsedThought { Status = TimeStatus.Unclear, Text = left };
            Match m;

            m = Every.Match(left);
            if (m.Success)
            {
                left = Cut(left, m);
                double mins = m.Groups["half"].Success ? 30 : m.Groups["daily"].Success ? (m.Value.ToLowerInvariant() == "daily" ? 1440 : 60)
                    : m.Groups["dn"].Success ? 7 * 1440 : Number(m.Groups["n"].Success ? m.Groups["n"].Value : "one") * UnitMinutes(m.Groups["u"].Value);
                if (mins < 1 || mins > 60 * 24 * 366) return bad;
                r.RepeatMinutes = (int)Math.Round(mins);
                if (m.Groups["dn"].Success) left = left + " on " + FullDay(m.Groups["dn"].Value);
            }

            m = In.Match(left);
            if (m.Success)
            {
                double mins = m.Groups["half"].Success ? 30 : (Number(m.Groups["n"].Value) + (m.Groups["ah"].Success ? 0.5 : 0)) * UnitMinutes(m.Groups["u"].Value);
                if (m.Groups["n2"].Success) mins += double.Parse(m.Groups["n2"].Value, CultureInfo.InvariantCulture);
                if (mins <= 0 || mins > 60 * 24 * 366 * 5) return bad;
                return Finish(r, now.AddMinutes(mins), Cut(left, m));
            }

            DateTime? date = null; string part = null; bool tonight = false;
            m = Day.Match(left);
            if (m.Success)
            {
                string rel = m.Groups["rel"].Value.ToLowerInvariant(); part = m.Groups["part"].Success ? m.Groups["part"].Value.ToLowerInvariant() : null;
                if (m.Groups["dn"].Success)
                {
                    int want = Array.FindIndex(CultureInfo.InvariantCulture.DateTimeFormat.DayNames, d => d.Equals(m.Groups["dn"].Value, StringComparison.OrdinalIgnoreCase));
                    int ahead = (want - (int)now.DayOfWeek + 7) % 7; date = now.Date.AddDays(ahead);
                }
                else if (rel == "tomorrow") date = now.Date.AddDays(1);
                else { date = now.Date; if (rel == "tonight") { tonight = true; part = "night"; } else if (rel.StartsWith("this")) part = rel.Substring(4).Trim(); }
            }
            string noDay = m.Success ? Cut(left, m) : left;

            var c = Clock.Match(noDay);
            if (c.Success)
            {
                DateTime due; if (!Resolve(c, now, date, part, tonight, m.Success && m.Groups["dn"].Success, r.RepeatMinutes >= 1440, out due)) return bad;
                return Finish(r, due, Cut(noDay, c));
            }
            if (Vague.IsMatch(left)) return bad;
            if (date != null)
            {
                bool plainToday = m.Groups["rel"].Value.ToLowerInvariant() == "today" && part == null;
                // "today" or a weekday inside an ordinary sentence is not a time by itself
                if (plainToday || (m.Groups["dn"].Success && part == null && !Regex.IsMatch(m.Value, @"^(on|this|next)\s", O) && !AtEdge(left, m))) { r.Status = TimeStatus.None; return Ordinary(r, text); }
                double hour = part == "afternoon" ? 14 : part == "evening" ? 18 : part == "night" ? 19 : 9;
                var due = date.Value.AddHours(hour);
                if (due <= now) { if (m.Groups["dn"].Success) due = due.AddDays(7); else if (tonight && now.Hour < 23) due = now.AddHours(1); else return bad; }
                return Finish(r, due, noDay);
            }
            if (r.RepeatMinutes > 0) return Finish(r, now.AddMinutes(r.RepeatMinutes), left);
            return Ordinary(r, text);
        }

        static ParsedThought Ordinary(ParsedThought r, string text) { r.Status = TimeStatus.None; r.RepeatMinutes = 0; r.Text = (text ?? "").Trim(); return r; }

        static bool AtEdge(string s, Match m) { return m.Index == 0 || m.Index + m.Length >= s.Length; }

        static bool Resolve(Match c, DateTime now, DateTime? date, string part, bool tonight, bool weekday, bool daily, out DateTime due)
        {
            due = now; int h, min = 0; string word = c.Groups["word"].Value.ToLowerInvariant(), rel = c.Groups["rel"].Value.ToLowerInvariant(), ap = c.Groups["ap"].Value.ToLowerInvariant();
            bool exact = false;
            if (word != "") { h = word == "midnight" ? 24 : 12; exact = true; }
            else
            {
                h = int.Parse(c.Groups["h"].Value); if (c.Groups["m"].Success) min = int.Parse(c.Groups["m"].Value);
                if (h > 24 || min > 59 || (h == 24 && min > 0)) return false;
                if (ap != "") { if (h < 1 || h > 12) return false; h = h % 12 + (ap == "p" ? 12 : 0); exact = true; }
                else if (h > 12 || h == 0 || c.Groups["h"].Value.StartsWith("0")) exact = true;
                if (rel != "") { if (h > 12 && ap == "") return false; min = rel.StartsWith("half") ? 30 : rel.EndsWith("past") ? 15 : -15; }
            }
            double at = h * 60 + min;
            if (!exact)
            {
                if (tonight || part == "night" || part == "evening") at = h == 12 ? 24 * 60 + min : at + 720;
                else if (part == "afternoon") at = h == 12 ? at : at + 720;
                else if (part == "morning") at = h == 12 ? min : at;
                else if (h < 7) at += 720;                                     // "at 3" means the afternoon
                else if (!daily && (date == null || date == now.Date))
                {   // "at 8": whichever 8 o'clock comes next
                    var am = now.Date.AddMinutes(at);
                    if (h < 12 && am <= now && am.AddMinutes(720) > now) at += 720;
                }
            }
            due = (date ?? now.Date).AddMinutes(at);
            if (due <= now)
            {
                if (date == null) due = due.AddDays(1);
                else if (weekday) due = due.AddDays(7);
                else return false;
            }
            return true;
        }

        static ParsedThought Finish(ParsedThought r, DateTime due, string left)
        {
            left = Regex.Replace(left, @"\s+", " ").Trim(' ', ',', ';', '-');
            left = Regex.Replace(left, @"^(?:remind me to|remind me|to)\s+", "", O);
            left = Regex.Replace(left, @"\s+(?:at|on|by|to)$", "", O);
            r.Status = TimeStatus.Understood; r.Due = due.AddTicks(-(due.Ticks % TimeSpan.TicksPerSecond)); r.Text = left.Length == 0 ? "Reminder" : left; return r;
        }
        static string Cut(string s, Match m) { return (s.Substring(0, m.Index) + " " + s.Substring(m.Index + m.Length)).Trim(); }
        static string FullDay(string d) { d = d.ToLowerInvariant().Substring(0, 3); return CultureInfo.InvariantCulture.DateTimeFormat.DayNames.First(n => n.ToLowerInvariant().StartsWith(d)); }
        static double Number(string s)
        {
            s = s.ToLowerInvariant(); double v;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            if (s == "a" || s == "an") return 1;
            int i = Array.IndexOf(Words, s); if (i >= 0) return i + 1;
            switch (s) { case "fifteen": return 15; case "twenty": return 20; case "thirty": return 30; case "forty": return 40; case "forty-five": return 45; case "fifty": return 50; case "sixty": return 60; default: return 90; }
        }
        static double UnitMinutes(string u) { switch (char.ToLowerInvariant(u[0])) { case 'm': return 1; case 'h': return 60; case 'd': return 1440; default: return 7 * 1440; } }

        public static string Say(DateTime due, int repeat, DateTime now)
        {
            string t = due.ToString("h:mm ", CultureInfo.InvariantCulture) + (due.Hour < 12 ? "am" : "pm");
            int days = (due.Date - now.Date).Days;
            string day = days == 0 ? "today" : days == 1 ? "tomorrow" : days == -1 ? "yesterday" : due.ToString(due.Year == now.Year ? "ddd d MMM" : "ddd d MMM yyyy", CultureInfo.InvariantCulture);
            if (repeat <= 0) return day + ", " + t;
            string every = repeat % 10080 == 0 ? Many(repeat / 10080, "week") : repeat % 1440 == 0 ? Many(repeat / 1440, "day") : repeat % 60 == 0 ? Many(repeat / 60, "hour") : Many(repeat, "minute");
            return "every " + every + ", first " + (days == 0 ? "at " + t : day + ", " + t);
        }
        static string Many(int n, string unit) { return n == 1 ? unit : n + " " + unit + "s"; }

        public static readonly string[] ChoiceNames = { "10 minutes", "1 hour", "tomorrow morning" };
        public static DateTime Choice(int i, DateTime now)
        { return i == 0 ? now.AddMinutes(10) : i == 1 ? now.AddHours(1) : (now.Hour < 4 ? now.Date : now.Date.AddDays(1)).AddHours(9); }
    }
}
