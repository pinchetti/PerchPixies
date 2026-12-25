using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PerchPixies.Core
{
    /// <summary>What is coming up in the connected calendars, and when to say so (REQ-100). Whoever fetches the calendars hands them over with Take.</summary>
    public sealed class Agenda
    {
        /// <summary>Minutes after the start that a nudge still makes sense.</summary>
        const double Late = 3;
        readonly Settings s; readonly Dictionary<string, List<CalEvent>> from = new Dictionary<string, List<CalEvent>>(); readonly HashSet<string> told = new HashSet<string>();
        public Agenda(Settings s) { this.s = s; }
        public void Take(string calendar, List<CalEvent> events) { from[calendar] = events; }
        public void Forget(string calendar) { from.Remove(calendar); }

        /// <summary>Everything with a time, earliest first; an event that is in two calendars counts once.</summary>
        IEnumerable<CalEvent> Timed { get { return from.Values.SelectMany(l => l).Where(e => !e.AllDay).GroupBy(e => e.Title + "|" + e.Start.ToString("s", CultureInfo.InvariantCulture)).Select(g => g.FirstOrDefault(e => e.Link != null) ?? g.First()).OrderBy(e => e.Start); } }
        bool Near(CalEvent e, DateTime now) { return e.Start.AddMinutes(-s.CalendarMinutes) <= now && now < e.Start.AddMinutes(Late); }
        public CalEvent Due(DateTime now) { return !s.CalendarOn ? null : Timed.FirstOrDefault(e => Near(e, now) && !told.Contains(e.Key)); }
        /// <summary>In a meeting, or about to be: no moment to suggest a task (REQ-103).</summary>
        public bool Taken(DateTime now) { return s.CalendarOn && Timed.Any(e => !e.Free && e.End - e.Start <= TimeSpan.FromHours(4) && e.Start.AddMinutes(-s.CalendarMinutes) <= now && now < e.End); }
        /// <summary>What is still to come on a day.</summary>
        public List<CalEvent> On(DateTime day, DateTime now) { return Timed.Where(e => e.Start.Date == day.Date && e.Start.AddMinutes(Late) > now).ToList(); }

        public Card Card(CalEvent e)
        {
            string key = e.Key; Action<DateTime> tell = now => told.Add(key); var ok = new Choice("OK", tell); var all = new List<Choice> { ok }; if (e.Link != null) all.Insert(0, new Choice("Join", tell, false, e.Link) { Opened = "Opening your call.", Stuck = "I couldn't open that link." });
            return new Card { About = e, Nudge = Nudge.Event, Text = e.Title, Live = now => e.Title + " " + Soon(e.Start, now), Small = now => At(e.Start) + (e.End > e.Start ? " to " + At(e.End) : ""), Name = e.Title, When = At(e.Start), Stands = now => s.CalendarOn && Near(e, now) && Timed.Any(x => x.Key == key), InHand = all, InMenu = all };
        }
        static string Soon(DateTime start, DateTime now) { double m = Math.Ceiling((start - now).TotalMinutes); return m <= 0 ? "is starting now" : m == 1 ? "starts in 1 minute" : "starts in " + m + " minutes"; }
        public static string At(DateTime t) { return t.ToString("h:mm ", CultureInfo.InvariantCulture) + (t.Hour < 12 ? "am" : "pm"); }
    }
}
