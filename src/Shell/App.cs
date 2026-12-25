using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            bool first; using (var one = new Mutex(true, "PerchPixies.OnlyOne" + (Environment.GetEnvironmentVariable("PERCHPIXIES_DATA") ?? "").GetHashCode(), out first))
            {
                if (args.Contains("--swap") && !first) try { first = one.WaitOne(8000); } catch (AbandonedMutexException) { first = true; } // the last character is still leaving
                if (args.Contains("--quit")) { Native.Tell("quit"); return 0; }
                string whom = args.SkipWhile(a => a != "--who").Skip(1).FirstOrDefault(); if (whom != null && !first) { Native.Tell("who " + whom); return 0; } // the same as choosing them in the menu
                if (!first) { Native.Tell("show"); return 0; }
                Native.SetCurrentProcessExplicitAppUserModelID("PerchPixies.Pet");
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                string data = Environment.GetEnvironmentVariable("PERCHPIXIES_DATA") ?? Beside() ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PerchPixies"); Directory.CreateDirectory(data); SavedFile.Trouble = e => Note(data, e);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (o, e) => Note(data, e.Exception); AppDomain.CurrentDomain.UnhandledException += (o, e) => Note(data, e.ExceptionObject as Exception);
                string gone = args.SkipWhile(a => a != "--failed").Skip(1).FirstOrDefault(); App app; try { app = new App(data, gone == null ? new string[0] : gone.Split(',')); }
                catch (NobodyException e) { Note(data, e); MessageBox.Show("None of the PerchPixies could be drawn, so nobody can come out. Running build.cmd in the project folder usually fixes this.", "PerchPixies"); return 1; }
                using (app) Application.Run(app);
                return 0;
            }
        }
        /// <summary>A "data" folder beside the program keeps everything together while Johnny is run from his project folder.</summary>
        static string Beside() { string d = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "..", "data")); return Directory.Exists(d) ? d : null; }
        /// <summary>Kind of error and place in the code only: messages could carry copied words.</summary>
        internal static void Note(string data, Exception e)
        { try { var f = Path.Combine(data, "errors.txt"); if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f); File.AppendAllText(f, DateTime.Now.ToString("s") + " " + e.GetType().Name + "\r\n" + e.StackTrace + "\r\n"); } catch (Exception) { } }
    }

    /// <summary>Not one character could be read and drawn.</summary>
    sealed class NobodyException : Exception { }

    /// <summary>Joins Johnny's body, brain and jobs.</summary>
    sealed class App : ApplicationContext
    {
        readonly string data, cast; readonly List<string> failed; int misses; readonly Settings set; readonly Pouch pouch; readonly Waiting waiting; readonly ClipRing ring = new ClipRing(5);
        readonly Character who; readonly Painter painter; readonly Brain brain; readonly Place place; readonly Presence presence; readonly Moment moment; readonly Touch touch; readonly BrainIn sense = new BrainIn(); readonly Random rnd = new Random();
        readonly Layered pet = new Layered(); readonly Glass glass = new Glass(); string struckIn; double struckAt; readonly ListWindow list = new ListWindow(); readonly SayBubble say = new SayBubble(), note = new SayBubble(); readonly ThoughtBubble typing = new ThoughtBubble(); readonly TaskbarIcon icon; readonly Listener ears; readonly Hooks hooks; readonly ClipWatcher clips; readonly PetMenu menu; readonly Calendars calendars; ConnectWindow connecting;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 }; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        double last, slow, drawn = -9; bool locked, stopped, listByPet; Card shown; ClipItem cardFor;
        readonly HashSet<IntPtr> known = new HashSet<IntPtr>(); readonly Native.WinEvent onFront; IntPtr frontHook; double windowX;

        public App(string data, string[] failedBefore)
        {
            set = Settings.Load(Path.Combine(data, "settings.json")); pouch = new Pouch(Path.Combine(data, "pouch.json")); waiting = new Waiting(set, pouch, new DayPlan(set, Path.Combine(data, "tasks-today.json")));
            this.data = data; failed = failedBefore.ToList(); string home = Path.GetDirectoryName(Application.ExecutablePath), came, wanted = failed.Count > 0 ? failed[failed.Count - 1] : set.Character; cast = Path.Combine(home, "characters"); if (!Directory.Exists(cast)) cast = Path.Combine(home, "..", "characters");
            who = Casting.Pick(cast, set.Character, failed, e => Program.Note(data, e), out came); if (who == null) throw new NobodyException(); if (came != set.Character) { set.Character = came; if (!set.IsNew()) set.Save(); } // so the next start goes straight to someone who works
            painter = new Painter(who); brain = new Brain(rnd) { Length = painter.LengthOf }; if (who.Idles != null) brain.Idles = who.Idles; brain.Stunt = who.Stunt; brain.Restless = who.Restless; place = new Place(brain); touch = new Touch(brain, place); moment = new Moment(brain, rnd);
            presence = new Presence(brain, who.Clips.ContainsKey("appear"), who.Clips.ContainsKey("disappear"), Native.AnimationsOn); presence.Gone += Gone; presence.Greeted += s => Speak(s, 7);
            brain.DrinkFinished += waiting.HadDrink;
            icon = new TaskbarIcon(who.Name, Face()); icon.Clicked += IconClicked; icon.Quit += Quit; icon.Show();
            ears = new Listener(this); hooks = new Hooks(ears); hooks.Logic.Combo = set.Combo;
            list.WarmUp();
            hooks.Open += (x, y) => OpenList(x, y, true); hooks.Wheel += list.Wheel; hooks.Key += list.Key; hooks.Press += list.Press;
            list.Load += Load; list.Closed_ += () => { hooks.SetListOpen(false); listByPet = false; };
            clips = new ClipWatcher(); clips.Copied += i => ears.Do(() => ring.Add(i));
            menu = new PetMenu(this); typing.Keep += Keep; typing.List += t => { waiting.AddTask(t, DateTime.Now); brain.Show("tuck"); };
            calendars = new Calendars(Path.Combine(data, "calendars.json"), waiting.Agenda, ears.Do); calendars.Lost += n => Speak("I can't read your calendar " + ClipItem.OneLine(n, 40) + " any more. Its link may have changed: disconnect it in my menu and connect it again.", 15);
            pet.MouseDown += PetDown; pet.MouseMove += PetMove; pet.MouseUp += PetUp;
            SystemEvents.SessionSwitch += Switched; onFront = Front; frontHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, onFront, 0, 0, 0);
            Measure(); brain.X = set.X > 0 ? set.X : place.Usual;
            sense.Animations = Native.AnimationsOn(); presence.Come(); pet.Cursor = Cursors.Hand; timer.Tick += Tick; timer.Start(); Step(); pet.Show();
            if (came != wanted) presence.Greet(Casting.Title(wanted) + " couldn't be drawn, so I came instead."); else if (!ears.KeysFree) presence.Greet("Another app is using Ctrl+Alt+V, so that shortcut is off."); else if (set.IsNew()) { presence.Greet("Hello! I'm " + who.Name + ". Click me to give me a thought."); set.Save(); }
        }

        // ---- the regular beat ----
        void Tick(object o, EventArgs e) { Step(); }
        void Step()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(.1, now - last); if (dt < .028 && drawn > 0) return; last = now;
            if (now - slow >= 1) { double s = Math.Min(5, now - slow); slow = now; Slowly(s); }
            hooks.Logic.Paused = presence.FullScreen;
            presence.Beat(); if (stopped) return;
            if (presence.Hidden) { waiting.Hide(); glass.Clear(); if (pet.Visible) { pet.Hide(); say.Away(); note.Away(); typing.Away(); } icon.Draw(waiting.SymbolAt(now), Waiting.Pulse(now, Native.AnimationsOn())); brain.Tick(0, sense); return; }
            icon.Draw(Symbol.None, 1);
            Native.POINT c; Native.GetCursorPos(out c); Sense(c, now);
            NextWaiting(); brain.Tick(dt, sense); if (stopped) return; Say_(now); try { Paint_(now, dt); misses = 0; } catch (Exception e) { Program.Note(data, e); if (++misses >= 3) { SendAnother(); return; } } if (!pet.Visible) pet.Show();
        }

        double unsaved; // the counts towards a stretch and a drink go into the settings, so a restart does not lose them (REQ-079.1)
        void Slowly(double seconds)
        {
            Measure(); if (!pet.Visible || !touch.Carrying) pet.StayOnTop(); glass.StayOnTop();
            presence.Screen(IsFullScreen()); set.Beat();
            double idle = Native.IdleSeconds(); sense.Hour = DateTime.Now.Hour; sense.Animations = Native.AnimationsOn(); sense.NightOn = set.NightOn; sense.AgentsBusy = who.Clips.ContainsKey("waiting") && waiting.AgentsBusy(DateTime.Now);
            calendars.Beat(DateTime.Now, set.CalendarOn); waiting.Beat(seconds, idle, locked, DateTime.Now); sense.Focusing = waiting.Focusing; if ((unsaved += seconds) >= 300) { unsaved = 0; set.Save(); } if (!waiting.Thirsty && brain.Thirsty && !brain.Fountain) brain.ForgetWater();
        }

        /// <summary>Acts out what is waiting, one at a time (REQ-006.3, REQ-071).</summary>
        void NextWaiting()
        {
            bool able = !brain.Passing && !typing.Visible && !list.IsOpen; var n = waiting.Next(able && !brain.Busy, DateTime.Now, able); if (waiting.Held != null && n != Nudge.None) ShowNote(); else brain.Perform(n); if (n == Nudge.FocusDone) Speak("Focus done!", 4);
        }

        void Sense(Native.POINT c, double now)
        {
            sense.WindowX = place.Units(windowX, 0).X; sense.NearPixels = 140 * Native.DpiAt(c.X, c.Y) / 96.0; sense.WalkSpeed = 34 * place.Px; sense.NoteOut = waiting.Held != null; sense.HoldingItem = list.IsOpen && listByPet;
            if (touch.Look(c.X, c.Y, pet.Visible && OnBody(c.X, c.Y), now, sense) == Gesture.Stroke) brain.Petted();
            string news = waiting.Looked(sense.Hover, touch.Moved); if (news != "") Speak(news, 4); sense.NeedsYou = waiting.NeedsYou;
        }

        void Say_(double now)
        {
            var tip = Tip(); say.Tick(); say.MoveTip(tip); note.MoveTip(tip); if (note.Up && (typing.Visible || shown != waiting.Held)) note.Away(); if (!note.Up && waiting.Held != null && !typing.Visible && !brain.Passing || note.Up && waiting.Held != null && waiting.Held.Says(DateTime.Now) != noteSays) ShowNote();
        }
        static Point At(Spot s) { return new Point((int)s.X, (int)s.Y); }
        Point Tip() { return At(place.Ahead(4, who.Tip)); }

        // ---- drawing ----
        void Paint_(double now, double dt)
        {
            double gap = moment.Wait(sense.Dragging, painter.Gap(brain.Clip, sense.CursorDistance <= sense.NearPixels)); glass.Tick(now); if (now - drawn < gap && !glass.Shaking) return; double step = Math.Min(.3, now - drawn); drawn = now;
            var clip = who.Get(brain.Clip, brain.Look); var words = clip.WordsAt(brain.ClipTime); if (words != spoken) { spoken = words; if (words != null) Speak(words, 6); else say.Away(); } var m = moment.Next(now, step, place.Px);
            if (sense.HoldingItem && list.Selected != cardFor) { cardFor = list.Selected; painter.Card = cardFor == null ? null : Card(cardFor); }
            if (!sense.HoldingItem) { cardFor = null; painter.Card = waiting.Held != null ? NoteCard() : null; }
            painter.Draw(clip, m, place.Cell, set.Painted); Point jolt = glass.Jolt, corner = At(place.Corner(painter.GroundX, painter.GroundY));
            pet.Put(painter.Out, painter.W, painter.H, corner.X + jolt.X, corner.Y + jolt.Y); Strike(clip, now);
        }

        /// <summary>Whether the movement being drawn has just hit the screen (REQ-064).</summary>
        void Strike(Clip clip, double now)
        {
            double t = painter.Now, from = struckIn == clip.Name && t >= struckAt ? struckAt : -1; struckIn = clip.Name; struckAt = t; if (clip.Impact == null || brain.Still || !pet.Visible) { pet.Unseen = false; return; }
            foreach (var h in clip.Struck(from, t)) { glass.Strike(At(place.Ahead(h[1], -h[2])), 85 * place.Px, Screen.PrimaryScreen.Bounds, set.ShakeOn, now); pet.StayOnTop(); glass.StayOnTop(); }
            pet.Unseen = set.ShakeOn && clip.Impact.Any(h => t > h[0] - .3 && t < h[0]); // not in the picture that is about to be shaken: he moves on top of it
        }
        string spoken; Tex noteCard;
        Tex NoteCard() { return noteCard ?? (noteCard = Tex.From(CardPicture(null))); }
        Tex Card(ClipItem i) { using (var b = CardPicture(i)) return Tex.From(b); }
        Bitmap CardPicture(ClipItem i)
        {
            int u = 3; var b = new Bitmap(46 * u, 30 * u, PixelFormat.Format32bppPArgb);
            using (var g = Style.Start(b)) using (var paper = new SolidBrush(Color.FromArgb(0xF9, 0xEC, 0xD6))) using (var pen = new Pen(Color.FromArgb(0x9F, 0x7F, 0x59), 1.4f * u)) using (var ink = new SolidBrush(Style.Ink))
            {
                g.FillRectangle(paper, u, u, 44 * u, 28 * u);
                if (i == null) { g.DrawLine(pen, 7 * u, 9 * u, 38 * u, 9 * u); g.DrawLine(pen, 7 * u, 15 * u, 34 * u, 15 * u); g.DrawLine(pen, 7 * u, 21 * u, 24 * u, 21 * u); }
                else if (i.Thumb != null) { var t = (Bitmap)i.Thumb; float k = Math.Min(40f * u / t.Width, (i.IsFiles ? 15f : 24f) * u / t.Height); g.DrawImage(t, (46 * u - t.Width * k) / 2, i.IsFiles ? 2.5f * u : (30 * u - t.Height * k) / 2, t.Width * k, t.Height * k); if (i.IsFiles) using (var f = new Font("Segoe UI", 7.5f * u, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(ClipItem.OneLine(i.FileLabel(), 14), f, ink, new RectangleF(2 * u, 17.5f * u, 43 * u, 11 * u)); }
                else using (var f = new Font("Segoe UI", 9.5f * u, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString(ClipItem.OneLine(i.IsFiles ? i.FileLabel() : i.Text, 60), f, ink, new RectangleF(3 * u, 2 * u, 41 * u, 26 * u));
            }
            return b;
        }
        Bitmap Face()
        {
            double was = painter.Zoom; painter.Zoom = 1; painter.Draw(who.Get("attention"), new Mood { ClipTime = 0, Look = 1 }, 1, false); painter.Zoom = was; int l = who.GroundX - 47, t = who.GroundY - 143, n = 84; var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) b.SetPixel(x, y, Color.FromArgb(painter.Out[(t + y) * painter.W + l + x])); return b;
        }

        // ---- places ----
        void Measure()
        {
            var scr = Screen.PrimaryScreen; var a = new Native.APPBAR { Size = Marshal.SizeOf(typeof(Native.APPBAR)) }; int top = scr.Bounds.Bottom;
            if (Native.SHAppBarMessage(5, ref a) != IntPtr.Zero && a.Edge == 3) { bool autoHide = ((int)Native.SHAppBarMessage(4, ref a) & 1) != 0; if (!autoHide) top = a.Rc.T; }
            var tray = Native.FindWindow("Shell_TrayWnd", null); Native.RECT r; if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out r) && r.T > scr.Bounds.Top + scr.Bounds.Height / 2) top = Math.Min(r.T, scr.Bounds.Bottom);
            place.Measure(new Box(scr.Bounds.Left, scr.Bounds.Top, scr.Bounds.Width, scr.Bounds.Height), top, Native.DpiAt(scr.Bounds.Left + 10, scr.Bounds.Bottom - 10), set.Size, (int)Math.Round(who.Height / who.Grow)); if (painter.Zoom != place.Zoom) painter.Zoom = place.Zoom;
            sense.FloorLeft = place.Left; sense.FloorRight = place.Right;
        }
        bool IsFullScreen()
        {
            var h = Native.GetForegroundWindow(); if (h == IntPtr.Zero || h == icon.Handle) return false; Native.RECT r; if (!Native.GetWindowRect(h, out r)) return false;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow" || c == "MultitaskingViewFrame" || c == "ForegroundStaging") return false;
            var b = Screen.PrimaryScreen.Bounds; return Place.Covers(new Box(r.L, r.T, r.R - r.L, r.B - r.T), new Box(b.X, b.Y, b.Width, b.Height));
        }
        /// <summary>Whether a screen point is on a drawn pixel of the pet.</summary>
        bool OnBody(int x, int y)
        { return place.OnPicture(x, y, painter.Out, painter.W, painter.H, painter.GroundX, painter.GroundY) && !place.OnFountain(x); }
        void Front(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
        {
            if (h == IntPtr.Zero || !known.Add(h)) return; if (known.Count > 3000) known.Clear(); Native.RECT r; if (!Native.IsWindowVisible(h) || !Native.GetWindowRect(h, out r) || r.R - r.L < 200 || r.B - r.T < 120) return;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return; windowX = (r.L + r.R) / 2.0; brain.WindowOpened();
        }
        void Switched(object o, SessionSwitchEventArgs e) { if (e.Reason == SessionSwitchReason.SessionLock) locked = true; else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false; }

        // ---- touching him ----
        void PetDown(object o, MouseEventArgs e) { var c = Cursor.Position; if (e.Button == MouseButtons.Left && touch.Press(c.X, c.Y)) pet.Capture = true; }
        void PetMove(object o, MouseEventArgs e) { var c = Cursor.Position; if (touch.Pull(c.X, c.Y) == Gesture.Lift) { say.Away(); typing.Away(); } }
        void PetUp(object o, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { OpenMenu(false); return; } if (e.Button != MouseButtons.Left) return; var did = touch.Release(); if (did != Gesture.None) pet.Capture = false;
            if (did == Gesture.Drop) { set.X = Math.Max(sense.FloorLeft, Math.Min(sense.FloorRight, brain.X)); set.Save(); }
            else if (did == Gesture.Fountain) { brain.FountainClicked(); Speak("Ahh, that's better.", 3); }
            else if (did == Gesture.Click) { brain.Clicked(); NewThought(); }
        }
        void IconClicked() { if (presence.Call()) Step(); else { brain.Clicked(); OpenMenu(true); } }

        public void NewThought() { say.Away(); note.Away(); typing.Open(Tip()); }
        public void NewTask() { say.Away(); note.Away(); typing.Open(Tip(), true); }
        public void Recap() { var c = waiting.Recap(DateTime.Now); say.Say(c.Says(DateTime.Now), c.Small(DateTime.Now), new[] { "Thanks" }, Tip(), 30, i => { }); }
        public Calendars Calendars { get { return calendars; } }
        public void ConnectCalendar()
        {
            if (connecting != null && !connecting.IsDisposed) { connecting.Activate(); return; } var t = Tip(); connecting = new ConnectWindow(who.Name, t);
            // the link was copied to get it here, so it is in his list of copied items: out of there again
            connecting.Try += (link, then) => calendars.Connect(link, (e, text) => { if (e != null) { ring.Forget(i => i.Text != null && Calendars.Clean(i.Text) == Calendars.Clean(link)); brain.AllDone(); if (!set.CalendarOn) { set.CalendarOn = true; set.Save(); } } then(e != null, text); });
            connecting.Show();
        }
        public void OpenMenu(bool keyboard) { say.Away(); menu.Open(Tip(), keyboard, ears.Handle); }
        void Keep(string text, DateTime? due, int repeat)
        { pouch.Add(text, DateTime.Now, due, repeat); brain.Show("tuck"); Speak(due == null ? "Tucked away." : "Got it: " + TimeParser.Say(due.Value, repeat, DateTime.Now), 3); }
        void Speak(string s, double seconds) { if (!presence.Hidden) say.Say(s, null, null, Tip(), seconds, null); }

        /// <summary>The card in his hand, with the answers there are to it.</summary>
        string noteSays;
        void ShowNote() { var c = shown = waiting.Held; if (c == null) return; say.Away(); note.Say(noteSays = c.Says(DateTime.Now), c.Small(DateTime.Now), c.InHand.Select(a => a.Say).ToArray(), Tip(), 0, i => Answer(c, c.InHand[i])); }
        /// <summary>The same from the bubble and from the menu.</summary>
        public void Answer(Card c, Choice a)
        {
            if (a.Link != null) { try { System.Diagnostics.Process.Start(a.Link); } catch (Exception e) { Program.Note(data, e); Speak(a.Stuck, 6); return; } Speak(a.Opened, 6); }
            waiting.Answer(c, a, DateTime.Now); if (a.Finishes) brain.AllDone(); else brain.Show("tuck");
        }

        // ---- the list ----
        public void OpenList(int x, int y, bool byCtrl)
        {
            if (typing.Visible) typing.Away(); listByPet = pet.Visible && OnBody(x, y); hooks.SetListOpen(true); Rectangle? avoid = null;
            if (listByPet) { var r = place.Reach; avoid = new Rectangle(r.L, r.T, r.W, r.H); } list.Open(ring.Items, x, y, byCtrl, avoid);
        }
        void Load(int index) { var i = ring.Load(index); clips.Load(i, ok => { if (ok) return; bool gone = i.IsFiles && !i.Files.Any(ClipWatcher.Exists); ears.Do(() => Speak(gone ? "I can't find that file any more. It was moved or deleted." : "Another app is holding the clipboard. Try again?", 5)); }); }

        // ---- messages from outside ----
        void Heard(string line)
        {
            if (line == "quit") { Quit(); return; } if (line.StartsWith("who ")) { Become(line.Substring(4)); return; } if (line == "show") { if (!presence.Return()) brain.Clicked(); return; }
            if (waiting.Heard(line, DateTime.Now) && !presence.Hidden && !brain.Leaving) brain.AgentFinished(waiting.Focusing);
        }
        sealed class Listener : Form
        {
            readonly App a; public readonly bool KeysFree;
            public Listener(App a) { this.a = a; Text = Native.Title; ShowInTaskbar = false; var h = Handle; KeysFree = Native.RegisterHotKey(h, 1, 0x4003, 0x56); Native.RegisterHotKey(h, 2, 0x4003, 0x4A); }
            protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }
            public void Do(Action x) { try { BeginInvoke(x); } catch (InvalidOperationException) { } }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x312) { var c = Cursor.Position; if ((int)m.WParam == 1) a.OpenList(c.X, c.Y, false); else a.OpenMenu(true); return; }
                if (m.Msg == 0x4A) { var d = (Native.COPYDATA)Marshal.PtrToStructure(m.LParam, typeof(Native.COPYDATA)); if (d.Tag == (IntPtr)0x5050 && d.Size < 4000) { string s = Marshal.PtrToStringUni(d.Data, d.Size / 2); Do(() => a.Heard(s)); } m.Result = (IntPtr)1; return; }
                base.WndProc(ref m);
            }
        }

        // ---- for the menu ----
        public Settings Set { get { return set; } } public Waiting Waiting { get { return waiting; } } public string Name { get { return who.Name; } }
        public void Save() { set.Save(); hooks.Logic.Combo = set.Combo; Measure(); drawn = -9; }
        public void HadDrink() { waiting.HadDrink(); brain.HappyDrink(); }
        public void HadStretch() { waiting.HadStretch(); brain.Perform(Nudge.Stretch); }
        public void Forget() { list.Cancel(); ring.Clear(); Speak("All forgotten.", 2.5); }
        public void HideForNow() { Leave(Wish.Hide); }
        public void ListFromMenu() { var t = Tip(); OpenList(t.X, (int)(t.Y + 60 * place.Px), false); }
        public IEnumerable<string> Everyone() { return Casting.Everyone(cast); }
        public bool Strikes { get { return who.Clips.Values.Any(c => c.Impact != null); } }
        public bool OneLook { get { return painter.OneLook; } }
        public void Become(string character)
        {
            if (character == set.Character) return; // whoever is here only leaves once the next one is known to work
            if (Casting.Try(cast, character, e => Program.Note(data, e)) == null) { Speak(Casting.Title(character) + " can't be drawn right now, so I'm staying. If they are new, run build.cmd first.", 8); return; }
            set.Character = character; set.X = brain.X; set.Save(); Leave(Wish.Switch);
        }
        static void Restart(string args) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = false }); }
        /// <summary>The one on screen has stopped being drawable: start again without them instead of leaving an empty desktop.</summary>
        void SendAnother() { if (stopped) return; failed.Add(set.Character); Stop(); Restart("--swap --failed " + string.Join(",", failed)); }
        // ---- coming and going (REQ-001.1) ----
        void Leave(Wish why) { say.Away(); note.Away(); typing.Away(); list.Cancel(); waiting.Hide(); presence.Leave(why); }
        void Gone(Wish why) { if (why != Wish.Hide) Stop(); if (why == Wish.Switch) Restart("--swap"); }
        public void Quit() { Leave(Wish.Quit); }
        void Stop() { if (stopped) return; stopped = true; set.X = brain.X; set.Save(); timer.Stop(); glass.Clear(); pet.Hide(); ExitThread(); }
        protected override void Dispose(bool d)
        {
            if (d) { glass.Dispose(); hooks.Dispose(); clips.Dispose(); SystemEvents.SessionSwitch -= Switched; Native.UnhookWinEvent(frontHook); if (connecting != null) connecting.Dispose(); foreach (Form f in new Form[] { pet, list, say, note, typing, icon, ears }) f.Dispose(); }
            base.Dispose(d);
        }
    }
}
