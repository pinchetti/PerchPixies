using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PerchPixies.Core;
using PerchPixies.Shell;

/// Checks the parts that talk to Windows. Runs in its own window station, which has its own clipboard,
/// so the real clipboard is never read or changed. Made-up content only.
static class WindowsTests
{
    [DllImport("user32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowStation(string n, uint f, uint access, IntPtr sa);
    [DllImport("user32", SetLastError = true)] static extern bool SetProcessWindowStation(IntPtr h);
    [DllImport("user32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktop(string n, IntPtr a, IntPtr b, uint f, uint access, IntPtr sa);
    [DllImport("user32", SetLastError = true)] static extern bool SetThreadDesktop(IntPtr h);
    /// None of these needs another one, so tests/run.sh runs them side by side. "list" times things and comes after the rest there.
    static readonly Dictionary<string, Action> Parts = new Dictionary<string, Action> { { "cast", Casting_ }, { "bodies", Bodies_ }, { "sides", Sides }, { "figure", Figure_ }, { "clips", Clips }, { "virgo", () => Drawn_("virgo", "Virgo", 1.22, 4, true) }, { "taurus", () => Drawn_("taurus", "Taurus", 1.22, 11, false) }, { "going-johnny", () => ComingAndGoing("johnny") }, { "going-virgo", () => ComingAndGoing("virgo") }, { "going-taurus", () => ComingAndGoing("taurus") }, { "strike", Strike }, { "calendars", Calendars_ }, { "list", Speed } };
    static IntPtr desk; static int bad;
    static void Ok(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }

    static int Main(string[] args)
    {
        var st = CreateWindowStation(null, 0, 0x37F, IntPtr.Zero); if (st == IntPtr.Zero || !SetProcessWindowStation(st)) { Console.WriteLine("FAIL  no private window station " + Marshal.GetLastWin32Error()); return 1; }
        desk = CreateDesktop("PerchTest", IntPtr.Zero, IntPtr.Zero, 0, 0x1FF, IntPtr.Zero);
        var t = new Thread(() => { SetThreadDesktop(desk); try { if (args.Length > 1 && args[0] == "--pictures") { Pictures(args[1]); return; } foreach (var part in args.Length > 1 && args[0] == "--only" ? args.Skip(1).ToArray() : Parts.Keys.ToArray()) Parts[part](); } catch (Exception e) { Ok(false, e.ToString()); } }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(200000);
        Console.WriteLine(bad == 0 ? "windows tests passed" : bad + " windows tests failed"); return bad == 0 ? 0 : 1;
    }

    /// One character that cannot be read or drawn never takes the program down with it. In December 2026 the menu offered Taurus to a program built before he existed, and it stopped at every start.
    static void Casting_()
    {
        string dir = Path.Combine(Path.GetTempPath(), "perch-cast-" + Process.GetCurrentProcess().Id), root = Path.Combine(dir, "characters"), data = Path.Combine(dir, "data"), who; Action<string, string> add = (n, json) => { Directory.CreateDirectory(Path.Combine(root, n)); File.WriteAllText(Path.Combine(root, n, "character.json"), json); };
        string virgo = File.ReadAllText("characters\\virgo\\character.json"); add("virgo", virgo); add("newcomer", virgo.Replace("\"drawnBy\": \"virgo\"", "\"drawnBy\": \"someone this program has never met\"")); add("scrambled", "{ not a character"); var none = new string[0]; int notes = 0; Action<Exception> note = e => notes++;
        Ok(virgo != File.ReadAllText(Path.Combine(root, "newcomer", "character.json")), "the test's newcomer differs from Virgo");
        foreach (var n in new[] { "newcomer", "scrambled", "not there", "", "..\\up", null }) { var c = Casting.Pick(root, n, none, note, out who); Ok(c != null && who == "virgo" && c.Name == "Virgo", "REQ-028.3 someone who works comes instead of '" + n + "'"); }
        Ok(notes >= 3, "each fault is noted"); Ok(Casting.Pick(root, "virgo", new[] { "virgo" }, note, out who) == null && who == null, "REQ-028.3 when nobody can come, that is known at once");
        foreach (var n in Casting.Everyone("characters").ToList()) Ok(Casting.Try("characters", n, null) != null, "REQ-028.3 " + n + " is on the menu and can be drawn by this program");
        // the real program, started the way it was that day: its settings name someone it cannot draw
        Directory.CreateDirectory(data); Directory.CreateDirectory(Path.Combine(dir, "bin")); string exe = Path.Combine(dir, "bin", "PerchPixies.exe"), set = Path.Combine(data, "settings.json"); File.Copy("build\\PerchPixies.exe", exe);
        foreach (var n in new[] { "newcomer", "scrambled" })
        {
            File.WriteAllText(set, "{\"Character\":\"" + n + "\"}"); var info = new ProcessStartInfo(exe) { UseShellExecute = false }; info.EnvironmentVariables["PERCHPIXIES_DATA"] = data; using (var pet = Process.Start(info))
            { bool stopped = pet.WaitForExit(5000); Ok(!stopped, "REQ-028.3 the program keeps running when '" + n + "' was chosen"); Ok(Settings.Load(set).Character == "virgo", "REQ-028.3 and the next start goes straight to someone who works"); if (!stopped) { pet.Kill(); pet.WaitForExit(); } }
        }
        try { Directory.Delete(dir, true); } catch (IOException) { }
    }

    /// Saves each window's look, with made-up words, for looking over by eye.
    static void Pictures(string dir)
    {
        Bitmap last = null; var show = typeof(Layered).GetField("Shown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); show.SetValue(null, (Action<Bitmap>)(b => last = new Bitmap(b)));
        Action<string> save = n => { using (var o = new Bitmap(last.Width + 20, last.Height + 20)) { using (var g = Graphics.FromImage(o)) { g.Clear(Color.FromArgb(120, 150, 140)); g.DrawImage(last, 10, 10); } o.Save(Path.Combine(dir, n + ".png")); } };
        var say = new SayBubble(); say.Say("Got it: today, 3:00 pm", null, null, new Point(500, 500), 3, null); save("say"); say.Say("call the dentist", "This was for 3:00 pm. Sorry I'm late!", new[] { "Done", "10 more minutes", "1 more hour" }, new Point(500, 500), 0, i => { }); save("note");
        var pic = new Bitmap(220, 130); using (var g = Graphics.FromImage(pic)) { g.Clear(Color.SkyBlue); g.FillEllipse(Brushes.Gold, 140, 15, 45, 45); g.FillRectangle(Brushes.SeaGreen, 0, 90, 220, 40); }
        var items = new List<ClipItem> { ClipItem.FromText("https://example.com/a-made-up-page"), ClipItem.FromText("The quick brown newt jumps over the lazy log, twice, and then has a nap"), ClipItem.FromPng(new byte[] { 1 }), ClipItem.FromFiles(new[] { "C:\\made-up\\budget.xlsx", "C:\\made-up\\b.txt" }), ClipItem.FromText("oat milk, lemons, bread") }; items[2].Thumb = pic; items[3].Thumb = FileLook.For(items[3].Files, (b, m) => b);
        foreach (int sel in new[] { 0, 2, 3 }) { last = new Bitmap(358, 197); using (var g = Style.Start(last)) { var m = new ListModel(5); m.Select(sel); m.Settle(); ListWindow.Draw(g, items, m, 1, 358, 197); } save("list" + sel); }
        var th = new ThoughtBubble { Now = () => new DateTime(2026, 12, 23, 10, 0, 0) }; th.Open(new Point(600, 500)); var box = th.Controls.OfType<TextBox>().First(); int k = 0;
        foreach (var words in new[] { "", "call the dentist at 3", "call the dentist later" }) { box.Text = words; if (k == 2) typeof(ThoughtBubble).GetMethod("Preview", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(th, new object[] { true }); Application.DoEvents(); last = new Bitmap(th.Width, th.Height); th.DrawToBitmap(last, new Rectangle(0, 0, th.Width, th.Height)); save("type" + k++); }
        if (File.Exists("johnny-face.png")) using (var f = new Bitmap("johnny-face.png")) { last = new Bitmap(260, 60); using (var g = Graphics.FromImage(last)) for (int i = 0; i < 4; i++) g.DrawImage(TaskbarIcon.Picture(f, 48, (Symbol)i, 1), 6 + i * 62, 6); save("icons"); }
        th.Open(new Point(600, 500), true); foreach (var words in new[] { "", "water the made-up plants" }) { box.Text = words; Application.DoEvents(); last = new Bitmap(th.Width, th.Height); th.DrawToBitmap(last, new Rectangle(0, 0, th.Width, th.Height)); save("listing" + k++); }
        say.Say("made-up call starts in 10 minutes", "3:00 pm to 3:30 pm", new[] { "Join", "OK" }, new Point(500, 500), 0, i => { }); save("event"); say.Say("You got 2 of 4 done today.", "Done: made-up letter, made-up walk\nOn to tomorrow: water the made-up plants\nStill open: a made-up report with quite a long name to it\nTomorrow starts with made-up call at 9:30 am", new[] { "Thanks" }, new Point(500, 500), 0, i => { }); save("recap");
        var con = new ConnectWindow("Taurus", new Point(500, 500)); con.Show(); Application.DoEvents(); int q = 0; foreach (var r in con.Controls.OfType<RadioButton>().Reverse().ToList()) { r.Checked = true; Application.DoEvents(); last = new Bitmap(con.Width, con.Height); con.DrawToBitmap(last, new Rectangle(0, 0, con.Width, con.Height)); save("connect" + q++); }
    }

    /// The calendars somebody connects, with made-up ones in place of the internet.
    static void Calendars_()
    {
        string file = Path.Combine(Path.GetTempPath(), "perch-cal-" + Process.GetCurrentProcess().Id + ".json"), link = "https://calendar.example.com/private-made-up/basic.ics"; var home = new Queue<Action>(); Action wait = () => { for (int i = 0; i < 200; i++) { lock (home) if (home.Count > 0) { home.Dequeue()(); return; } Thread.Sleep(10); } Ok(false, "an answer came"); };
        var now = DateTime.Now; string cal = "BEGIN:VCALENDAR\nX-WR-CALNAME:Made up\nBEGIN:VEVENT\nUID:1\nSUMMARY:made-up call\nDTSTART:" + now.AddMinutes(5).ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'") + "\nEND:VEVENT\nEND:VCALENDAR"; var asked = new List<string>(); Func<string, string> net = l => { lock (asked) asked.Add(l); return cal; };
        var set = new Settings(); var agenda = new Agenda(set); Func<Agenda, Calendars> make = a => new Calendars(file, a, x => { lock (home) home.Enqueue(x); }) { Get = l => net(l) }; var c = make(agenda); string said = ""; Calendars.Entry got = null; Action<Calendars.Entry, string> then = (e, t) => { got = e; said = t; };
        c.Beat(now, true); Ok(asked.Count == 0, "NFR-004 nothing connected, nothing asked"); foreach (var bad in new[] { "", "hello", "http://example.com/a.ics", "file:///c:/a.ics", "https://localhost/a.ics" }) { c.Connect(bad, then); Ok(got == null && asked.Count == 0, "REQ-102 not a link: '" + bad + "'"); }
        Ok(Calendars.Clean(" webcal://p01-caldav.icloud.com/published/2/x ") == "https://p01-caldav.icloud.com/published/2/x", "REQ-102 Apple's kind of link becomes an encrypted one");
        c.Connect(link, then); wait(); Ok(got != null && got.Name == "Made up" && said.Contains("1 event "), "REQ-102 connected: " + said); Ok(agenda.Due(now) != null, "REQ-100 and it counts at once"); string kept = File.ReadAllText(file); Ok(!kept.Contains("example.com") && !kept.Contains("private"), "REQ-102 the link cannot be read from the file"); c.Connect(link, then); Ok(got == null && said.Contains("already"), "not twice");
        var later = new Agenda(set); var d = make(later); string lost = ""; d.Lost += n => lost += n; asked.Clear(); d.Beat(now, false); Ok(asked.Count == 0, "NFR-004 turned off, nothing asked"); d.Beat(now, true); wait(); Ok(asked.Single() == link && later.Due(now) != null, "REQ-102 still connected after a restart"); d.Beat(now.AddSeconds(100), true); Ok(asked.Count == 1, "not all the time");
        net = l => { throw new WebException("made up"); }; for (int i = 1; i < 6; i++) { d.Beat(now.AddMinutes(6 * i), true); wait(); } Ok(later.Due(now) != null && lost == "", "REQ-105 no internet: the last known events stay, and no fuss"); net = l => "<html>sign in</html>"; for (int i = 6; i < 12; i++) { d.Beat(now.AddMinutes(6 * i), true); wait(); } Ok(lost == "Made up" && d.All[0].Lost, "REQ-105 a link that stopped working is said once"); net = l => cal; d.Beat(now.AddMinutes(90), true); wait(); Ok(!d.All[0].Lost, "and it may come back");
        d.Disconnect(d.All[0]); Ok(later.Due(now) == null && make(new Agenda(set)).All.Count == 0, "REQ-102 disconnected for good"); File.WriteAllText(file, "[{\"Name\":\"Made up\",\"Secret\":\"AAAA\"}]"); var e2 = make(new Agenda(set)); Ok(e2.All.Count == 1 && e2.All[0].Lost, "REQ-102 on another PC it asks to be connected again"); e2.Beat(now, true); File.Delete(file);
    }

    static readonly ClipRing ring = new ClipRing(5);
    static void Copy(Action<DataObject> fill) { var d = new DataObject(); fill(d); Clipboard.SetDataObject(d, true, 10, 30); Thread.Sleep(260); }
    static int Count { get { lock (ring) return ring.Items.Count; } }

    static void Clips()
    {
        var w = new ClipWatcher(() => SetThreadDesktop(desk)); w.Copied += i => { lock (ring) ring.Add(i); };
        Copy(d => d.SetData(DataFormats.UnicodeText, true, "made-up one")); Ok(Count == 1 && ring.Items[0].Text == "made-up one", "REQ-030 a text copy is kept");
        Copy(d => { d.SetData(DataFormats.UnicodeText, true, "secret-not-real"); d.SetData(ClipRules.Excluded, false, "1"); }); Ok(Count == 1, "REQ-031 a copy marked as excluded is not kept");
        Copy(d => { d.SetData(DataFormats.UnicodeText, true, "secret-not-real"); d.SetData(ClipRules.History, false, new MemoryStream(new byte[4])); }); Ok(Count == 1, "REQ-031 a copy barred from history is not kept");
        Copy(d => { d.SetData(DataFormats.UnicodeText, true, "allowed"); d.SetData(ClipRules.History, false, new MemoryStream(new byte[] { 1, 0, 0, 0 })); }); Ok(Count == 2, "REQ-031 a copy allowed in history is kept");
        Copy(d => { d.SetFileDropList(new StringCollection { "C:\\made-up.txt" }); d.SetData(ClipRules.Excluded, false, "1"); }); Ok(Count == 2, "REQ-031 private copied files are not kept");
        using (var b = new Bitmap(400, 200)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.Orchid); Copy(d => d.SetImage(b)); }
        Ok(Count == 3 && ring.Items[0].IsImage && ((Bitmap)ring.Items[0].Thumb).Width == 220, "REQ-030 REQ-041 a picture is kept with a small version");
        Copy(d => { d.SetData(DataFormats.UnicodeText, true, "styled"); d.SetData(DataFormats.Html, false, "Version:0.9 <b>styled é</b>"); });

        ClipItem one = ring.Items.First(i => i.Text == "made-up one"), pic = ring.Items.First(i => i.IsImage), sty = ring.Items[0]; int before = Count;
        Ok(LoadNow(w, one) && Clipboard.GetText() == "made-up one", "REQ-037 loading an earlier text makes it the clipboard"); Thread.Sleep(300); Ok(Count == before, "REQ-040 loading does not add a duplicate");
        Ok(LoadNow(w, pic) && Clipboard.ContainsImage() && Clipboard.GetImage().Width == 400, "REQ-037 loading an earlier picture gives it back full size");
        Ok(LoadNow(w, sty) && ((string)Clipboard.GetData(DataFormats.Html) ?? "").Contains("styled"), "loading keeps bold and links");
        // a program that will not let go of the clipboard for a while
        var hold = new Thread(() => { SetThreadDesktop(desk); OpenClipboard(IntPtr.Zero); Thread.Sleep(250); CloseClipboard(); }); hold.Start(); Thread.Sleep(30); Ok(LoadNow(w, one), "loading waits for a busy clipboard"); hold.Join();
        for (int i = 0; i < 8; i++) Copy(d => d.SetData(DataFormats.UnicodeText, true, "n" + i)); Ok(Count == 5 && ring.Items[0].Text == "n7" && ring.Items[4].Text == "n3", "REQ-030 five at most, newest first");
        Shapes(w); w.Dispose();
    }

    // ---- the ways real programs put pictures and files on the clipboard, written straight through Windows ----
    [DllImport("user32")] static extern bool EmptyClipboard(); [DllImport("user32")] static extern IntPtr SetClipboardData(uint f, IntPtr h); [DllImport("user32", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormat(string n);
    [DllImport("kernel32")] static extern IntPtr GlobalAlloc(uint f, UIntPtr n); [DllImport("kernel32")] static extern IntPtr GlobalLock(IntPtr h); [DllImport("kernel32")] static extern bool GlobalUnlock(IntPtr h);
    static void Raw(params object[] pairs)
    {
        for (int i = 0; i < 40 && !OpenClipboard(IntPtr.Zero); i++) Thread.Sleep(20); EmptyClipboard();
        for (int i = 0; i < pairs.Length; i += 2) { var b = (byte[])pairs[i + 1]; uint f = pairs[i] is string ? RegisterClipboardFormat((string)pairs[i]) : (uint)(int)pairs[i]; var h = GlobalAlloc(2, (UIntPtr)(uint)b.Length); var q = GlobalLock(h); Marshal.Copy(b, 0, q, b.Length); GlobalUnlock(h); SetClipboardData(f, h); }
        CloseClipboard(); Thread.Sleep(420);
    }
    static byte[] Uni(string s) { return System.Text.Encoding.Unicode.GetBytes(s + "\0"); }
    static byte[] Drop(params string[] files) { var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(20); w.Write(0); w.Write(0); w.Write(0); w.Write(1); foreach (var f in files) w.Write(Uni(f)); w.Write((short)0); return m.ToArray(); }
    /// A picture block as programs write it: header, then rows from the bottom up. v5 is the newer kind with see-through parts.
    static byte[] Dib(int w, int h, bool v5, int seed)
    {
        var m = new MemoryStream(); var o = new BinaryWriter(m); o.Write(v5 ? 124 : 40); o.Write(w); o.Write(h); o.Write((short)1); o.Write((short)32); o.Write(v5 ? 3 : 0); o.Write(w * h * 4); o.Write(0); o.Write(0); o.Write(0); o.Write(0);
        if (v5) { o.Write(0xFF0000); o.Write(0xFF00); o.Write(0xFF); o.Write(unchecked((int)0xFF000000)); o.Write(0x73524742); o.Write(new byte[48]); o.Write(4); o.Write(new byte[12]); }
        for (int i = 0; i < w * h; i++) o.Write(unchecked((int)0xFF000000) | (i * 7 + seed * 5000) & 0xFFFFFF); return m.ToArray();
    }
    static byte[] Png(int w, int h, Color c) { using (var b = new Bitmap(w, h)) using (var m = new MemoryStream()) { using (var g = Graphics.FromImage(b)) g.Clear(c); b.Save(m, ImageFormat.Png); return m.ToArray(); } }
    static ClipItem Top { get { lock (ring) return ring.Items.Count == 0 ? null : ring.Items[0]; } }
    static void Shapes(ClipWatcher w)
    {
        byte[] html = System.Text.Encoding.UTF8.GetBytes("Version:0.9\r\n<html><body><!--StartFragment--><img src=\"https://example.com/made-up.png\"><!--EndFragment--></body></html>\0"), yes = { 1, 0, 0, 0 }; const int DIB = 8, DIBV5 = 17, TEXT = 13, HDROP = 15;
        Action<string> pic = what => Ok(Top != null && Top.IsImage && Top.Thumb != null, "REQ-030 picture kept: " + what);
        Raw(DIB, Dib(60, 40, false, 1)); pic("plain picture block"); Raw(TEXT, Uni("between 1"));
        Raw(DIBV5, Dib(60, 40, true, 2)); pic("newer picture block"); Raw(TEXT, Uni("between 2"));
        Raw("HTML Format", html, "PNG", Png(50, 30, Color.Teal), DIBV5, Dib(50, 30, true, 3), "CanIncludeInClipboardHistory", yes); pic("the way a web browser copies one"); Raw(TEXT, Uni("between 3"));
        Raw("PNG", Png(50, 30, Color.Red)); pic("PNG only"); Raw(TEXT, Uni("between 4"));
        Raw("image/png", Png(50, 30, Color.Blue)); pic("PNG under its other name"); Raw(TEXT, Uni("between 5"));
        Raw(TEXT, Uni(" \r\n"), DIB, Dib(60, 40, false, 4)); pic("with blank text beside it, as Office does"); Raw(TEXT, Uni("between 6"));
        Raw(TEXT, Uni("https://example.com/made-up.png"), DIB, Dib(60, 40, false, 5)); pic("with only its web address beside it"); Raw(TEXT, Uni("between 7"));
        Raw(DIB, Dib(60, 40, false, 6), HDROP, Drop("C:\\made-up\\screenshot.png")); pic("with its saved file beside it, as screenshot tools do");
        Raw(TEXT, Uni("a\tb"), DIB, Dib(60, 40, false, 7)); Ok(Top != null && !Top.IsImage && Top.Text == "a\tb", "cells copied from a table stay text");
        string dir = Path.Combine(Path.GetTempPath(), "perch-test-" + Process.GetCurrentProcess().Id), one = Path.Combine(dir, "made-up notes.txt"), two = Path.Combine(dir, "made-up photo.png"); Directory.CreateDirectory(dir); File.WriteAllText(one, "made up"); File.WriteAllBytes(two, Png(90, 60, Color.Gold));
        Raw(HDROP, Drop(one)); Ok(Top.IsFiles && Top.FileLabel() == "made-up notes.txt" && Top.Thumb != null, "REQ-030.1 a copied file is kept, with its name and icon"); var f1 = Top; Raw(HDROP, Drop(two)); Ok(Top.IsFiles && ((Bitmap)Top.Thumb).Width == 90, "REQ-030.1 a copied photo file shows the photo");
        Raw(HDROP, Drop(one, two, dir)); Ok(Top.IsFiles && Top.Files.Length == 3 && Top.FileLabel() == "made-up notes.txt + 2 more", "REQ-030.1 several files and a folder are one item"); var f3 = Top; int n = Count;
        Ok(LoadNow(w, f1) && Clipboard.GetFileDropList().Count == 1 && Clipboard.GetFileDropList()[0] == one, "REQ-037 loading a file makes it ready to paste"); Thread.Sleep(300); Ok(Count == n, "REQ-040 loading a file does not add a duplicate");
        var eff = Clipboard.GetData("Preferred DropEffect") as MemoryStream; Ok(eff != null && (eff.ReadByte() & 2) == 0, "pasting copies the file and never moves it"); File.Delete(one); File.Delete(two); Ok(LoadNow(w, f3) && Clipboard.GetFileDropList().Count == 1, "files that are gone are left out"); Ok(!LoadNow(w, f1), "a file that is gone is reported"); Directory.Delete(dir);
        Raw(HDROP, Drop("Z:\\made-up\\not there.docx")); Ok(Top.IsFiles && Top.FileLabel() == "not there.docx", "a file that cannot be reached is still listed by name");
    }
    [DllImport("user32")] static extern bool OpenClipboard(IntPtr h); [DllImport("user32")] static extern bool CloseClipboard();
    static bool LoadNow(ClipWatcher w, ClipItem i) { bool ok = false; var e = new ManualResetEvent(false); w.Load(i, r => { ok = r; e.Set(); }); e.WaitOne(3000); return ok; }

    /// What the program counts on from any body, painted or drawn by code.
    static void Bodies_()
    {
        foreach (var name in new[] { "johnny", "virgo", "taurus" })
        {
            var c = new Character("characters\\" + name); var p = new Painter(c); double t = 0, up = 0; Func<string, double, bool, int[]> draw = (n, at, left) => { p.Draw(c.Get(n), new Mood { Time = t += .1, ClipTime = at, FaceLeft = left, FountainUp = up }, 1, false); return (int[])p.Out.Clone(); }; Tex card; using (var b = new Bitmap(60, 40)) { using (var g = Graphics.FromImage(b)) g.Clear(Color.White); card = Tex.From(b); }
            Ok(c.Clips.Keys.All(n => { double g = p.Gap(n, false); return p.LengthOf(n) > 0 && g >= .03 - 1e-9 && g <= .14 + 1e-9; }), "REQ-028 " + name + " knows how long each movement takes and how often to be drawn");
            foreach (var n in new[] { "hold_up", "note_out", "rest" })
            {   // two painters living through the same moments, one of them with a card
                p = new Painter(c); t = 0; for (int i = 0; i < 12; i++) draw(n, i * .1, false); var without = draw(n, 1.2, false); p = new Painter(c); t = 0; for (int i = 0; i < 12; i++) draw(n, i * .1, false); p.Card = card; var with = draw(n, 1.2, false);
                Ok(without.SequenceEqual(with) == (n == "rest"), "REQ-043 REQ-052 " + name + (n == "rest" ? " keeps the card away at rest" : " shows the card in " + n));
            }
            p = new Painter(c); t = 0; draw("walk", 0, false); draw("walk", .1, false); Ok(Math.Abs(p.Now - .1) < 1e-9, name + " tells how far the movement is"); up = 1; var wet = draw("walk", .2, false); up = 0; p = new Painter(c); t = 0; draw("walk", 0, false); draw("walk", .1, false); Ok(!wet.SequenceEqual(draw("walk", .2, false)), "REQ-074 " + name + " has a fountain");
        }
    }

    /// Someone whose sides differ keeps them where they are: turning round never moves the weapon to the other hand, and never mirrors the picture (REQ-028.4).
    static void Sides()
    {
        var c = new Character("characters\\taurus"); int checked_ = 0; string wrong = "";
        foreach (var n in new[] { "attention", "curious", "walk", "rest", "droopy", "waiting", "work", "stretch", "needs_you", "all_done" })
        {
            var body = new CodeBody(c, Bodies.Drawing("taurus")); double[] was = null, right = null; double t = 0, most = 0;
            for (int i = 0; i < 90; i++) { t += 1 / 30.0; bool left = i >= 45; var s = (double[])body.Step(c.Get(n), new Mood { Time = t, ClipTime = 0, FaceLeft = left, Look = 0 }).Clone(); if (i == 44) right = s; if (i > 44) { most = Math.Max(most, Math.Abs(s[(int)J.headYaw] - was[(int)J.headYaw])); if (s[(int)J.axeSide] > -.99) wrong += n + " axe; "; if (Math.Abs(s[(int)J.armNear] - right[(int)J.armNear]) > 6 || Math.Abs(s[(int)J.armFar] - right[(int)J.armFar]) > 6) wrong += n + " arms; "; } was = s; }
            if (most > 14) wrong += n + " head leaps " + most.ToString("0") + "; "; if ((n == "attention" || n == "walk" || n == "curious") && was[(int)J.headYaw] > -10) wrong += n + " does not look left; "; checked_++;
        }
        Ok(wrong == "" && checked_ == 10, "REQ-028.4 turning moves his head, not his arms or axe " + wrong);
        // the picture itself: light iron stays on the same half of the shoulders both ways
        Func<bool, double> iron = left => { var p = new Painter(c); p.Draw(c.Get("attention"), new Mood { Time = 1, Still = true, FaceLeft = left }, 1, false); double sum = 0; int count = 0; for (int y = p.GroundY - 115; y < p.GroundY - 85; y++) for (int x = 0; x < p.W; x++) { int v = p.Out[y * p.W + x], r = v >> 16 & 255, g = v >> 8 & 255, b = v & 255; if ((uint)v >> 24 == 255 && b > 120 && b >= r && Math.Abs(r - g) < 30) { sum += x - p.GroundX; count++; } } return count < 30 ? 0 : sum / count; };
        double a = iron(false), z = iron(true); Ok(a < -15 && z < -15, "REQ-028.4 the iron shoulder is on the same side facing right (" + a.ToString("0") + ") and left (" + z.ToString("0") + ")");
    }

    /// Nobody in particular: bones and nothing else, to check what every two-legged character gets for free.
    sealed class Sticks : Figure
    {
        public Sticks(bool stout) : base(new Build { Back = stout ? 30 : 60, Wide = new[] { 10.0, 10, 10, 10, 10, 10, 10 }, Neck = 12, UpperArm = 20, Forearm = 15 }, new[] { new Wash(0x808080, 0x404040, 0xC0C0C0) }, new[] { new Wash(0xFFFFFF, 0, 0xFFFFFF) }) { }
        protected override double Twist { get { return side * .2; } } protected override void Mixed(Wash[] w) { Colour = w[0].Base; Mixes++; } public int Colour, Mixes, Painted;
        protected override void Paint() { Painted++; double a; V foot = new V(this[J.footNearX], -this[J.footNearY]); Bend = Knee(hip, foot, 26, 26, 4, 1, out a); Thigh = (Bend - hip).Len; Shin = (foot - Bend).Len; Upper = (nearArm.Elbow - nearArm.Shoulder).Len; Fore = (nearArm.Hand - nearArm.Elbow).Len; Top = head; Chest = On(0, .8); Was = flipped; }
        public V Bend, Top, Chest; public double Thigh, Shin, Upper, Fore; public bool Was;
    }
    static void Figure_()
    {
        var ink = new Ink(); Func<Sticks, double, string, Sticks> pose = (f, scale, how) => { var p = Joints.Ease(); foreach (var q in how.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) p[Joints.Named[q.Split('=')[0]]] = double.Parse(q.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture); ink.Begin(60, 60, scale, 30, 55); f.Draw(ink, p, new Trail(), 0, false); return f; };
        var s = pose(new Sticks(false), 3, ""); Ok(Math.Abs(s.Upper - 20) < 1e-9 && Math.Abs(s.Fore - 15) < 1e-9 && Math.Abs(s.Thigh - 26) < 1e-9 && Math.Abs(s.Shin - 26) < 1e-9, "REQ-028.2 bones keep their length"); V paw = s.NearPaw, top = s.Top;
        pose(s, 3, "footNearX=22 footNearY=9 hipY=44 armNear=80"); Ok(Math.Abs(s.Thigh - 26) < 1e-9 && Math.Abs(s.Shin - 26) < 1e-9 && s.NearPaw.Y < paw.Y - 10, "REQ-028.2 also in another pose"); pose(s, 3, "hipY=90"); Ok(!double.IsNaN(s.Bend.X) && !double.IsNaN(s.Bend.Y), "a foot out of reach does no harm");
        pose(s, 3, "rootX=7 rootY=-5"); Ok(Math.Abs(s.NearPaw.X - paw.X - 7) < 1e-9 && Math.Abs(s.NearPaw.Y - paw.Y + 5) < 1e-9, "the whole body moves as one"); pose(s, 3, "headYaw=80"); Ok(s.Chest.X > pose(new Sticks(false), 3, "headYaw=-80").Chest.X + 1, "the chest turns along with the head");
        Ok(pose(new Sticks(true), 3, "").Top.Y > top.Y + 25, "a shorter back makes a shorter figure"); s = pose(new Sticks(false), 3, ""); int large = s.Colour; pose(s, 3, "lean=3"); Ok(s.Mixes == 1 && large == 0x808080, "REQ-029.1 colours are mixed once for each size"); pose(s, 1, ""); Ok(s.Colour == 0xFFFFFF && s.Mixes == 2, "REQ-029.1 and are bolder when small");
        foreach (var name in new[] { "virgo", "taurus" }) { var art = Bodies.Drawing(name); var p = new Character("characters\\" + name).Ease; ink.Begin(320, 320, 1, 160, 300); art.Draw(ink, p, new Trail(), 0, false); double wide = art.FarPaw.X - art.NearPaw.X; Ok(art is Figure && wide > 15 && wide < 110 && art.NearPaw.Y < -20, name + " stands on the shared bones, hands on either side"); }
        // carried along, the clothes hang back a little: the row of pixels at the hem, or the red rag, against the same picture at rest
        foreach (var name in new[] { "virgo", "taurus" }) foreach (var how in new[] { "stand", "dragged" })
        {
            var art = Bodies.Drawing(name); var ch = new Character("characters\\" + name); var p = (double[])ch.Ease.Clone(); if (how == "dragged") foreach (var kv in ch.Get(how).Tracks) { int j; if (Joints.Named.TryGetValue(kv.Key, out j)) p[j] = ch.Get(how).Flow(kv.Key, 0); }
            Func<double, double[]> cloth = push => { var tr = new Trail(); tr.Cloth[0] = tr.Cloth[1] = push; ink.Begin(320, 320, 1, 160, 300); art.Draw(ink, p, tr, 0, false); var px = new int[320 * 320]; ink.CopyTo(px); double sum = 0, count = 0, lo = 999, hi = 0;
                for (int y = name == "virgo" ? 280 : 260; y < (name == "virgo" ? 292 : 300); y++) for (int x = 0; x < 320; x++) { int c = px[y * 320 + x]; int rr = (int)(c >> 16 & 255), gg = (int)(c >> 8 & 255); if ((c >> 24 & 255) < 200 || name == "taurus" && (rr < 110 || gg > rr / 3)) continue; sum += x; count++; lo = Math.Min(lo, x); hi = Math.Max(hi, x); } return new[] { sum / count, hi - lo, count }; };
            double[] rest = cloth(0), right = cloth(-38), back = cloth(38); string seen = " (" + string.Join(" ", new[] { right, rest, back }.Select(q => q[0].ToString("0.0") + "/" + q[1])) + ")";
            Ok(right[0] < rest[0] - 1 && back[0] > rest[0] + 1, name + "'s clothes trail behind the way " + how + " is pulled" + seen); Ok(rest[2] > 20 && Math.Max(right[1], back[1]) < rest[1] + 14 && rest[0] - right[0] < 16 && back[0] - rest[0] < 16, "and are not stretched out of shape" + seen);
        }
    }

    /// A character drawn by code: complete, quick, and never jumping from one pose to another.
    static void Drawn_(string folder, string name, double zoom, int seed, bool tallest)
    {
        var c = new Character("characters\\" + folder); var p = new Painter(c) { Zoom = zoom }; var john = new Character("characters\\johnny");
        var missing = john.Clips.Keys.Where(n => !n.StartsWith("look_") && !n.StartsWith("idle_") && !c.Clips.ContainsKey(n)).Concat(c.Idles.Concat(new[] { c.Stunt ?? "rest" }).Where(n => !c.Clips.ContainsKey(n))).ToList(); Ok(missing.Count == 0, "REQ-028 " + name + " can do everything the jobs ask for " + string.Join(" ", missing));
        var unknown = c.Clips.Values.SelectMany(k => k.Tracks.Keys).Where(k => k != "follow" && !Joints.Named.ContainsKey(k)).Distinct().ToList(); Ok(unknown.Count == 0, "every movement names a real joint " + string.Join(" ", unknown));
        var st = c.Get("stretch"); string said = string.Join(" ", st.Say.Select(s => s.Value)).ToLower(); Ok(said.Contains("neck") && said.Contains("back") && said.Contains("arms"), "REQ-072.1 the stretch covers neck, back and arms");
        // real brain, forty minutes of odd events, thirty steps a second: the hips, head and back may never leap
        var b = new Brain(new Random(seed)) { Length = p.LengthOf, Idles = c.Idles, Stunt = c.Stunt, Restless = c.Restless, X = 700 }; var i = new BrainIn { CursorDistance = 900, Animations = true, FloorLeft = 0, FloorRight = 1500, Hour = 12, WalkSpeed = 34 }; var body = new CodeBody(c, Bodies.Drawing(folder)); var r = new Random(9); double worst = 0; string where = ""; double[] was = null; bool wasLeft = false; string wasClip = ""; int stood = 0;
        for (int n = 0; n < 40 * 60 * 30; n++)
        {
            if (n % 211 == 0) { i.CursorDistance = r.Next(4) == 0 ? 40 : 900; i.Focusing = r.Next(6) == 0; i.Hour = r.Next(5) == 0 ? 23 : 12; i.NoteOut = r.Next(8) == 0; } if (n % 397 == 0) { int e = r.Next(6); if (e == 0) b.Perform(Nudge.Stretch); else if (e == 1) b.AllDone(); else if (e == 2) b.Clicked(); else if (e == 3) { if (c.Stunt != null && r.Next(3) == 0) b.Show(c.Stunt); else b.HappyDrink(); } else if (e == 4) i.NeedsYou = r.Next(2) == 0; else b.Show("tuck"); }
            b.Tick(1 / 30.0, i); bool left = b.Facing < 0; var s = (double[])body.Step(c.Get(b.Clip), new Mood { Time = n / 30.0, ClipTime = b.ClipTime, FaceLeft = left, Look = b.Gaze == Gaze.None ? 0 : 1, GazeX = left ? -.4 : .4, GazeY = -.3 }).Clone();
            if (was != null && left == wasLeft) foreach (var q in new[] { new { J = J.hipY, Most = 3.2 }, new { J = J.hipX, Most = 3.2 }, new { J = J.lean, Most = 7.0 }, new { J = J.bend, Most = 8.0 }, new { J = J.headTurn, Most = 9.0 }, new { J = J.headPitch, Most = 9.0 }, new { J = J.moon, Most = .14 }, new { J = J.footNearX, Most = 6.0 } }) { double d = Math.Abs(s[(int)q.J] - was[(int)q.J]) / q.Most; if (d > worst) { worst = d; where = q.J + " going from " + wasClip + " to " + b.Clip; } }
            if (s[(int)J.moon] > .9) stood++; was = s; wasLeft = left; wasClip = b.Clip;
        }
        Ok(worst < 1, "REQ-028.2 " + name + ": no pose ever jumps (largest step " + (worst * 100).ToString("0") + "% of the limit, " + where + ")"); Ok(stood > 100, name + " did sit down along the way");
        Ok(Joints.All.Select(q => (int)q.Id).SequenceEqual(Enumerable.Range(0, (int)J.Count)), "REQ-028.2 every joint has its one row"); Ok(Joints.All.All(q => q.Turn.Twin == null || Joints.All[(int)q.Turn.Twin].Turn.Twin == q.Id), "REQ-028.2 joints that change places on a turn come in pairs");
        var wider = c.Clips.Values.SelectMany(k => k.Tracks).Where(k => Joints.Named.ContainsKey(k.Key) && Joints.All[Joints.Named[k.Key]].Range == Range.One && k.Value.Any(q => Math.Abs(q[1]) > 3)).Select(k => k.Key).Distinct().ToList(); Ok(wider.Count == 0, "joints said to run from 0 to 1 do " + string.Join(" ", wider));
        // turning round: hips and hair must be in the same place on screen just before and after the mirror flips
        var v = Joints.Ease(); v[(int)J.hipX] = 3; v[(int)J.headYaw] = 20; var o = (double[])v.Clone(); Joints.Swap(v); Ok(v[(int)J.hipX] == -3 && v[(int)J.headYaw] == -20 && v[(int)J.behind] == -1, "REQ-028.2 turning round mirrors her exactly"); Joints.Swap(v); Ok(v.Zip(o, (x, y) => Math.Abs(x - y)).Max() < 1e-9, "turning twice brings her back");
        double zc, zj; int pc = Place.PixelSize(240, 0, (int)Math.Round(c.Height / c.Grow), out zc), pj = Place.PixelSize(240, 0, john.Height, out zj); double taller = c.Height * pc * zc / (john.Height * pj * zj); if (tallest) Ok(Math.Abs(taller - 1.1) < .01, "REQ-029.1 " + name + " stands 10% taller than the chosen size"); else Ok(taller > 1.05, "REQ-029.1 " + name + " is bigger than Johnny (" + taller.ToString("0.00") + " of him)");
        // at desktop size skin, hair and gown must be far apart in brightness, or they run together
        p.Draw(c.Get("rest"), new Mood { Still = true }, 1, true); var lum = p.Out.Where(x => (x >> 24 & 255) > 250).Select(x => .3 * (x >> 16 & 255) + .59 * (x >> 8 & 255) + .11 * (x & 255)).OrderBy(x => x).ToList(); double dark = lum[lum.Count / 5], mid = lum[lum.Count / 2], light = lum[lum.Count * 9 / 10]; Ok(dark < 45 && (tallest ? light > 200 : light - dark > 130), "REQ-029.1 " + name + " darks and lights stay far apart when small (" + dark.ToString("0") + ", " + mid.ToString("0") + ", " + light.ToString("0") + ")");
        p.Draw(c.Get("rest"), new Mood(), 1, true); var w = Stopwatch.StartNew(); for (int n = 0; n < 60; n++) p.Draw(c.Get("walk"), new Mood { Time = n * .03, ClipTime = n * .03 }, 1, true); double ms = w.Elapsed.TotalMilliseconds / 60; Ok(ms < 30, "one drawing of " + name + " takes " + ms.ToString("0.0") + " ms");
        p.Draw(c.Get("rest"), new Mood { Time = 9, ClipTime = 2, Still = true }, 1, true); Ok(p.Out.Any(x => x != 0), "REQ-024 " + name + " can stand still when animations are off");
    }

    /// Both characters: nothing on screen before they come and after they go, whatever they were doing, and no jump at either end.
    static void ComingAndGoing(string name)
    {
        foreach (var from in new[] { "rest", "idle_sit", "walk" }) foreach (bool left in new[] { false, true })
        {
            var c = new Character("characters\\" + name); var p = new Painter(c) { Zoom = name == "johnny" ? 1.15 : 1.22 }; double t = 0, worst = 0; Func<int> seen = () => p.Out.Count(x => (x >> 24 & 255) > 20); Action<string, double> show = (n, at) => { var w = Stopwatch.StartNew(); p.Draw(c.Get(n), new Mood { Time = t += .1, ClipTime = at, FaceLeft = left }, 1, false); if (t > .3) worst = Math.Max(worst, w.Elapsed.TotalMilliseconds); };
            show("attention", 0); show("appear", 0); int before = seen(); double len = p.LengthOf("appear"); for (double u = .1; u <= len; u += .1) show("appear", u); int came = seen(); for (double u = 0; u < 2; u += .1) show(from, u); int whole = seen(); len = p.LengthOf("disappear"); for (double u = 0; u < len; u += .1) show("disappear", u); int most = seen(); show("disappear", len); int after = seen();
            show("appear", 0); int again = seen(); Ok(before == 0 && after == 0 && again == 0 && came > whole / 2 && whole > 1000, "REQ-001.1 " + name + " comes from nothing and leaves nothing, from " + from + (left ? " facing left" : "") + " (" + before + ", " + came + ", " + after + "; slowest drawing " + worst.ToString("0") + " ms)");
        }
    }

    /// The crack and the jolt: scenery that lets every click through, clears itself, and can go without the jolt.
    [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
    static void Strike()
    {
        var c = new Character("characters\\taurus"); var k = c.Get("needs_you"); double hit = k.Impact[0][0]; Ok(k.Struck(hit - .02, hit + .01).Count() == 1 && !k.Struck(hit + .01, hit + .04).Any() && !k.Struck(0, hit - .01).Any() && !c.Get("walk").Struck(0, 9).Any(), "REQ-064 one blow lands exactly once");
        int blows = 0; double at = -1; for (double t = 0; t < k.Length * 2; t += .033) { blows += k.Struck(at, t).Count(); at = t; } Ok(blows == 2, "REQ-064 and again on every round (" + blows + " in two)");
        var layers = typeof(Glass).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Where(f => f.FieldType == typeof(Layered)).ToList();
        foreach (bool shake in new[] { true, false }) using (var g = new Glass())
        {
            g.Picture = (l, r) => { using (var b = new Bitmap(r.Width, r.Height)) l.Put(b, r.X, r.Y, 255); return true; }; g.Strike(new Point(300, 300), 60, new Rectangle(0, 0, 640, 480), shake, 10); Ok(g.Showing && (shake || !g.Shaking && g.Jolt.IsEmpty), "REQ-064 the crack shows" + (shake ? "" : " without a jolt when that is off")); if (shake) Ok(g.Shaking, "REQ-064 the screen's picture is shaken");
            foreach (var f in layers) { var w = (Layered)f.GetValue(g); int style = GetWindowLong(w.Handle, -20); Ok((style & 0x20) != 0 && (style & 0x80000) != 0 && (style & 0x8000000) != 0, "REQ-064 clicks go straight through the " + f.Name); }
            double most = 0; for (double t = 0; t < Glass.Shake; t += .01) { g.Tick(10 + t); most = Math.Max(most, Math.Max(Math.Abs(g.Jolt.X), Math.Abs(g.Jolt.Y))); } g.Tick(10 + Glass.Shake + .01); Ok(!g.Shaking && g.Jolt.IsEmpty && g.Showing && most <= 12 && (most > 0) == shake, "REQ-064 the jolt is small and over within half a second (" + most + " pixels)");
            g.Tick(10 + Glass.Gone + .01); Ok(!g.Showing, "REQ-064 the crack clears by itself"); g.Strike(new Point(300, 300), 60, new Rectangle(0, 0, 640, 480), shake, 20); g.Clear(); Ok(!g.Showing && !g.Shaking, "REQ-064 and at once when the pet is hidden");
        }
    }

    static void Speed()
    {
        var items = Enumerable.Range(0, 5).Select(n => ClipItem.FromText("made-up " + n)).ToList(); items[1] = ClipItem.FromPng(new byte[] { 1 }); items[1].Thumb = new Bitmap(220, 120); var l = new ListWindow(); l.WarmUp(); var times = new List<double>();
        for (int i = 0; i < 20; i++) { var s = Stopwatch.StartNew(); l.Open(items, 500, 500, false, null); times.Add(s.Elapsed.TotalMilliseconds); l.Cancel(); }
        Console.WriteLine("      list opens in " + times[0].ToString("0") + " ms the first time, then " + times.Skip(1).Max().ToString("0") + " ms at worst"); Ok(times.Max() < 150, "NFR-001 the list opens within 150 ms");
        var c = new Character("characters\\johnny"); var p = new Painter(c);
        foreach (int k in new[] { 1, 2 }) { p.Draw(c.Get("rest"), new Mood(), k, false); var s = Stopwatch.StartNew(); for (int i = 0; i < 60; i++) p.Draw(c.Get("walk"), new Mood { Time = i * .03, ClipTime = i * .03 }, k, false); Console.WriteLine("      one drawing at " + k + "x takes " + (s.Elapsed.TotalMilliseconds / 60).ToString("0.0") + " ms"); }
        p.Draw(c.Get("walk"), new Mood { ClipTime = .3 }, 2, false); bool even = true; for (int y = 0; y < p.H; y += 2) for (int x = 0; x < p.W; x += 2) { int v = p.Out[y * p.W + x]; if (p.Out[y * p.W + x + 1] != v || p.Out[(y + 1) * p.W + x] != v || p.Out[(y + 1) * p.W + x + 1] != v) even = false; } Ok(even, "REQ-029 every pixel sits on one even grid at 200%");
        var allowed = new HashSet<int>(c.Palette) { 0, c.Outline }; Ok(p.Out.All(allowed.Contains), "REQ-029 only the fixed colours are used");
        foreach (var name in new[] { "rest", "attention", "curious", "idle_look", "idle_sway", "idle_scratch", "idle_hop", "walk", "clicked", "petted", "dragged", "falling", "landed", "droopy", "sprayed", "shake", "turn", "drink", "refreshed", "stretch", "focus_done", "work", "yawn", "asleep", "needs_you", "all_done", "tuck", "note_out", "hold_up" }) if (!c.Clips.ContainsKey(name)) Ok(false, "REQ-028 Johnny has no movement called " + name);
        p.Draw(c.Get("rest"), new Mood(), 1, false); int top = Enumerable.Range(0, p.H).First(y => Enumerable.Range(0, p.W).Any(x => p.Out[y * p.W + x] != 0)), bottom = Enumerable.Range(0, p.H).Last(y => Enumerable.Range(0, p.W).Any(x => p.Out[y * p.W + x] != 0)); Console.WriteLine("      he stands " + (bottom - top + 1) + " pixels tall"); Ok(Math.Abs(bottom - top + 1 - 144) <= 10, "REQ-029 about 144 pixels tall");
        using (var f = new Bitmap(48, 48)) foreach (Symbol sy in Enum.GetValues(typeof(Symbol))) using (var b = TaskbarIcon.Picture(f, 48, sy, 1)) Ok(b.Width == 48, "taskbar picture " + sy);
    }
}