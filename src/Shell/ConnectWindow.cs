using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PerchPixies.Shell
{
    /// <summary>Where a calendar's private link is pasted, with the steps to find it (REQ-102).</summary>
    sealed class ConnectWindow : Form
    {
        sealed class Place_ { public string Name, Page, Steps; }
        static readonly Place_[] Places =
        {
            new Place_ { Name = "Google", Page = "https://calendar.google.com/calendar/r/settings", Steps = "1.  Open Google Calendar's settings on a computer (button below).\n2.  On the left, under “Settings for my calendars”, click your calendar.\n3.  Scroll down to “Integrate calendar”.\n4.  Copy the “Secret address in iCal format” and paste it below.\n\nNo secret address there? On a work account the administrator may have turned it off." },
            new Place_ { Name = "Outlook", Page = "https://outlook.live.com/calendar/", Steps = "1.  Open Outlook on the web (button below; for a work account, use your own Outlook page).\n2.  Settings, then Calendar, then Shared calendars.\n3.  Under “Publish a calendar”, pick your calendar and “Can view all details”, then Publish.\n4.  Copy the ICS link and paste it below." },
            new Place_ { Name = "Apple", Page = "https://www.icloud.com/calendar/", Steps = "1.  Open iCloud Calendar (button below).\n2.  Click the share symbol next to your calendar.\n3.  Turn on “Public Calendar”.\n4.  Copy the link, which starts with webcal://, and paste it below." },
            new Place_ { Name = "Todoist, TickTick", Page = "https://app.todoist.com/", Steps = "Todoist (web or desktop):  Settings, Integrations, copy the calendar feed.\nTickTick (web):  Settings, Calendar subscription, Enable, copy the link.\n\nYou get a nudge for tasks that have a time. Tick them off in the app itself: this link can only be read." }
        };
        readonly Label steps = new Label(), said = new Label(); readonly TextBox box = new TextBox(); readonly Button go = new Button(), page = new Button(), close = new Button(); Place_ at = Places[0]; readonly float s; bool busy;
        /// <summary>Asked to try a link; answers with whether it worked and what to say.</summary>
        public event Action<string, Action<bool, string>> Try = delegate { };

        public ConnectWindow(string who, Point near)
        {
            s = Native.DpiAt(near.X, near.Y) / 96f; Func<double, int> u = n => (int)(n * s); Text = "Connect a calendar"; AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; TopMost = true; StartPosition = FormStartPosition.CenterScreen; BackColor = Style.Paper; ForeColor = Style.Ink; Font = Style.Font(14, s); ClientSize = new Size(u(520), u(424)); ShowIcon = false;
            var intro = new Label { Text = who + " can tell you when something in your calendar is about to start. Where do you keep it?", Bounds = new Rectangle(u(20), u(14), u(480), u(42)) }; Controls.Add(intro); int x = u(20);
            foreach (var p in Places) { var one = p; var r = new RadioButton { Text = p.Name, Checked = p == at, Bounds = new Rectangle(x, u(60), u(p.Name.Length > 9 ? 160 : 96), u(26)) }; r.CheckedChanged += (o, e) => { if (r.Checked) { at = one; steps.Text = one.Steps; } }; Controls.Add(r); x += r.Width; }
            steps.Text = at.Steps; steps.Bounds = new Rectangle(u(20), u(94), u(480), u(136)); steps.UseMnemonic = false; Controls.Add(steps);
            Look(page, "Open that page", u(20), u(234), u(140)); page.Click += (o, e) => { try { System.Diagnostics.Process.Start(at.Page); } catch (Exception) { Say("I couldn't open your browser.", false); } };
            box.Bounds = new Rectangle(u(20), u(276), u(480), u(28)); box.MaxLength = 2000; box.AccessibleName = "The calendar's private link"; Controls.Add(box);
            said.Bounds = new Rectangle(u(20), u(310), u(480), u(60)); said.ForeColor = Style.Soft; said.UseMnemonic = false; Controls.Add(said); said.Text = "Anyone who has this link can read that calendar, so don't share it. It stays on this PC, encrypted, and is only used to read your calendar.";
            Look(go, "Connect", u(284), u(378), u(104)); Look(close, "Close", u(396), u(378), u(104)); go.Click += (o, e) => Go(); close.Click += (o, e) => Close(); AcceptButton = go; CancelButton = close; Shown += (o, e) => { Activate(); box.Focus(); };
        }
        void Look(Button b, string text, int x, int y, int w) { b.Text = text; b.Bounds = new Rectangle(x, y, w, (int)(32 * s)); b.FlatStyle = FlatStyle.Flat; b.BackColor = Style.Lilac; b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Style.Apricot; Controls.Add(b); }
        void Say(string text, bool good) { said.ForeColor = good ? Style.Violet : Style.Ink; said.Text = text; }
        void Go()
        {
            if (busy) return; if (box.Text.Trim() == "") { Say("Paste the link in the box first.", false); return; } busy = true; go.Enabled = false; Say("Looking…", false);
            Try(box.Text, (ok, text) => { if (IsDisposed) return; busy = false; go.Enabled = true; Say(text, ok); if (ok) { box.Text = ""; close.Text = "Done"; close.Focus(); } });
        }
    }
}
