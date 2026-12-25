using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PerchPixies.Shell
{
    /// <summary>A see-through window that never takes the keyboard. Windows sends clicks on clear pixels to whatever is underneath (REQ-004).</summary>
    class Layered : Form
    {
        IntPtr dc, bmp, old, bits; int w, h; public int PicW { get { return w; } } public int PicH { get { return h; } }
        readonly bool through;
        /// <param name="through">true for scenery: every click goes to whatever is underneath, drawn pixels included</param>
        public Layered(bool through = false)
        { this.through = through; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; TopMost = true; }
        protected override CreateParams CreateParams
        { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x8000000 | 0x80 | 0x8 | (through ? 0x20 : 0); return p; } } // layered, never active, no Alt+Tab, on top
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } // a click does not activate
            if (m.Msg == 0x2E0) return;                          // sizes are worked out here, not by Windows
            base.WndProc(ref m);
        }
        void Size_(int nw, int nh)
        {
            if (nw == w && nh == h && bmp != IntPtr.Zero) return;
            Free(); w = nw; h = nh; dc = Native.CreateCompatibleDC(IntPtr.Zero);
            var bi = new Native.BITMAPINFO { Size = 40, Width = w, Height = -h, Planes = 1, Bits = 32 };
            bmp = Native.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0); old = Native.SelectObject(dc, bmp);
        }
        public void Put(int[] px, int pw, int ph, int x, int y, byte alpha = 255) { Size_(pw, ph); Marshal.Copy(px, 0, bits, pw * ph); Push(x, y, alpha); }
        internal static Action<Bitmap> Shown; // lets the picture checks see a window without photographing the screen
        public void Put(Bitmap b, int x, int y, byte alpha = 255)
        {
            if (Shown != null) Shown(b);
            Size_(b.Width, b.Height);
            using (var t = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits)) using (var g = Graphics.FromImage(t)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(b, 0, 0); }
            Push(x, y, alpha);
        }
        /// <summary>Holds up a picture of part of the screen in front of it. It lives in memory only, and Drop lets go of it.</summary>
        public bool Photograph(Rectangle r)
        {
            Size_(r.Width, r.Height); var screen = Native.GetDC(IntPtr.Zero); bool ok = Native.BitBlt(dc, 0, 0, w, h, screen, r.X, r.Y, 0xCC0020); Native.ReleaseDC(IntPtr.Zero, screen); if (ok) Push(r.X, r.Y, 255, 0); return ok;
        }
        /// <summary>Leaves this window out of pictures of the screen, for as long as it is on.</summary>
        public bool Unseen { set { if (value == unseen) return; unseen = value; Native.SetWindowDisplayAffinity(Handle, value ? 0x11u : 0); } } bool unseen;
        public void Drop() { if (Visible) Hide(); Free(); }
        public void Shift(int x, int y) { Native.SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, 0x15); }
        void Push(int x, int y, byte alpha, byte format = 1)
        {
            var p = new Native.POINT { X = x, Y = y }; var s = new Native.SIZE { W = w, H = h }; var o = new Native.POINT(); var b = new Native.BLEND { Alpha = alpha, Format = format };
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref s, dc, ref o, 0, ref b, 2);
        }
        public void StayOnTop() { if (Visible) Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); }
        void Free() { if (bmp == IntPtr.Zero) return; Native.SelectObject(dc, old); Native.DeleteObject(bmp); Native.DeleteDC(dc); bmp = IntPtr.Zero; }
        protected override void Dispose(bool d) { Free(); base.Dispose(d); }
    }

    /// <summary>The shared look of bubbles, list and menu.</summary>
    static class Style
    {
        public static readonly Color Paper = Color.FromArgb(0xFD, 0xF5, 0xE6), Ink = Color.FromArgb(0x4A, 0x2A, 0x30), Soft = Color.FromArgb(0x7A, 0x56, 0x50), Edge = Color.FromArgb(0x6B, 0x43, 0x3E),
            Lilac = Color.FromArgb(0xDF, 0xD5, 0xF7), Violet = Color.FromArgb(0x82, 0x6B, 0xB8), Rose = Color.FromArgb(0xE4, 0x63, 0x88), Apricot = Color.FromArgb(0xFF, 0xCD, 0x83);
        public static Font Font(float size, float s, bool bold = false) { return new Font("Segoe UI", size * s, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        public static GraphicsPath Round(RectangleF r, float d)
        { var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height)); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
        public static Graphics Start(Bitmap b)
        { var g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; return g; }
        public static readonly StringFormat OneLine = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center };
        public static readonly StringFormat Middle = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    }
}
