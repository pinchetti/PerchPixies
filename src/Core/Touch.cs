using System;

namespace PerchPixies.Core
{
    /// <summary>What the user just did to the pet with the mouse.</summary>
    public enum Gesture { None, Click, Fountain, Lift, Drop, Stroke }

    /// <summary>
    /// Reads the mouse on the pet: a click, a click on the fountain, picking him up and putting him down, stroking, and a cursor that is on its way out.
    /// Tell it where the cursor is and what the button does, in screen pixels; it says what that meant.
    /// </summary>
    public sealed class Touch
    {
        /// <summary>Stroking: this many turns back and forth, each within so many seconds of the last.</summary>
        const int Turns = 4; const double Within = 1.2;
        /// <summary>For how long after the last step away the cursor still counts as leaving.</summary>
        const double Leaving = .4;
        readonly Brain pet; readonly Place place; bool pressed, carrying, seen; int pressX, pressY, wasX, wasY, turns, way; double away, turnedAt, leftAt = double.MinValue;
        public Touch(Brain pet, Place place) { this.pet = pet; this.place = place; }

        /// <summary>He is in the user's hand.</summary>
        public bool Carrying { get { return carrying; } }
        /// <summary>The cursor went somewhere since the last look, with the button up.</summary>
        public bool Moved { get; private set; }

        // ---- the button ----
        /// <summary>The button goes down on him. False when it means nothing now, because he is just coming or going.</summary>
        public bool Press(int x, int y) { if (pet.Passing) return false; pressed = true; pressX = x; pressY = y; place.Grab(x, y); return true; }
        /// <summary>The cursor moves with the button down: far enough, and he is picked up. The fountain stays where it is.</summary>
        public Gesture Pull(int x, int y)
        {
            if (!pressed || carrying || place.OnFountain(pressX) || Math.Abs(x - pressX) + Math.Abs(y - pressY) <= Math.Max(10, 7 * place.Px)) return Gesture.None;
            carrying = true; return Gesture.Lift;
        }
        /// <summary>The button comes up.</summary>
        public Gesture Release()
        {
            if (!pressed) return Gesture.None; pressed = false; if (carrying) { carrying = false; return Gesture.Drop; }
            return place.OnFountain(pressX) ? Gesture.Fountain : Gesture.Click;
        }

        // ---- the cursor ----
        /// <summary>Looks where the cursor is, on every beat, and fills in what the pet can sense of it.</summary>
        /// <param name="on">whether that is on a drawn pixel of him</param> <param name="now">seconds, from any beginning</param>
        public Gesture Look(int x, int y, bool on, double now, BrainIn sense)
        {
            if (!seen) { seen = true; wasX = x; wasY = y; away = place.Away(x, y); } var at = place.Units(x, y); double far = place.Away(x, y); int step = Math.Sign(x - wasX); on &= !pet.Passing;
            sense.CursorX = at.X; sense.CursorY = at.Y; sense.CursorDistance = far; sense.Hover = on; sense.Dragging = carrying; if (carrying) { var to = place.Carried(x, y); sense.DragX = to.X; sense.DragHeight = to.Y; }
            if (far > away + .5) leftAt = now; sense.CursorLeaving = now < leftAt + Leaving; away = far;
            Moved = !pressed && (x != wasX || y != wasY); wasX = x; wasY = y;
            if (!on || pressed) return Gesture.None; if (now - turnedAt > Within) turns = 0; if (step == 0 || step == way) return Gesture.None;
            way = step; turnedAt = now; if (++turns < Turns) return Gesture.None; turns = 0; return Gesture.Stroke;
        }
    }
}
