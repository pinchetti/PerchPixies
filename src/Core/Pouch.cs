using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PerchPixies.Core
{
    public sealed class Thought { public string Text; public DateTime Created; public DateTime? Due; public int RepeatMinutes; }

    /// <summary>The thoughts Johnny is holding, saved on this PC until they are done.</summary>
    public sealed class Pouch
    {
        readonly string file; readonly List<Thought> held = new List<Thought>();
        public IList<Thought> Held { get { return held; } }

        public Pouch(string file)
        {
            this.file = file;
            if (!File.Exists(file)) return;
            try
            {
                foreach (var d in new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(file)))
                    held.Add(new Thought { Text = (string)d["text"], Created = Date(d["created"]).Value, Due = Date(d["due"]), RepeatMinutes = Convert.ToInt32(d["repeat"]) });
            }
            catch (Exception)
            {
                held.Clear(); File.Delete(file + ".damaged"); File.Move(file, file + ".damaged");
            }
        }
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

        public static string LateNote(Thought t, DateTime now)
        {
            if (t.Due == null || now - t.Due.Value < TimeSpan.FromMinutes(2)) return "";
            string when = TimeParser.Say(t.Due.Value, 0, now);
            return "This was for " + (when.StartsWith("today, ") ? when.Substring(7) : when) + ". Sorry I'm late!";
        }

        void Save()
        {
            var rows = held.Select(t => new Dictionary<string, object> { { "text", t.Text }, { "created", Date(t.Created) }, { "due", Date(t.Due) }, { "repeat", t.RepeatMinutes } }).ToList();
            string tmp = file + ".new"; Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(rows));
            if (File.Exists(file)) File.Replace(tmp, file, null); else File.Move(tmp, file);
        }
    }
}
