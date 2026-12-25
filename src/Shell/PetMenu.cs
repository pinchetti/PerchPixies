using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>The right-click menu. Everything in it also works from the keyboard (NFR-006).</summary>
    sealed class PetMenu
    {
        readonly App a; readonly ContextMenuStrip m = new ContextMenuStrip();
        public PetMenu(App a) { this.a = a; m.Renderer = new Look(); m.ShowImageMargin = false; m.ShowCheckMargin = true; m.BackColor = Style.Paper; m.ForeColor = Style.Ink; }

        public void Open(Point tip, bool keyboard, IntPtr owner)
        {
            if (m.Visible) { m.Close(); return; } Build(); m.Font = Style.Font(14, Native.DpiAt(tip.X, tip.Y) / 96f);
            Native.SetForegroundWindow(owner); // needed for the arrow keys, and so a click elsewhere closes it
            m.Show(new Point(tip.X, tip.Y + 40), ToolStripDropDownDirection.AboveRight); if (keyboard) m.Items[0].Select();
        }
        static ToolStripMenuItem Item(string text, Action act, bool ticked = false) { var i = new ToolStripMenuItem(text) { Checked = ticked }; if (act != null) i.Click += (o, e) => act(); return i; }
        ToolStripMenuItem Group(string text, params ToolStripItem[] items) { var g = new ToolStripMenuItem(text); g.DropDownItems.AddRange(items); g.DropDown.BackColor = Style.Paper; g.DropDown.ForeColor = Style.Ink; g.DropDown.Font = m.Font; ((ToolStripDropDownMenu)g.DropDown).ShowImageMargin = false; ((ToolStripDropDownMenu)g.DropDown).ShowCheckMargin = true; return g; }
        ToolStripMenuItem Times(string text, int now, int[] choices, Action<int> pick) { return Group(text + " (" + now + " min)", choices.Union(new[] { now }).OrderBy(x => x).Select(n => (ToolStripItem)Item(n + " minutes", () => { pick(n); a.Save(); }, n == now)).ToArray()); }
        static string Hour(int h) { return h == 12 ? "noon" : h < 12 ? h + " am" : h - 12 + " pm"; }
        static string Safe(string s) { return ClipItem.OneLine(s, 48).Replace("&", "&&"); }

        /// <summary>Everything of one kind that he could hold out, each with its answers.</summary>
        ToolStripMenuItem Cards(string text, string none, List<Card> cards, params ToolStripItem[] also)
        {
            var rows = cards.Count == 0 ? new[] { (ToolStripItem)new ToolStripMenuItem(none) { Enabled = false } } : cards.Select(c => (ToolStripItem)Group(Safe(c.Name) + (c.When == "" ? "" : "   " + c.When), c.InMenu.Select(x => (ToolStripItem)Item(Safe(x.Say), () => a.Answer(c, x))).ToArray())).ToArray();
            return Group(text + (cards.Count == 0 ? "" : " (" + cards.Count + ")"), rows.Concat(also).ToArray());
        }

        /// <summary>What the calendars say is still to come today, and which calendars those are (REQ-102).</summary>
        ToolStripMenuItem Coming(Settings s, Func<Action, Action> keep)
        {
            var all = a.Calendars.All; var rows = new List<ToolStripItem>(); if (all.Count == 0) return Group("Calen&dar", Item("&Connect a calendar…", a.ConnectCalendar));
            if (s.CalendarOn) { var on = a.Waiting.Agenda.On(DateTime.Now, DateTime.Now); foreach (var e in on) { var c = a.Waiting.Agenda.Card(e); string t = c.When + "   " + Safe(c.Name); rows.Add(e.Link == null ? new ToolStripMenuItem(t) { Enabled = false } : (ToolStripItem)Group(t, Item("Join", () => a.Answer(c, c.InMenu[0])))); } if (on.Count == 0) rows.Add(new ToolStripMenuItem("Nothing more today") { Enabled = false }); rows.Add(new ToolStripSeparator()); }
            rows.Add(Item("Tell me before something starts", keep(() => s.CalendarOn = !s.CalendarOn), s.CalendarOn)); rows.Add(Times("How long before", s.CalendarMinutes, new[] { 2, 5, 10, 15, 30 }, n => s.CalendarMinutes = n)); rows.Add(new ToolStripSeparator());
            foreach (var one in all) { var e = one; rows.Add(Group(Safe(e.Name) + (e.Lost ? "   (stopped working)" : ""), Item("Disconnect", () => a.Calendars.Disconnect(e)))); } rows.Add(Item("&Connect another…", a.ConnectCalendar)); return Group("Calen&dar", rows.ToArray());
        }

        void Build()
        {
            var s = a.Set; m.Items.Clear(); Func<Action, Action> keep = x => () => { x(); a.Save(); };
            m.Items.Add(a.Waiting.Focusing ? Item("Stop &focusing (" + Math.Ceiling(a.Waiting.FocusLeft / 60) + " min left)", a.Waiting.StopFocus) : Item("&Focus for " + s.FocusMinutes + " minutes", a.Waiting.StartFocus));
            m.Items.Add(Item("I had a &drink", a.HadDrink)); m.Items.Add(Item("I had a &stretch", a.HadStretch)); m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Item("&New thought…", a.NewThought));
            m.Items.Add(Cards("&Look in the pouch", "Nothing in here yet", a.Waiting.Thoughts(DateTime.Now))); m.Items.Add(Cards("&Today's list", "Nothing left for today", a.Waiting.Tasks(DateTime.Now), new ToolStripSeparator(), Item("&Add something…", a.NewTask), Item("&How did today go?", a.Recap))); m.Items.Add(Coming(s, keep));
            m.Items.Add(new ToolStripSeparator()); m.Items.Add(Item("&Copied items   Ctrl+Alt+V", a.ListFromMenu)); m.Items.Add(Item("For&get copied items", a.Forget)); m.Items.Add(new ToolStripSeparator());
            var tasks = new ToolStripItem[] { Item("Suggest what's on today's list", keep(() => s.TasksOn = !s.TasksOn), s.TasksOn), Group("Suggest tasks until (" + Hour(s.TasksUntil) + ")", new[] { 15, 17, 20, 22 }.Union(new[] { s.TasksUntil }).OrderBy(x => x).Select(n => (ToolStripItem)Item(Hour(n), keep(() => s.TasksUntil = n), n == s.TasksUntil)).ToArray()), Item("Recap after that", keep(() => s.RecapOn = !s.RecapOn), s.RecapOn) };
            m.Items.Add(Group("&Reminders", tasks.Concat(new ToolStripItem[] { Item("Stretch", keep(() => s.StretchOn = !s.StretchOn), s.StretchOn), Item("Water", keep(() => s.WaterOn = !s.WaterOn), s.WaterOn), Item("Focus is done", keep(() => s.FocusOn = !s.FocusOn), s.FocusOn), Item("Claude Code", keep(() => s.ClaudeOn = !s.ClaudeOn), s.ClaudeOn), Item("Late-night yawns", keep(() => s.NightOn = !s.NightOn), s.NightOn), new ToolStripSeparator(),
                Times("Focus for", s.FocusMinutes, new[] { 10, 15, 20, 25, 30, 45, 60 }, n => s.FocusMinutes = n), Times("Stretch every", s.StretchMinutes, new[] { 30, 45, 60, 90, 120 }, n => s.StretchMinutes = n), Times("Water every", s.WaterMinutes, new[] { 30, 45, 60, 90, 120 }, n => s.WaterMinutes = n) }).ToArray()));
            m.Items.Add(Group("&Who", a.Everyone().Select(n => (ToolStripItem)Item(char.ToUpper(n[0]) + n.Substring(1), () => a.Become(n), n == s.Character)).ToArray()));
            var shake = a.Strikes ? new ToolStripItem[] { Item("Shake the screen when " + a.Name + " hits it", keep(() => s.ShakeOn = !s.ShakeOn), s.ShakeOn), new ToolStripSeparator() } : new ToolStripItem[0];
            var looks = a.OneLook ? new ToolStripItem[0] : new ToolStripItem[] { Item("Pixel art", keep(() => s.Painted = false), !s.Painted), Item("Painted", keep(() => s.Painted = true), s.Painted), new ToolStripSeparator() };
            m.Items.Add(Group("L&ook and shortcut", looks.Concat(shake).Concat(new ToolStripItem[] { Item("Small", keep(() => s.Size = 1), s.Size == 1), Item("Medium", keep(() => s.Size = 0), s.Size <= 0), Item("Large", keep(() => s.Size = 2), s.Size == 2), Item("Very large", keep(() => s.Size = 3), s.Size >= 3), new ToolStripSeparator(),
                Item("Open the list with Ctrl + right-click", keep(() => s.Combo = MouseCombo.CtrlRight), s.Combo == MouseCombo.CtrlRight), Item("Ctrl + Shift + right-click", keep(() => s.Combo = MouseCombo.CtrlShiftRight), s.Combo == MouseCombo.CtrlShiftRight), Item("Ctrl + middle click", keep(() => s.Combo = MouseCombo.CtrlMiddle), s.Combo == MouseCombo.CtrlMiddle), Item("Only Ctrl+Alt+V", keep(() => s.Combo = MouseCombo.Off), s.Combo == MouseCombo.Off) }).ToArray()));
            m.Items.Add(Item("&Hide for now", a.HideForNow)); m.Items.Add(Item("&Quit " + a.Name, a.Quit));
        }

        sealed class Look : ToolStripProfessionalRenderer
        {
            sealed class Colours : ProfessionalColorTable
            {
                public override Color MenuItemSelected { get { return Style.Lilac; } } public override Color MenuItemBorder { get { return Style.Violet; } } public override Color MenuBorder { get { return Style.Edge; } } public override Color ToolStripDropDownBackground { get { return Style.Paper; } }
                public override Color ImageMarginGradientBegin { get { return Style.Paper; } } public override Color ImageMarginGradientMiddle { get { return Style.Paper; } } public override Color ImageMarginGradientEnd { get { return Style.Paper; } } public override Color SeparatorDark { get { return Style.Apricot; } } public override Color SeparatorLight { get { return Style.Paper; } }
                public override Color CheckBackground { get { return Style.Apricot; } } public override Color CheckSelectedBackground { get { return Style.Apricot; } } public override Color ButtonSelectedBorder { get { return Style.Violet; } }
            }
            public Look() : base(new Colours()) { }
            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Style.Violet; base.OnRenderArrow(e); }
        }
    }
}
