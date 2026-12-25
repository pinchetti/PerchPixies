using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>The last five copied items (REQ-033 to REQ-041). Never takes the keyboard, so Ctrl+V lands in the document.</summary>
    sealed class ListWindow : Layered
    {
        const float Row = 3.5f, Wide = 340, Pad = 9;
        readonly Timer timer = new Timer { Interval = 15 }; IList<ClipItem> items; ListSession session; float s = 1; Point last; Box at; DateTime opened, before;
        public new event Action<int> Load = delegate { }; public event Action Closed_ = delegate { };
        public bool IsOpen { get { return session != null; } }
        public ClipItem Selected { get { return session != null && items.Count > 0 ? items[session.Model.Selected] : null; } }

        public ListWindow() { timer.Tick += Tick; }

        /// <param name="avoid">keep clear of this area (the pet), or null to open under the cursor</param>
        public void Open(IList<ClipItem> source, int x, int y, bool byCtrlClick, Rectangle? avoid, bool unseen = false)
        {
            items = source.ToList(); session = new ListSession(items.Count, byCtrlClick); s = Native.DpiAt(x, y) / 96f;
            int w = (int)((Wide + Pad * 2) * s), h = (int)((items.Count == 0 ? 46 : Enumerable.Range(0, items.Count).Sum(i => i == 0 ? 15 : i <= 2 ? 10 : 8) * Row) + Pad * 2 * s);
            h = items.Count == 0 ? (int)((46 + Pad * 2) * s) : (int)((Heights(items.Count) * Row + Pad * 2) * s);
            var scr = Screen.FromPoint(new Point(x, y)).Bounds; var mon = new Box(scr.X, scr.Y, scr.Width, scr.Height);
            if (avoid != null)
            {
                var a = avoid.Value; int left = a.Left - w - 6; if (left < mon.L) left = a.Right + 6;
                at = new Box(Clamp(left, mon.L, mon.L + mon.W - w), Clamp(a.Bottom - h, mon.T, mon.T + mon.H - h), w, h);
            }
            else at = new Box(Clamp(x - (int)(60 * s), mon.L, mon.L + mon.W - w), Clamp(y - (int)((Pad + 15 * Row / 2) * s), mon.T, mon.T + mon.H - h), w, h);
            if (unseen) at.L = at.T = -20000;
            last = Cursor.Position; opened = before = DateTime.UtcNow;
            Paint_(); if (!Visible) Show(); StayOnTop(); timer.Start();
        }
        /// <summary>Loads fonts and drawing code before the first use, so the first list is as quick as the rest.</summary>
        public void WarmUp()
        {
            var some = new List<ClipItem> { ClipItem.FromText("a"), ClipItem.FromPng(new byte[] { 1 }) }; some[1].Thumb = new Bitmap(8, 8); var h = Handle;
            foreach (float k in new[] { 1f, s = Native.DpiAt(0, 0) / 96f }) using (var b = new Bitmap(300, 200, PixelFormat.Format32bppPArgb)) using (var g = Style.Start(b)) Draw(g, some, new ListModel(2), k, 300, 200);
            Open(some, -20000, -20000, false, null, true); Cancel();
        }
        static int Clamp(int v, int a, int b) { return Math.Max(a, Math.Min(b, v)); }
        static double Heights(int n) { double best = 0; for (int k = 0; k < n; k++) best = Math.Max(best, Enumerable.Range(0, n).Sum(i => i == k ? 15.0 : Math.Abs(i - k) == 1 ? 10 : 8)); return best; }

        int ItemAt(Point p)
        {
            if (p.X < at.L || p.X >= at.L + at.W || p.Y < at.T || p.Y >= at.T + at.H) return -1; if (items.Count == 0) return -1;
            double y = (p.Y - at.T) / s - Pad, sum = 0; for (int i = 0; i < items.Count; i++) { sum += session.Model.TargetSize(i) * Row; if (y < sum) return i; } return items.Count - 1;
        }
        void Tick(object o, EventArgs e)
        {
            if (session == null) return; var now = DateTime.UtcNow; double dt = Math.Min(.05, (now - before).TotalSeconds); before = now;
            var c = Cursor.Position; if (Math.Abs(c.X - last.X) + Math.Abs(c.Y - last.Y) > 3) { last = c; int i = ItemAt(c); if (i >= 0) session.Model.Select(i); }
            if (!Native.Down(0x11)) { if (End(session.CtrlReleased())) return; }
            bool fading = (now - opened).TotalSeconds < .12; if (session.Model.Moving || fading) { if (Native.AnimationsOn()) session.Model.Step(dt); else session.Model.Settle(); Paint_(); }
        }
        public void Wheel(int d) { if (session != null) session.Model.Scroll(d); }
        public void Key(ListKey k) { if (session != null) End(session.Key(k)); }
        /// <summary>A click somewhere on screen; clicks on the list itself arrive here too.</summary>
        public void Press(int x, int y)
        {
            if (session == null) return; bool inside = x >= at.L && x < at.L + at.W && y >= at.T && y < at.T + at.H;
            End(session.Click(inside ? ItemAt(new Point(x, y)) : -1));
        }
        bool End(ListEnd e)
        {
            if (e == ListEnd.None) return false; int pick = session.Model.Selected; session = null; timer.Stop(); Hide(); items = null;
            if (e == ListEnd.Load) Load(pick); Closed_(); return true;
        }
        public void Cancel() { if (session != null) End(ListEnd.Cancel); }

        void Paint_()
        {
            using (var b = new Bitmap(at.W, at.H, PixelFormat.Format32bppPArgb)) using (var g = Style.Start(b))
            {
                Draw(g, items, session.Model, s, at.W, at.H);
                Put(b, at.L, at.T, (byte)Math.Min(255, 120 + (DateTime.UtcNow - opened).TotalSeconds * 1300));
            }
        }
        public static void Draw(Graphics g, IList<ClipItem> items, ListModel m, float s, int w, int h)
        {
            using (var p = Style.Round(new RectangleF(1.5f * s, 1.5f * s, w - 3 * s, h - 3 * s), 22 * s)) using (var paper = new SolidBrush(Style.Paper)) using (var pen = new Pen(Style.Edge, 2 * s)) { g.FillPath(paper, p); g.DrawPath(pen, p); }
            using (var ink = new SolidBrush(Style.Ink)) using (var soft = new SolidBrush(Style.Soft)) using (var lilac = new SolidBrush(Style.Lilac))
            {
                if (items.Count == 0) { using (var f = Style.Font(14, s)) g.DrawString("Nothing copied yet", f, soft, new RectangleF(0, 0, w, h), Style.Middle); return; }
                float y = Pad * s;
                for (int i = 0; i < items.Count; i++)
                {
                    float size = (float)m.Size(i), rh = size * Row * s, near = (size - 8) / 7; var r = new RectangleF(Pad * s, y, w - Pad * 2 * s, rh); y += rh;
                    if (near > .35f) using (var p = Style.Round(new RectangleF(r.X, r.Y + s, r.Width, r.Height - 2 * s), 14 * s)) using (var fill = new SolidBrush(Color.FromArgb((int)Math.Min(255, 300 * (near - .3f)), Style.Lilac))) g.FillPath(fill, p);
                    var inner = new RectangleF(r.X + 12 * s, r.Y, r.Width - 24 * s, r.Height); var it = items[i];
                    using (var f = Style.Font(size * 1.28f, s, false))
                        if (it.Thumb != null)
                        {   // a picture, or files with their icon and name
                            var t = (Bitmap)it.Thumb; float k = Math.Min((rh - 6 * s) / t.Height, inner.Width * (it.IsFiles ? .3f : .6f) / t.Width), tw = t.Width * k, th = t.Height * k; var box = new RectangleF(inner.X, inner.Y + (rh - th) / 2, tw, th);
                            g.DrawImage(t, box); if (it.IsImage) using (var pen = new Pen(Color.FromArgb(120, Style.Edge), s)) g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                            g.DrawString(it.IsFiles ? it.FileLabel() : "picture", f, it.IsFiles && near > .5f ? ink : soft, new RectangleF(box.Right + 10 * s, r.Y, Math.Max(1, inner.Right - box.Right - 10 * s), rh), Style.OneLine);
                        }
                        else g.DrawString(it.IsFiles ? it.FileLabel() : ClipItem.OneLine(it.Text, 80), f, near > .5f ? ink : soft, inner, Style.OneLine);
                }
            }
        }
    }
}
