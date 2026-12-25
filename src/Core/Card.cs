using System;
using System.Collections.Generic;

namespace PerchPixies.Core
{
    /// <summary>One answer to a card: the words on its button, and what it does.</summary>
    public sealed class Choice
    {
        public readonly string Say; internal readonly Action<DateTime> Do;
        /// <summary>That is the end of it, so the pet cheers; otherwise it tucks the note away.</summary>
        public readonly bool Finishes;
        /// <summary>Opened first, or null. If that fails, the answer does not count.</summary>
        public readonly string Link;
        /// <summary>Said once the link is open, and when it cannot be opened.</summary>
        public string Opened = "It's ready in Claude. Press Enter there to begin.", Stuck = "I couldn't open Claude. Is the app installed?";
        public Choice(string say, Action<DateTime> does, bool finishes = false, string link = null) { Say = say; Do = does; Finishes = finishes; Link = link; }
    }

    /// <summary>
    /// Something the pet can hold out, with its own words and answers, so that the bubble and the menu need not know what kind of thing it is.
    /// The pouch makes them from thoughts, the day plan from tasks and the agenda from events.
    /// </summary>
    public sealed class Card
    {
        /// <summary>The thing itself: two cards about the same thing are the same question.</summary>
        public object About;
        /// <summary>What announces it.</summary>
        public Nudge Nudge;
        /// <summary>What the bubble says, and the smaller line under it at that moment.</summary>
        public string Text; public Func<DateTime, string> Small;
        /// <summary>For words that change while it is held out ("in 5 minutes"), or null.</summary>
        public Func<DateTime, string> Live; public string Says(DateTime now) { return Live == null ? Text : Live(now); }
        /// <summary>What it is called in the menu, and when it is due, or "".</summary>
        public string Name, When = "";
        /// <summary>The answers, on the bubble and in the menu.</summary>
        public List<Choice> InHand, InMenu;
        /// <summary>What it comes to when nobody answers for a while, or null to wait for ever.</summary>
        public Choice IfIgnored;
        /// <summary>Whether it is still a question at that moment.</summary>
        public Func<DateTime, bool> Stands;
        public bool Same(Card other) { return other != null && ReferenceEquals(About, other.About); }
    }
}
