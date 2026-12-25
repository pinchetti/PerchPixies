using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>A speech bubble by Johnny's head. It never takes the keyboard; its buttons work with one click.</summary>
    sealed class SayBubble : Layered
    {
        string text = "", small = ""; string[] buttons = new string[0]; Action<int> chosen; RectangleF[] spots = new RectangleF[0]; int hot = -1; Point tip; float s = 1; Rectangle at; DateTime until = DateTime.MaxValue;
        public bool Up { get; private set; }
        public SayBubble() { MouseMove += (o, e) => Hot(e.Location); MouseLeave += (o, e) => Hot(new Point(-1, -1)); MouseUp += (o, e) => { if (e.Button != MouseButtons.Left) return; int i = Array.FindIndex(spots, r => r.Contains(e.Location)); if (i >= 0 && chosen != null) { var c = chosen; Away(); c(i); } }; }
        void Hot(Point p) { int i = Array.FindIndex(spots, r => r.Contains(p)); if (i != hot) { hot = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Paint_(); } }

        /// <param name="tip">where the bubble points: just above the pet's head</param>
        public void Say(string text, string small, string[] buttons, Point tip, double seconds, Action<int> chosen)
        {
            this.text = text; this.small = small ?? ""; this.buttons = buttons ?? new string[0]; this.chosen = chosen; this.tip = tip; hot = -1; until = seconds > 0 ? DateTime.UtcNow.AddSeconds(seconds) : DateTime.MaxValue; Up = true;
            Paint_(); if (!Visible) Show(); StayOnTop();
        }
        public void MoveTip(Point p) { if (Up && p != tip) { tip = p; Paint_(); } }
        public void Tick() { if (Up && DateTime.UtcNow > until) Away(); }
        public void Away() { Up = false; chosen = null; Hide(); }

        void Paint_()
        {
            s = Native.DpiAt(tip.X, tip.Y) / 96f; var scr = Screen.FromPoint(tip).Bounds;
            using (var f = Style.Font(15, s)) using (var f2 = Style.Font(12, s)) using (var fb = Style.Font(13, s, true)) using (var probe = new Bitmap(1, 1)) using (var pg = Style.Start(probe))
            {
                float max = 300 * s; var a = pg.MeasureString(text, f, (int)max); var b = small == "" ? SizeF.Empty : pg.MeasureString(small, f2, (int)max);
                var bw = buttons.Select(t => pg.MeasureString(t, fb).Width + 20 * s).ToArray(); float row = bw.Length == 0 ? 0 : bw.Sum() + 6 * s * (bw.Length - 1), pad = 13 * s, tail = 12 * s, bh = bw.Length == 0 ? 0 : 30 * s;
                float inner = Math.Max(Math.Max(a.Width, b.Width), row), ah = Math.Min(a.Height, 200 * s); int w = (int)(inner + pad * 2 + 4), h = (int)(ah + b.Height + (bh > 0 ? bh + 9 * s : 0) + pad * 1.5f + tail + 4);
                int x = Math.Max(scr.Left + 4, Math.Min(scr.Right - w - 4, tip.X - w / 2)), y = Math.Max(scr.Top + 4, tip.Y - h); at = new Rectangle(x, y, w, h);
                using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb)) using (var g = Style.Start(bmp)) using (var paper = new SolidBrush(Style.Paper)) using (var pen = new Pen(Style.Edge, 2 * s) { LineJoin = LineJoin.Round }) using (var ink = new SolidBrush(Style.Ink)) using (var soft = new SolidBrush(Style.Soft))
                {
                    float tx = Math.Max(24 * s, Math.Min(w - 24 * s, tip.X - x)), bottom = h - tail - 2;
                    using (var p = Style.Round(new RectangleF(2, 2, w - 4, bottom - 2), 24 * s)) { g.FillPath(paper, p); g.DrawPath(pen, p); }
                    var tri = new[] { new PointF(tx - 8 * s, bottom - 2 * s), new PointF(tx, h - 2), new PointF(tx + 8 * s, bottom - 2 * s) }; g.FillPolygon(paper, tri); g.DrawLine(pen, tri[0].X, bottom, tri[1].X, tri[1].Y); g.DrawLine(pen, tri[1].X, tri[1].Y, tri[2].X, bottom);
                    float yy = pad * .75f; g.DrawString(text, f, ink, new RectangleF(pad, yy, inner + 2, ah)); yy += ah; if (small != "") { g.DrawString(small, f2, soft, new RectangleF(pad, yy, inner + 2, b.Height)); yy += b.Height; }
                    yy += 7 * s; float bx = pad; spots = new RectangleF[bw.Length];
                    for (int i = 0; i < bw.Length; i++)
                    {
                        spots[i] = new RectangleF(bx, yy, bw[i], bh); bx += bw[i] + 6 * s;
                        using (var p = Style.Round(spots[i], 15 * s)) using (var fill = new SolidBrush(i == hot ? Style.Apricot : Style.Lilac)) { g.FillPath(fill, p); g.DrawString(buttons[i], fb, ink, spots[i], Style.Middle); }
                    }
                    Put(bmp, x, y);
                }
            }
        }
    }

    /// <summary>Where a thought is typed. The only window of Johnny's that takes the keyboard by design (REQ-005).</summary>
    sealed class ThoughtBubble : Form
    {
        readonly TextBox box = new TextBox(); readonly Label note = new Label(); readonly Button[] chips; float s = 1; string draft = ""; Point tip; bool closing;
        public event Action<string, DateTime?, int> Keep = delegate { };
        /// <summary>Something for today's list. The bubble stays open for the next one (REQ-095).</summary>
        public event Action<string> List = delegate { }; bool listing; int added;
        public Func<DateTime> Now = () => DateTime.Now;

        public ThoughtBubble()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; AutoScaleMode = AutoScaleMode.None; BackColor = Style.Paper; KeyPreview = true; Text = "A thought for Johnny"; DoubleBuffered = true;
            box.BorderStyle = BorderStyle.None; box.BackColor = Color.White; box.ForeColor = Style.Ink; box.MaxLength = 500; box.AccessibleName = "Your thought, with a time if you like";
            note.BackColor = Style.Paper; note.ForeColor = Style.Soft; note.AutoSize = false; note.UseMnemonic = false;
            chips = TimeParser.ChoiceNames.Select((n, i) => { var b = new Button { Text = n, FlatStyle = FlatStyle.Flat, BackColor = Style.Lilac, ForeColor = Style.Ink, Visible = false }; b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Style.Apricot; b.Click += (o, e) => Choose(i); return b; }).ToArray();
            Controls.Add(box); Controls.Add(note); Controls.AddRange(chips);
            box.TextChanged += (o, e) => Preview(false); Deactivate += (o, e) => Away();
            KeyDown += (o, e) => { if (e.KeyCode == Keys.Escape) { box.Text = ""; Away(); e.SuppressKeyPress = true; } else if (e.KeyCode == Keys.Enter && box.Focused) { Enter_(); e.SuppressKeyPress = true; } };
        }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80; p.ClassStyle |= 0x20000; return p; } }

        public void Open(Point tip, bool list = false)
        {
            if (list != listing) draft = ""; listing = list; added = 0;
            this.tip = tip; s = Native.DpiAt(tip.X, tip.Y) / 96f; box.Font = Style.Font(16, s); note.Font = Style.Font(13, s); foreach (var c in chips) c.Font = Style.Font(13, s);
            closing = false; box.Text = draft; Arrange(false); Preview(false); Show(); Native.SetForegroundWindow(Handle); Activate(); box.Focus(); box.SelectionStart = box.TextLength;
        }
        void Arrange(bool choices)
        {
            int w = (int)(340 * s), h = (int)((choices ? 112 : 78) * s), pad = (int)(14 * s); var scr = Screen.FromPoint(tip).Bounds;
            Bounds = new Rectangle(Math.Max(scr.Left + 4, Math.Min(scr.Right - w - 4, tip.X - w / 2)), Math.Max(scr.Top + 4, tip.Y - h - (int)(4 * s)), w, h);
            box.SetBounds(pad + (int)(6 * s), pad + (int)(3 * s), w - pad * 2 - (int)(12 * s), (int)(26 * s)); note.SetBounds(pad + (int)(3 * s), (int)(49 * s), w - pad * 2, (int)(22 * s));
            int x = pad; for (int i = 0; i < chips.Length; i++) { int cw = (int)(new[] { 88, 64, 140 }[i] * s); chips[i].SetBounds(x, (int)(75 * s), cw, (int)(28 * s)); chips[i].Visible = choices; x += cw + (int)(6 * s); }
            using (var p = Style.Round(new RectangleF(0, 0, w, h), 24 * s)) Region = new Region(p); Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; using (var pen = new Pen(Style.Edge, 3 * s)) using (var p = Style.Round(new RectangleF(0, 0, Width - 1, Height - 1), 24 * s)) g.DrawPath(pen, p);
            using (var p = Style.Round(new RectangleF(12 * s, 10 * s, Width - 24 * s, 33 * s), 12 * s)) using (var pen = new Pen(Style.Violet, 1.5f * s)) { g.FillPath(Brushes.White, p); g.DrawPath(pen, p); }
        }
        ParsedThought Preview(bool entered)
        {
            var p = TimeParser.Parse(box.Text, Now()); bool blank = box.Text.Trim() == "";
            if (listing) { note.ForeColor = Style.Soft; note.Text = !blank ? "Enter puts it on today's list" : added == 0 ? "One thing to do today" : "Got it, that's " + added + ". Another one? Esc when you're done"; if (chips[0].Visible) Arrange(false); return p; }
            note.ForeColor = p.Status == TimeStatus.Understood ? Style.Violet : Style.Soft;
            note.Text = blank ? "Try: call the dentist at 3" : p.Status == TimeStatus.Understood ? "⏰ " + TimeParser.Say(p.Due.Value, p.RepeatMinutes, Now()) : p.Status == TimeStatus.Unclear ? (entered ? "I can't work out that time. Pick one, or reword it:" : "Hmm, when is that?") : "Enter tucks it in my pouch";
            bool choices = entered && p.Status == TimeStatus.Unclear && !blank; if (choices != chips[0].Visible) Arrange(choices); return p;
        }
        void Enter_()
        {
            if (box.Text.Trim() == "") { Away(); return; }
            if (listing) { string t = box.Text.Trim(); added++; box.Text = ""; Preview(false); List(t); return; }
            var p = Preview(true); if (p.Status == TimeStatus.Unclear) return;
            Finish(p.Text, p.Due, p.RepeatMinutes);
        }
        void Choose(int i) { Finish(box.Text.Trim(), TimeParser.Choice(i, Now()), 0); }
        void Finish(string text, DateTime? due, int repeat) { box.Text = ""; Away(); Keep(text, due, repeat); }
        /// <summary>Clicking elsewhere closes the bubble but keeps what was typed for next time.</summary>
        public void Away() { if (closing || !Visible) return; closing = true; draft = box.Text; Hide(); }
        protected override void OnFormClosing(FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Away(); } base.OnFormClosing(e); }
    }
}
