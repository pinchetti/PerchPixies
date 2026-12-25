using System;
using System.Collections.Generic;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>What moves and draws a character. There are two kinds: a Puppet of painted pieces, and a CodeBody of joints. Whoever uses one need not know which.</summary>
    public interface IBody
    {
        /// <summary>Has clean edges of its own and is never turned into pixel art.</summary>
        bool Smooth { get; }
        /// <summary>Faces left by having the finished picture mirrored. Otherwise the body turns itself.</summary>
        bool Mirrors { get; }
        /// <summary>How far into the clip the last drawing was. Behind the time asked for when getting up came first.</summary>
        double Now { get; }
        double LengthOf(Clip clip);
        /// <summary>Seconds the last drawing may stay on screen.</summary>
        double Gap(Clip clip, bool near);
        /// <param name="card">something to hold up for this clip, or null</param>
        void Draw(Clip clip, Mood m, Canvas on, Tex card);
    }

    public static class Bodies
    {
        /// <summary>Characters drawn by code, by the name their character.json gives.</summary>
        static readonly Dictionary<string, Func<ICodeDrawn>> Drawings = new Dictionary<string, Func<ICodeDrawn>> { { "virgo", () => new Virgo() }, { "taurus", () => new Taurus() } };
        public static ICodeDrawn Drawing(string name) { return Drawings[name](); }
        public static IBody For(Character c) { return c.DrawnBy == null ? (IBody)new Puppet(c) : new CodeBody(c, Drawing(c.DrawnBy)); }
    }
}
