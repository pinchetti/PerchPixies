using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PerchPixies.Core
{
    public sealed class PlanTask
    {
        public string Id, Title, Note = "", Button = "Start", Link; public double Hours;
        /// <summary>Times of day to leave it alone, as "HH:mm" from and to.</summary>
        public List<string[]> Quiet = new List<string[]>();
    }
    public enum TaskAnswer { Start, Later, NotToday, Done }

    /// <summary>
    /// Today's tasks, read from a file some planner writes each morning (docs/tasks-file.md), and when to bring up the next one.
    /// They are spread over what is left of the day, best first. Remembers the answers, so a restart does not ask again.
    /// </summary>
    public sealed class DayPlan
    {
        /// <summary>Minutes between two tasks: never closer, never further apart.</summary>
        public const double Closest = 45, Furthest = 180;
        sealed class Memory { public string Day = "", Next = ""; public List<string> Away = new List<string>(), Later = new List<string>(); }
        readonly Settings s; readonly SavedFile file; SavedFile done; Memory mind = new Memory(); List<PlanTask> tasks = new List<PlanTask>(); readonly HashSet<string> ticked = new HashSet<string>();
        string day = "", ticks = ""; DateTime looked = DateTime.MinValue, planStamp, ticksStamp; string planRead = "", ticksRead = "";
        /// <param name="file">where today's answers are kept</param>
        public DayPlan(Settings s, string file)
        {
            this.s = s; this.file = new SavedFile(file, text => { var was = new JavaScriptSerializer().Deserialize<Memory>(text); if (was == null) throw new FormatException(); mind = was; });
        }
        static string Day(DateTime t) { return t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
        public bool Used { get { return !string.IsNullOrEmpty(s.TasksFile); } }

        /// <summary>Looks at the files again every few seconds, and starts afresh on a new day.</summary>
        public void Beat(DateTime now)
        {
            if (mind.Day != Day(now)) { mind = new Memory { Day = Day(now) }; looked = DateTime.MinValue; }
            if (Math.Abs((now - looked).TotalSeconds) < 5) return; looked = now; file.Beat(); if (done != null) done.Beat();
            if (!Used) { tasks.Clear(); planRead = ""; return; }
            Fresh(s.TasksFile, ref planRead, ref planStamp, ReadPlan); if (ticks != "") Fresh(ticks, ref ticksRead, ref ticksStamp, t => ReadTicks(t, now)); else ticked.Clear();
        }
        /// <summary>Reads a file if it has changed. One that is missing or half written leaves things as they were, and is tried again.</summary>
        static void Fresh(string path, ref string read, ref DateTime stamp, Action<string> take)
        {
            try { if (!File.Exists(path)) return; var at = File.GetLastWriteTimeUtc(path); if (read == path && at == stamp) return; take(File.ReadAllText(path)); read = path; stamp = at; } catch (Exception) { }
        }
        static string Text(Dictionary<string, object> d, string key) { object o; return d.TryGetValue(key, out o) && o is string ? (string)o : ""; }
        void ReadPlan(string text)
        {
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text); var all = new List<PlanTask>();
            foreach (Dictionary<string, object> t in (System.Collections.IEnumerable)d["tasks"])
            {
                var p = new PlanTask { Id = Text(t, "id"), Title = Text(t, "title").Trim(), Note = Text(t, "note"), Link = Safe(Text(t, "link")) }; if (p.Id == "" || p.Title == "") continue; if (Text(t, "button") != "") p.Button = Text(t, "button");
                object o; if (t.TryGetValue("hours", out o) && o != null) p.Hours = Convert.ToDouble(o, CultureInfo.InvariantCulture);
                if (t.TryGetValue("quiet", out o) && o != null) foreach (System.Collections.IEnumerable q in (System.Collections.IEnumerable)o) p.Quiet.Add(q.Cast<string>().ToArray());
                all.Add(p);
            }
            tasks = all; day = Text(d, "date"); if (ticks != Text(d, "done_file")) { ticks = Text(d, "done_file"); done = ticks == "" ? null : new SavedFile(ticks); ticksRead = ""; ticked.Clear(); }
        }
        void ReadTicks(string text, DateTime now)
        {
            ticked.Clear(); var j = new JavaScriptSerializer();
            foreach (var line in text.Split('\n').Where(l => l.Trim() != "")) try { var d = j.Deserialize<Dictionary<string, object>>(line); if (Text(d, "date") != Day(now)) continue; if (!d.ContainsKey("done") || (bool)d["done"]) ticked.Add(Text(d, "item_id")); else ticked.Remove(Text(d, "item_id")); } catch (Exception) { }
        }
        /// <summary>Only links into the Claude app are ever opened, whatever the file says.</summary>
        static string Safe(string link) { return link.StartsWith("claude://", StringComparison.Ordinal) && link.All(c => c > ' ' && c < 127 && c != '"' && c != '<' && c != '>') ? link : null; }

        /// <summary>What is still to do today, best first; the ones put off come last.</summary>
        public List<PlanTask> Open(DateTime now)
        { return !Used || day != Day(now) || mind.Day != day ? new List<PlanTask>() : tasks.Where(t => !ticked.Contains(t.Id) && !mind.Away.Contains(t.Id)).OrderBy(t => mind.Later.IndexOf(t.Id)).ToList(); }

        /// <summary>The task to bring up at this moment, or null.</summary>
        public PlanTask Due(DateTime now)
        {
            if (!s.TasksOn || now.Hour < s.TasksFrom || now.Hour >= s.TasksUntil) return null; DateTime next; if (DateTime.TryParseExact(mind.Next, "s", CultureInfo.InvariantCulture, DateTimeStyles.None, out next) && now < next) return null;
            string at = now.ToString("HH:mm", CultureInfo.InvariantCulture); return Open(now).FirstOrDefault(t => !t.Quiet.Any(q => q.Length == 2 && string.CompareOrdinal(q[0], at) <= 0 && string.CompareOrdinal(at, q[1]) < 0));
        }

        /// <summary>A task as a card (REQ-091, REQ-092).</summary>
        public Card Card(PlanTask t)
        {
            Func<string, TaskAnswer, Choice> to = (say, a) => new Choice(say, now => Reply(t, a, now), a == TaskAnswer.Done, a == TaskAnswer.Start ? t.Link : null); var start = t.Link == null ? new Choice[0] : new[] { to(t.Button, TaskAnswer.Start) }; Choice later = to("Later", TaskAnswer.Later), not = to("Not today", TaskAnswer.NotToday), done = to("Done", TaskAnswer.Done);
            return new Card { About = t, Nudge = Nudge.Task, Text = "Next up: " + t.Title, Small = now => t.Note, Name = t.Title, Stands = now => s.TasksOn && Open(now).Contains(t), IfIgnored = later, InHand = start.Concat(new[] { later, not, done }).ToList(), InMenu = start.Concat(new[] { done, not }).ToList() };
        }

        void Reply(PlanTask t, TaskAnswer a, DateTime now)
        {
            mind.Later.Remove(t.Id); if (a == TaskAnswer.Later) mind.Later.Add(t.Id); else if (!mind.Away.Contains(t.Id)) mind.Away.Add(t.Id); if (a == TaskAnswer.Done) Tick(t, now);
            double left = (now.Date.AddHours(s.TasksUntil) - now).TotalMinutes, gap = left / (Open(now).Count + 1); if (a == TaskAnswer.Start) gap = Math.Max(gap, t.Hours * 60); // no new one while this one is being done
            mind.Next = now.AddMinutes(Math.Max(Closest, Math.Min(Furthest, gap))).ToString("s", CultureInfo.InvariantCulture);
            file.Write(() => new JavaScriptSerializer().Serialize(mind));
        }
        /// <summary>Ticks it off in the planner's own list as well.</summary>
        void Tick(PlanTask t, DateTime now)
        {
            if (done == null) return; var row = new Dictionary<string, object> { { "item_id", t.Id }, { "date", Day(now) }, { "done", true } };
            done.Add(new JavaScriptSerializer().Serialize(row) + "\n");
        }
    }
}
