using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>
    /// The connected calendars: their private links, kept unreadable to anyone but this Windows user, and fetched every five minutes.
    /// This is the only thing in the program that uses the internet, and it only ever asks for the links somebody pasted in (NFR-004). A link is never logged or shown again.
    /// </summary>
    sealed class Calendars
    {
        public sealed class Entry { public string Name = "", Secret = ""; internal string Link; internal bool Busy, Lost; internal int Refused; }
        public sealed class Answer { public List<CalEvent> Events; public string Name = "", Problem; /* the site says no, rather than there being no connection */ public bool Refused; }
        const double Every = 300; const int Largest = 40 * 1024 * 1024;
        readonly SavedFile file; List<Entry> all = new List<Entry>(); readonly Agenda agenda; readonly Action<Action> home; DateTime asked = DateTime.MinValue;
        /// <summary>A calendar that used to work has stopped answering.</summary>
        public event Action<string> Lost = delegate { };
        /// <summary>Fetches a link. Tests put something else here.</summary>
        public Func<string, string> Get = Fetch;

        /// <param name="home">runs something on the thread the program lives on</param>
        public Calendars(string path, Agenda agenda, Action<Action> home)
        {
            this.agenda = agenda; this.home = home;
            file = new SavedFile(path, text => { var was = new JavaScriptSerializer().Deserialize<List<Entry>>(text); if (was == null || was.Any(e => e == null || e.Secret == null)) throw new FormatException(); foreach (var e in was) { e.Link = Open(e.Secret); e.Lost = e.Link == null; } all.InsertRange(0, was); });
        }
        public IList<Entry> All { get { return all; } }
        static readonly byte[] Salt = Encoding.ASCII.GetBytes("PerchPixies calendar");
        static string Seal(string link) { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(link), Salt, DataProtectionScope.CurrentUser)); }
        static string Open(string secret) { try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret), Salt, DataProtectionScope.CurrentUser)); } catch (CryptographicException) { return null; } catch (FormatException) { return null; } }
        void Save() { file.Write(() => new JavaScriptSerializer().Serialize(all)); }

        /// <summary>Once a second or so.</summary>
        public void Beat(DateTime now, bool on)
        {
            file.Beat(); if (!on || Math.Abs((now - asked).TotalSeconds) < Every) return; asked = now;
            foreach (var one in all.Where(e => e.Link != null && !e.Busy).ToList()) { var e = one; e.Busy = true; Ask(e.Link, a => { e.Busy = false; if (all.Contains(e)) Took(e, a); }); }
        }
        void Took(Entry e, Answer a)
        {
            if (a.Events != null) { e.Refused = 0; e.Lost = false; agenda.Take(e.Secret, a.Events); return; } // without an answer the last known events stay
            e.Refused = a.Refused ? e.Refused + 1 : 0; if (e.Refused == 3) { e.Lost = true; Lost(e.Name); }
        }
        void Ask(string link, Action<Answer> then) { ThreadPool.QueueUserWorkItem(o => { var a = Look(link); home(() => then(a)); }); }
        Answer Look(string link)
        {
            try { string text = Get(link); var now = DateTime.Now; return new Answer { Events = Ics.Read(text, now.AddDays(-1), now.AddDays(8)), Name = Ics.Name(text) }; }
            catch (FormatException) { return new Answer { Refused = true, Problem = "That opens a page, not a calendar. Look for the link that ends in .ics, as in the steps above." }; }
            catch (WebException e) { var r = e.Response as HttpWebResponse; int code = r == null ? 0 : (int)r.StatusCode; bool no = code >= 400 && code < 500 && code != 408 && code != 429; return new Answer { Refused = no, Problem = no ? "The calendar says no to that link. Copy it again, all of it." : "I can't reach that calendar right now. Is the internet working?" }; }
            catch (Exception) { return new Answer { Problem = "I can't reach that calendar right now. Is the internet working?" }; }
        }

        /// <summary>The link as it will be asked for, or null when it is not one. Only encrypted connections.</summary>
        public static string Clean(string typed)
        {
            string s = (typed ?? "").Trim().Trim('<', '>', '"'); if (s.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(9); if (s.StartsWith("webcals://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(10);
            Uri u; return Uri.TryCreate(s, UriKind.Absolute, out u) && u.Scheme == "https" && u.Host.Contains(".") ? u.AbsoluteUri : null;
        }
        /// <summary>Tries a link, and keeps it if there is a calendar behind it. Tells how that went: the entry, or null and why not.</summary>
        public void Connect(string typed, Action<Entry, string> then)
        {
            string link = Clean(typed); if (link == null) { then(null, "That isn't a calendar link. It should start with https:// or webcal://"); return; } if (all.Any(e => e.Link == link)) { then(null, "That calendar is already connected."); return; }
            Ask(link, a => { if (a.Events == null) { then(null, a.Problem); return; } var e = new Entry { Name = Called(a.Name, link), Link = link, Secret = Seal(link) }; all.Add(e); Save(); agenda.Take(e.Secret, a.Events); int n = a.Events.Count(x => !x.AllDay && x.Start > DateTime.Now); then(e, n == 0 ? "Connected. Nothing with a time in the coming week." : "Connected. " + n + (n == 1 ? " event" : " events") + " in the coming week."); });
        }
        static string Called(string name, string link) { if (name != "" && name.Length <= 60) return name; string h = new Uri(link).Host; return h.Contains("outlook") || h.Contains("office") ? "Outlook" : h.Contains("icloud") ? "iCloud" : h.Contains("todoist") ? "Todoist" : h.Contains("ticktick") ? "TickTick" : h.Contains("google") ? "Google" : h; }
        public void Disconnect(Entry e) { all.Remove(e); agenda.Forget(e.Secret); Save(); }

        static string Fetch(string link)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; // left alone, a program built this way still offers versions that are no longer safe
            for (int hop = 0; hop < 6; hop++)
            {
                var r = (HttpWebRequest)WebRequest.Create(link); r.AllowAutoRedirect = false; r.UserAgent = "PerchPixies"; r.Accept = "text/calendar, */*"; r.Timeout = r.ReadWriteTimeout = 20000; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; r.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using (var a = (HttpWebResponse)r.GetResponse())
                {
                    if ((int)a.StatusCode >= 300 && (int)a.StatusCode < 400) { Uri to; if (!Uri.TryCreate(new Uri(link), a.Headers["Location"] ?? "", out to) || to.Scheme != "https") throw new FormatException("moved"); link = to.AbsoluteUri; continue; }
                    using (var s = a.GetResponseStream()) using (var m = new MemoryStream()) { var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > Largest) throw new FormatException("too big"); } return new UTF8Encoding(false).GetString(m.ToArray()); }
                }
            }
            throw new FormatException("moved too often");
        }
    }
}
