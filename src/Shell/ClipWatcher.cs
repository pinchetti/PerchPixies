using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>Reads and loads the clipboard on its own thread, so a slow program that owns the clipboard cannot freeze Johnny. Nothing here is ever written to disk.</summary>
    sealed class ClipWatcher : IDisposable
    {
        const string Ours = "PerchPixies.Loaded"; static readonly string[] Rich = { DataFormats.Html, DataFormats.Rtf }; const int RichLimit = 2000000, TextLimit = 5000000;
        public event Action<ClipItem> Copied = delegate { }; // raised on the clipboard thread
        Listener win; readonly Thread thread;

        sealed class Listener : Control
        {
            public Action Changed;
            protected override void WndProc(ref Message m) { if (m.Msg == 0x31D) Changed(); else base.WndProc(ref m); }
        }
        public ClipWatcher(Action beforeStart = null)
        {
            var ready = new ManualResetEvent(false);
            thread = new Thread(() =>
            {
                if (beforeStart != null) beforeStart();
                win = new Listener(); win.CreateControl(); var h = win.Handle;
                var soon = new System.Windows.Forms.Timer { Interval = 60 }; int tries = 0; // several change notes often arrive for one copy
                soon.Tick += (s, e) => { soon.Stop(); if (!Read() && ++tries < 8) soon.Start(); };
                win.Changed = () => { tries = 0; soon.Stop(); soon.Start(); };
                Native.AddClipboardFormatListener(h); ready.Set(); Application.Run(); Native.RemoveClipboardFormatListener(h);
            });
            thread.IsBackground = true; thread.SetApartmentState(ApartmentState.STA); thread.Start(); ready.WaitOne();
        }

        bool Read()
        {
            try
            {
                var d = Clipboard.GetDataObject(); if (d == null) return true;
                var formats = d.GetFormats(false); if (Array.IndexOf(formats, Ours) >= 0) return true;
                int? flag = null; if (Array.IndexOf(formats, ClipRules.History) >= 0) flag = Number(d.GetData(ClipRules.History));
                if (!ClipRules.MayKeep(formats, flag)) return true;
                ClipItem item = null; bool words = d.GetDataPresent(DataFormats.UnicodeText, true), picture = d.GetDataPresent(DataFormats.Bitmap, true) || PictureKinds.Any(d.GetDataPresent); string s = null;
                var files = d.GetDataPresent(DataFormats.FileDrop) ? d.GetData(DataFormats.FileDrop) as string[] : null; if (files != null && files.Length == 0) files = null;
                if (words) { s = d.GetData(DataFormats.UnicodeText, true) as string; if (s == null) return false; }
                if (files != null && !picture) { item = ClipItem.FromFiles(files); item.Thumb = FileLook.For(files, Thumb); }
                else if (words && !(picture && (files != null || ClipRules.PictureWins(s))))
                {
                    if (s.Length > TextLimit) return true;
                    item = ClipItem.FromText(s); int total = 0;
                    foreach (var f in Rich) if (Array.IndexOf(formats, f) >= 0)
                        { var r = d.GetData(f) as string; if (r != null && (total += r.Length) < RichLimit) item.Styled[f] = System.Text.Encoding.UTF8.GetBytes(r); }
                }
                else if (picture)
                {
                    using (var b = Picture(d))
                    {
                        if (b == null) return false;
                        using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); item = ClipItem.FromPng(ms.ToArray()); }
                        item.Thumb = Thumb(b, 220); item.Files = files;
                    }
                }
                if (item != null) Copied(item);
                return true;
            }
            catch (ExternalException) { return false; } // someone else has the clipboard open: try again shortly
            catch (Exception) { return true; }
        }
        static readonly string[] PictureKinds = { "PNG", "image/png", "JFIF", "image/jpeg", "GIF", "image/gif", "image/bmp" };
        static Bitmap Picture(IDataObject d)
        {
            foreach (var kind in PictureKinds) // PNG first: it keeps see-through parts
            { var file = d.GetDataPresent(kind) ? d.GetData(kind) as Stream : null; if (file != null) try { using (var i = Image.FromStream(file)) return new Bitmap(i); } catch (ArgumentException) { } }
            var g = d.GetData(DataFormats.Bitmap, true) as Image; return g == null ? null : new Bitmap(g);
        }
        static int? Number(object o)
        { var s = o as MemoryStream; if (s != null && s.Length >= 4) return BitConverter.ToInt32(s.ToArray(), 0); return o is int ? (int?)(int)o : null; }
        static Bitmap Thumb(Bitmap b, int max)
        {
            double k = Math.Min(1, Math.Min((double)max / b.Width, (double)max / b.Height)); var t = new Bitmap(Math.Max(1, (int)(b.Width * k)), Math.Max(1, (int)(b.Height * k)), PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(t)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(b, 0, 0, t.Width, t.Height); } return t;
        }

        /// <summary>Makes an earlier item the current clipboard. Tells the caller, on the clipboard thread, whether it worked.</summary>
        public void Load(ClipItem i, Action<bool> done)
        {
            win.BeginInvoke((Action)(() =>
            {
                bool ok = false;
                try
                {
                    var d = new DataObject(); d.SetData(Ours, false, "1");
                    if (i.Files != null)
                    {   // always a copy, never a move, and only what is still there
                        var left = new System.Collections.Specialized.StringCollection(); left.AddRange(i.Files.Where(Exists).ToArray()); if (left.Count > 0) { d.SetFileDropList(left); d.SetData("Preferred DropEffect", false, new MemoryStream(new byte[] { 5, 0, 0, 0 })); }
                        if (i.IsFiles) { if (left.Count > 0) Clipboard.SetDataObject(d, true, 10, 30); ok = left.Count > 0; done(ok); return; }
                    }
                    if (i.IsImage)
                    {
                        var ms = new MemoryStream(i.Png);
                        using (var p = new Bitmap(ms)) { d.SetData("PNG", false, new MemoryStream(i.Png)); d.SetData(DataFormats.Bitmap, true, Flat(p)); Clipboard.SetDataObject(d, true, 10, 30); }
                    }
                    else
                    {
                        d.SetData(DataFormats.UnicodeText, true, i.Text);
                        foreach (var kv in i.Styled) d.SetData(kv.Key, false, System.Text.Encoding.UTF8.GetString(kv.Value));
                        Clipboard.SetDataObject(d, true, 10, 30);
                    }
                    ok = true;
                }
                catch (Exception) { }
                done(ok);
            }));
        }
        public static bool Exists(string path) { return File.Exists(path) || Directory.Exists(path); }
        static Bitmap Flat(Bitmap b)
        { var f = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb); using (var g = Graphics.FromImage(f)) { g.Clear(Color.White); g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height)); } return f; }
        public void Dispose() { if (win != null && win.IsHandleCreated) { win.BeginInvoke((Action)Application.ExitThread); thread.Join(1000); } }
    }
}
