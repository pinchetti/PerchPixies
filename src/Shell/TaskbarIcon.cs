using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>Johnny's button on the taskbar. The window behind it is always minimised; only its picture matters.</summary>
    sealed class TaskbarIcon : Form
    {
        public event Action Clicked = delegate { }; public event Action Quit = delegate { };
        IntPtr big, small; readonly Bitmap face; int shown = -1;

        public TaskbarIcon(string name, Bitmap face)
        { this.face = face; Text = name; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.Manual; Location = new Point(-30000, -30000); ClientSize = new Size(1, 1); WindowState = FormWindowState.Minimized; ShowInTaskbar = true; Draw(Symbol.None, 1); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x8000000; return p; } }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x112)
            {
                int c = (int)m.WParam & 0xFFF0;
                if (c == 0xF120 || c == 0xF030) { Clicked(); return; }   // restore: the button was clicked
                if (c == 0xF060) { Quit(); return; }
            }
            base.WndProc(ref m);
        }
        public void Draw(Symbol sym, double pulse)
        {
            int key = (int)sym * 100 + (int)(pulse * 30); if (key == shown) return; shown = key;
            IntPtr b = Icon_(48, sym, pulse), s = Icon_(24, sym, pulse); if (!IsHandleCreated) CreateHandle();
            Native.SendMessage(Handle, 0x80, (IntPtr)1, b); Native.SendMessage(Handle, 0x80, (IntPtr)0, s);
            if (big != IntPtr.Zero) { Native.DestroyIcon(big); Native.DestroyIcon(small); } big = b; small = s;
        }
        IntPtr Icon_(int n, Symbol sym, double pulse) { using (var b = Picture(face, n, sym, pulse)) return b.GetHicon(); }

        public static Bitmap Picture(Bitmap face, int n, Symbol sym, double pulse)
        {
            var b = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (sym == Symbol.None) { g.DrawImage(face, 0, 0, n, n); return b; }
                g.DrawImage(face, 0, n * .42f, n * .58f, n * .58f);
                float k = n / 48f * (float)pulse; g.TranslateTransform(n * .58f, n * .42f); g.ScaleTransform(k, k);
                using (var edge = new Pen(Color.FromArgb(0x4A, 0x2A, 0x30), 3) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) using (var white = new Pen(Color.White, 7) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    if (sym == Symbol.Drop)
                        using (var p = new GraphicsPath()) { p.AddBezier(0, -20, 5, -9, 14, -2, 14, 7); p.AddBezier(14, 7, 14, 23, -14, 23, -14, 7); p.AddBezier(-14, 7, -14, -2, -5, -9, 0, -20); p.CloseFigure(); g.DrawPath(white, p); using (var f = new SolidBrush(Color.FromArgb(0x46, 0x9F, 0xE6))) g.FillPath(f, p); g.DrawPath(edge, p); g.FillEllipse(Brushes.White, -8, 3, 6, 8); }
                    else if (sym == Symbol.Bell)
                        using (var p = new GraphicsPath()) { p.AddBezier(-16, 11, -9, 5, -14, -15, 0, -16); p.AddBezier(0, -16, 14, -15, 9, 5, 16, 11); p.CloseFigure(); g.DrawPath(white, p); using (var f = new SolidBrush(Color.FromArgb(0xFF, 0xC8, 0x3D))) { g.FillEllipse(f, -5, 9, 10, 9); g.DrawEllipse(edge, -5, 9, 10, 9); g.FillPath(f, p); } g.DrawPath(edge, p); }
                    else
                        using (var body = new Pen(Color.FromArgb(0xE4, 0x63, 0x88), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) using (var rim = new Pen(Color.FromArgb(0x4A, 0x2A, 0x30), 11) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                            foreach (var pen in new[] { rim, body })
                            { g.DrawLines(pen, new[] { new PointF(-13, -17), new PointF(0, 0), new PointF(13, -17) }); g.DrawLine(pen, 0, 0, 0, 8); g.DrawLines(pen, new[] { new PointF(-9, 19), new PointF(0, 8), new PointF(9, 19) }); float r = pen == rim ? 7.5f : 5; using (var f = new SolidBrush(pen.Color)) g.FillEllipse(f, -r, -13 - r, r * 2, r * 2); }
            }
            return b;
        }
    }
}
