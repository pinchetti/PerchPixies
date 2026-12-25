using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>Picks who comes on screen. One broken character must never keep the others away (REQ-028.3).</summary>
    public static class Casting
    {
        /// <summary>Always tried after the one that was asked for, in this order; anyone else in the folder comes last.</summary>
        static readonly string[] Trusted = { "johnny", "virgo" };

        /// <summary>Everyone in the characters folder, by folder name.</summary>
        public static IEnumerable<string> Everyone(string root)
        { return Directory.Exists(root) ? Directory.GetDirectories(root).Where(d => File.Exists(Path.Combine(d, "character.json"))).Select(Path.GetFileName) : new string[0]; }

        /// <summary>Reads a character and has it draw once, so a fault shows now and not once it is the only one left on screen.</summary>
        public static Character Try(string root, string name, Action<Exception> note)
        {
            try
            {
                if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
                var c = new Character(Path.Combine(root, name)); var p = new Painter(c); p.Draw(c.Clips["rest"], new Mood { Still = true }, 1, false); return p.Out.Any(x => x != 0) ? c : null;
            }
            catch (Exception e) { if (note != null) note(e); return null; }
        }

        /// <summary>The character asked for or, if that one cannot come, the first that can. Null if nobody can.</summary>
        public static Character Pick(string root, string wanted, ICollection<string> failed, Action<Exception> note, out string who)
        {
            foreach (var n in new[] { wanted }.Concat(Trusted).Concat(Everyone(root)).Distinct().Where(n => !failed.Contains(n))) { var c = Try(root, n, note); if (c != null) { who = n; return c; } }
            who = null; return null;
        }
        public static string Title(string folder) { return string.IsNullOrEmpty(folder) ? "That character" : char.ToUpper(folder[0]) + folder.Substring(1); }
    }
}
