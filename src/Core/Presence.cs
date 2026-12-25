using System;

namespace PerchPixies.Core
{
    /// <summary>Why the pet should go. A bigger wish takes the place of a smaller one; a smaller one never undoes a bigger.</summary>
    public enum Wish { None, Hide, Switch, Quit }

    /// <summary>
    /// Whether the pet is here, coming, leaving or out of sight (REQ-001.1, REQ-006). Tell it what happened; it has the pet play its way in or out
    /// where that fits, and says when the pet is gone.
    /// </summary>
    public sealed class Presence
    {
        readonly Brain pet; readonly bool canCome, canGo; readonly Func<bool> animations; bool away, full, called; Wish wish; string greeting;
        /// <param name="canCome">the character has a way of appearing</param> <param name="canGo">and one of disappearing</param>
        public Presence(Brain pet, bool canCome, bool canGo, Func<bool> animations)
        { this.pet = pet; this.canCome = canCome; this.canGo = canGo; this.animations = animations; pet.Left += Finish; pet.Arrived += () => { var g = greeting; greeting = null; if (g != null) Greeted(g); }; }

        /// <summary>The pet has gone, for this reason.</summary>
        public event Action<Wish> Gone = delegate { };
        /// <summary>The moment to say what it was given to say.</summary>
        public event Action<string> Greeted = delegate { };
        /// <summary>Nothing of the pet may show.</summary>
        public bool Hidden { get { return !called && (away || full); } }
        /// <summary>A full-screen window has the screen to itself, and the pet was not called over it.</summary>
        public bool FullScreen { get { return full && !called; } }

        public void Come() { if (animations() && canCome) pet.Arrive(); }
        /// <summary>Said at once, or on arrival.</summary>
        public void Greet(string words) { if (pet.Passing) greeting = words; else Greeted(words); }
        /// <summary>Plays the way out, then says so. Asking for the same thing again does not wait for the rest of it.</summary>
        public void Leave(Wish why)
        {
            greeting = null; if (wish != Wish.None) { if (why == wish) Finish(); else if (why > wish) wish = why; return; }
            wish = why; if (Hidden || !animations() || !canGo) Finish(); else pet.Leave();
        }
        /// <summary>The taskbar icon was clicked. True if that brings the pet back; false if it was here already.</summary>
        public bool Call() { if (!Hidden) return false; called = full; Return(); return true; }
        /// <summary>The program was started a second time. True if that brings the pet back from "Hide for now".</summary>
        public bool Return() { if (!away) return false; away = false; Come(); return true; }
        /// <summary>Whether a full-screen window is in front, looked at every second or so. A pet called over one hides again at the next.</summary>
        public void Screen(bool isFull) { full = isFull; if (!full) called = false; }
        /// <summary>On every tick: a full-screen window cuts the way in or out short.</summary>
        public void Beat() { if (!Hidden || !pet.Passing) return; if (pet.Leaving) Finish(); else pet.SkipIn(); }

        void Finish() { var why = wish; wish = Wish.None; pet.SkipIn(); if (why == Wish.Hide) { away = true; called = false; } if (why != Wish.None) Gone(why); }
    }
}
