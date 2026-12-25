using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace PerchPixies.Core
{
    /// <summary>
    /// One small file the pet remembers something in. The file on disk is always a whole one: a new version is finished beside it before it takes its place.
    /// A file that is busy is not a damaged one: it is tried again until it opens, and never written over unread. One that makes no sense is kept beside it as ".damaged".
    /// Whoever uses this says only what the text means. Call Beat every second or so; whatever could not be read or written is tried again then.
    /// </summary>
    public sealed class SavedFile
    {
        /// <summary>Told once when a file starts giving trouble. Never told what is in it.</summary>
        public static Action<Exception> Trouble = delegate { };
        readonly string path; readonly Action<string> understand; readonly List<string> lines = new List<string>(); Func<string> owed; bool unread, damaged, troubled;

        /// <summary>For a file that is only added to.</summary>
        public SavedFile(string path) { this.path = path; }
        /// <param name="understand">takes in the text, or throws if it makes no sense. Not called when there is no file; called later if the file is busy now</param>
        public SavedFile(string path, Action<string> understand) : this(path) { this.understand = understand; IsNew = !File.Exists(path); unread = !IsNew; for (int i = 0; unread && i < 20; i++) { if (i > 0) Thread.Sleep(50); Open(i == 19); } }
        /// <summary>There was no file yet.</summary>
        public bool IsNew { get; private set; }

        /// <param name="text">asked for at the moment of writing, so a later try saves the latest</param>
        public void Write(Func<string> text) { owed = text; Try(5); }
        public void Add(string line) { lines.Add(line); Try(5); }
        public void Beat() { Try(1); }

        void Try(int times)
        {
            if (unread) Open(false); if (unread) return;
            for (int i = 0; i < times && (owed != null || lines.Count > 0); i++) { if (i > 0) Thread.Sleep(30); try { Save(); troubled = false; } catch (Exception e) { if (!Busy(e)) throw; if (i == times - 1) Tell(e); } }
        }
        void Open(bool tell)
        {
            string text; try { if (!File.Exists(path)) { unread = false; return; } text = File.ReadAllText(path); } catch (Exception e) { if (!Busy(e)) throw; if (tell) Tell(e); return; }
            unread = false; try { understand(text); } catch (Exception e) { Trouble(e); damaged = true; try { SetAside(); } catch (Exception x) { if (!Busy(x)) throw; } } // if it cannot be moved now, it is before the next save
        }
        void SetAside() { string to = path + ".damaged"; for (int n = 2; File.Exists(to); n++) to = path + ".damaged" + n; if (File.Exists(path)) File.Move(path, to); damaged = false; }
        void Save()
        {
            if (damaged) SetAside();
            if (lines.Count > 0) { File.AppendAllText(path, string.Concat(lines), new UTF8Encoding(false)); lines.Clear(); }
            if (owed == null) return; Directory.CreateDirectory(Path.GetDirectoryName(path)); string made = path + ".new"; var b = new UTF8Encoding(false).GetBytes(owed());
            using (var f = new FileStream(made, FileMode.Create, FileAccess.Write)) { f.Write(b, 0, b.Length); f.Flush(true); } // on the disk itself before it counts, in case the power goes
            if (File.Exists(path)) File.Replace(made, path, null); else File.Move(made, path); owed = null;
        }
        static bool Busy(Exception e) { return e is IOException || e is UnauthorizedAccessException; }
        void Tell(Exception e) { if (!troubled) Trouble(e); troubled = true; }
    }
}
