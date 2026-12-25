using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace PerchPixies.Core
{
    public sealed class Thought { public string Text; public DateTime Created; public DateTime? Due; public int RepeatMinutes; }

    /// <summary>The thoughts Johnny is holding, saved on this PC until they are done.</summary>
    public sealed class Pouch
    {
        readonly SavedFile file; readonly List<Thought> held = new List<Thought>();
        public IList<Thought> Held { get { return held; } }

        public Pouch(string file) { this.file = new SavedFile(file, Take); }
        /// <summary>Tries again whatever could not be read or saved.</summary>
        public void Beat() { file.Beat(); }
        void Take(string text)
        { held.InsertRange(0, new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(text).Select(d => new Thought { Text = (string)d["text"], Created = Date(d["created"]).Value, Due = Date(d["due"]), RepeatMinutes = Convert.ToInt32(d["repeat"]) }).ToList()); }
        static DateTime? Date(object o) { return o == null ? (DateTime?)null : DateTime.ParseExact((string)o, "s", CultureInfo.InvariantCulture); }
        static string Date(DateTime? d) { return d == null ? null : d.Value.ToString("s", CultureInfo.InvariantCulture); }

        public Thought Add(string text, DateTime now, DateTime? due, int repeat)
        { var t = new Thought { Text = text, Created = now, Due = due, RepeatMinutes = repeat }; held.Add(t); Save(); return t; }
        public Thought NextDue(DateTime now) { return held.Where(t => t.Due != null && t.Due <= now).OrderBy(t => t.Due).FirstOrDefault(); }
        public void PutOff(Thought t, DateTime now, int minutes) { t.Due = now.AddMinutes(minutes); Save(); }
        public void Done(Thought t, DateTime now)
        {
            if (t.RepeatMinutes > 0 && t.Due != null)
            {
                long step = TimeSpan.FromMinutes(t.RepeatMinutes).Ticks, behind = Math.Max(0, (now - t.Due.Value).Ticks);
                t.Due = t.Due.Value.AddTicks((behind / step + 1) * step);
            }
            else held.Remove(t);
            Save();
        }
        public void Drop(Thought t) { held.Remove(t); Save(); }

        /// <summary>A thought as a card. Answered while it is out, a repeating one comes back next time; let go in the menu, it is gone for good.</summary>
        public Card Card(Thought t)
        {
            return new Card
            {
                About = t, Nudge = Nudge.Thought, Text = t.Text, Small = now => LateNote(t, now), Name = t.Text, Stands = now => held.Contains(t) && t.Due != null && t.Due <= now,
                InHand = new List<Choice> { new Choice("Done", now => Done(t, now), true), new Choice("10 more minutes", now => PutOff(t, now, 10)), new Choice("1 more hour", now => PutOff(t, now, 60)) },
                InMenu = new List<Choice> { new Choice("Done, let it go", now => Drop(t), true), new Choice("Remind me in 10 minutes", now => PutOff(t, now, 10)), new Choice("Remind me in 1 hour", now => PutOff(t, now, 60)) }
            };
        }
        /// <summary>Every thought held, the first due first.</summary>
        public List<Card> Cards(DateTime now) { return held.OrderBy(t => t.Due ?? DateTime.MaxValue).Select(t => { var c = Card(t); if (t.Due != null) c.When = TimeParser.Say(t.Due.Value, t.RepeatMinutes, now); return c; }).ToList(); }

        public static string LateNote(Thought t, DateTime now)
        {
            if (t.Due == null || now - t.Due.Value < TimeSpan.FromMinutes(2)) return "";
            string when = TimeParser.Say(t.Due.Value, 0, now);
            return "This was for " + (when.StartsWith("today, ") ? when.Substring(7) : when) + ". Sorry I'm late!";
        }

        void Save() { file.Write(Text); }
        string Text()
        { return new JavaScriptSerializer().Serialize(held.Select(t => new Dictionary<string, object> { { "text", t.Text }, { "created", Date(t.Created) }, { "due", Date(t.Due) }, { "repeat", t.RepeatMinutes } }).ToList()); }
    }
}
