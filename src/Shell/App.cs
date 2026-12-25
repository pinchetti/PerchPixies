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
                string data = Environment.GetEnvironmentVariable("PERCHPIXIES_DATA") ?? Beside() ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PerchPixies"); Directory.CreateDirectory(data);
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
        readonly string settingsFile, data, cast; readonly List<string> failed; int misses; readonly Settings set; readonly Pouch pouch; readonly Care care; readonly ClipRing ring = new ClipRing(5); readonly Waiting waiting = new Waiting(); readonly ClaudeWatch claude = new ClaudeWatch();
        readonly Character who; readonly Painter painter; readonly Brain brain; readonly Stage stage; readonly BrainIn sense = new BrainIn(); readonly Random rnd = new Random();
        readonly Layered pet = new Layered(); readonly Glass glass = new Glass(); string struckIn; double struckAt; readonly ListWindow list = new ListWindow(); readonly SayBubble say = new SayBubble(), note = new SayBubble(); readonly ThoughtBubble typing = new ThoughtBubble(); readonly TaskbarIcon icon; readonly Listener ears; readonly Hooks hooks; readonly ClipWatcher clips; readonly PetMenu menu;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 }; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        double last, slow, drawn = -9, blinkAt = 3, swing, swingV, lastX, lastDist, leavingFor, lastGaze; bool locked, hideForNow, fullScreen, bringOut, pressed, dragging, wasHover, listByPet; Point grab, pressAt; int cell = 1; double px = 1; string look; Rectangle floor; Thought out_; ClipItem cardFor; Action after; string greet;
        readonly HashSet<IntPtr> known = new HashSet<IntPtr>(); readonly Native.WinEvent onFront; IntPtr frontHook; double windowX; int strokes, strokeDir; double strokeAt; Point cursorWas;
        bool Hidden { get { return !bringOut && (hideForNow || fullScreen); } }

        public App(string data, string[] failedBefore)
        {
            settingsFile = Path.Combine(data, "settings.json"); set = Settings.Load(settingsFile); pouch = new Pouch(Path.Combine(data, "pouch.json")); care = new Care(set);
            this.data = data; failed = failedBefore.ToList(); string home = Path.GetDirectoryName(Application.ExecutablePath), came, wanted = failed.Count > 0 ? failed[failed.Count - 1] : set.Character; cast = Path.Combine(home, "characters"); if (!Directory.Exists(cast)) cast = Path.Combine(home, "..", "characters");
            who = Casting.Pick(cast, set.Character, failed, e => Program.Note(data, e), out came); if (who == null) throw new NobodyException(); if (came != set.Character) { set.Character = came; if (File.Exists(settingsFile)) set.Save(settingsFile); } // so the next start goes straight to someone who works
            painter = new Painter(who); brain = new Brain(rnd) { Length = who.LengthOf }; if (who.Idles != null) brain.Idles = who.Idles; stage = new Stage(brain, painter);
            brain.Left += Gone; brain.Arrived += () => { if (greet != null) Speak(greet, 7); greet = null; };
            brain.DrinkFinished += () => { care.HadDrink(); waiting.Remove(Nudge.Water); };
            icon = new TaskbarIcon(who.Name, Face()); icon.Clicked += IconClicked; icon.Quit += Quit; icon.Show();
            ears = new Listener(this); hooks = new Hooks(ears); hooks.Logic.Combo = set.Combo;
            list.WarmUp();
            hooks.Open += (x, y) => OpenList(x, y, true); hooks.Wheel += list.Wheel; hooks.Key += list.Key; hooks.Press += list.Press;
            list.Load += Load; list.Closed_ += () => { hooks.SetListOpen(false); listByPet = false; };
            clips = new ClipWatcher(); clips.Copied += i => ears.Do(() => ring.Add(i));
            menu = new PetMenu(this); typing.Keep += Keep;
            pet.MouseDown += PetDown; pet.MouseMove += PetMove; pet.MouseUp += PetUp;
            SystemEvents.SessionSwitch += Switched; onFront = Front; frontHook = Native.SetWinEventHook(3, 3, IntPtr.Zero, onFront, 0, 0, 0);
            Measure(); brain.X = set.X > 0 ? set.X : floor.Left + floor.Width * .7; lastX = brain.X;
            sense.Animations = Native.AnimationsOn(); Enter(); pet.Cursor = Cursors.Hand; timer.Tick += Tick; timer.Start(); Step(); pet.Show();
            if (came != wanted) Greet(Casting.Title(wanted) + " couldn't be drawn, so I came instead."); else if (!ears.KeysFree) Greet("Another app is using Ctrl+Alt+V, so that shortcut is off."); else if (!File.Exists(settingsFile)) { Greet("Hello! I'm " + who.Name + ". Click me to give me a thought."); set.Save(settingsFile); }
        }

        // ---- the regular beat ----
        void Tick(object o, EventArgs e) { Step(); }
        void Step()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(.1, now - last); if (dt < .028 && drawn > 0) return; last = now;
            if (now - slow >= 1) { double s = Math.Min(5, now - slow); slow = now; Slowly(s); }
            hooks.Logic.Paused = fullScreen && !bringOut;
            if (Hidden && brain.Passing) { if (brain.Leaving) { Gone(); if (stopped) return; } else brain.SkipIn(); } // a full-screen window came up: no show, just go
            if (Hidden) { if (out_ != null) { out_ = null; waiting.Add(Nudge.Thought); } if (brain.Thirsty) waiting.Add(Nudge.Water); glass.Clear(); if (pet.Visible) { pet.Hide(); say.Away(); note.Away(); typing.Away(); } icon.Draw(waiting.SymbolAt(now), Waiting.Pulse(now, Native.AnimationsOn())); brain.Tick(0, sense); return; }
            icon.Draw(Symbol.None, 1);
            Native.POINT c; Native.GetCursorPos(out c); Sense(c, dt, now);
            NextWaiting(); brain.Tick(dt, sense); if (stopped) return; Say_(now); try { Paint_(now, dt); misses = 0; } catch (Exception e) { Program.Note(data, e); if (++misses >= 3) { SendAnother(); return; } } if (!pet.Visible) pet.Show();
        }

        void Slowly(double seconds)
        {
            Measure(); if (!pet.Visible || !dragging) pet.StayOnTop(); glass.StayOnTop();
            bool was = fullScreen; fullScreen = IsFullScreen(); if (!fullScreen && was) bringOut = false; if (!fullScreen && !hideForNow) bringOut = false;
            double idle = Native.IdleSeconds(); sense.Hour = DateTime.Now.Hour; sense.Animations = Native.AnimationsOn(); sense.NightOn = set.NightOn; sense.AgentsBusy = set.ClaudeOn && who.Clips.ContainsKey("waiting") && claude.Busy(clock.Elapsed.TotalSeconds);
            care.Tick(seconds, idle, locked); Nudge n; while ((n = care.Take()) != Nudge.None) { if (n == Nudge.FocusDone && Hidden) waiting.Add(Nudge.FocusDone); else waiting.Add(n); }
            sense.Focusing = care.Focusing;
            if (out_ == null && pouch.NextDue(DateTime.Now) != null) waiting.Add(Nudge.Thought);
            if (!set.WaterOn) { waiting.Remove(Nudge.Water); if (brain.Thirsty && !brain.Fountain) brain.ForgetWater(); }
        }

        /// <summary>Acts out what is waiting, one at a time (REQ-006.3, REQ-071).</summary>
        void NextWaiting()
        {
            if (brain.Passing || waiting.Count == 0 || out_ != null || brain.Busy || typing.Visible || list.IsOpen) return;
            var n = waiting.Next(); if (n == Nudge.Thought) TakeOut(pouch.NextDue(DateTime.Now)); else { brain.Perform(n); if (n == Nudge.FocusDone) Speak("Focus done!", 4); }
        }

        void Sense(Native.POINT c, double dt, double now)
        {
            double cx = brain.X, cy = floor.Top - brain.Height - 62 * px, dx = c.X - cx, dy = c.Y - cy, away = Math.Max(0, Math.Sqrt(dx * dx + dy * dy) - 55 * px);
            sense.CursorDistance = away; sense.NearPixels = 140 * Native.DpiAt(c.X, c.Y) / 96.0; sense.WalkSpeed = 34 * px;
            if (away > lastDist + .5) leavingFor = .4; else leavingFor -= dt; sense.CursorLeaving = leavingFor > 0; lastDist = away;
            bool hover = pet.Visible && !brain.Passing && OnBody(c.X, c.Y); sense.Hover = hover; sense.Dragging = dragging; sense.NoteOut = out_ != null; sense.HoldingItem = list.IsOpen && listByPet;
            if (dragging) { sense.DragX = c.X - grab.X; sense.DragHeight = floor.Top - (c.Y - grab.Y); }
            if (hover && !wasHover) { string s = claude.Say(); if (s != "") { Speak(s, 4); claude.Seen(); } } wasHover = hover;
            // stroking: the cursor going back and forth over him
            if (hover && !pressed) { int d = Math.Sign(c.X - cursorWas.X); if (now - strokeAt > 1.2) strokes = 0; if (d != 0 && d != strokeDir) { strokeDir = d; strokes++; strokeAt = now; if (strokes >= 4) { strokes = 0; brain.Petted(); } } }
            cursorWas = new Point(c.X, c.Y);
            if (away <= sense.NearPixels && !dragging && Math.Abs(dx) > 34 * px && !brain.Fountain && brain.Clip != "walk") brain.Facing = dx > 0 ? 1 : -1;
        }

        void Say_(double now)
        {
            var tip = Tip(); say.Tick(); say.MoveTip(tip); note.MoveTip(tip); if (typing.Visible && note.Up) note.Away(); if (!note.Up && out_ != null && !typing.Visible && !brain.Passing) ShowNote();
        }
        Point Tip() { return new Point((int)(brain.X + brain.Facing * 4 * px), (int)(floor.Top - brain.Height - who.Tip * px)); }

        // ---- drawing ----
        void Paint_(double now, double dt)
        {
            bool lively = painter.Moving || brain.Clip != "rest" && brain.Clip != "asleep" && brain.Clip != "work" && brain.Clip != "droopy" || sense.CursorDistance <= sense.NearPixels;
            if (brain.Passing) lively = true; double gap = brain.Still ? .25 : lively ? .03 : brain.Clip == "asleep" ? .14 : .083; if (painter.Rate > 0 && !brain.Still) gap = brain.Passing || moved != brain.Clip || sense.Dragging || brain.Fountain ? .03 : 1 / painter.Rate; glass.Tick(now); if (now - drawn < gap && !glass.Shaking) return; double step = Math.Min(.3, now - drawn); drawn = now; moved = brain.Clip;
            var clip = who.Get(brain.Clip); var words = clip.WordsAt(brain.ClipTime); if (words != spoken) { spoken = words; if (words != null) Speak(words, 6); else say.Away(); } var m = new Mood { Time = now, ClipTime = brain.ClipTime, Lift = brain.ManeLift, Hover = brain.HoverLift, Still = brain.Still };
            if (brain.Gaze != Gaze.None)
            {
                double ex = brain.X + brain.Facing * 6 * px, ey = floor.Top - brain.Height - 98 * px, tx = brain.Gaze == Gaze.Window ? windowX : cursorWas.X, ty = brain.Gaze == Gaze.Window ? ey - 60 * px : cursorWas.Y, reach = 90 * px;
                m.GazeX = Math.Tanh((tx - ex) / reach) * brain.Facing; m.GazeY = Math.Tanh((ty - ey) / reach); m.Look = 1;
                // near the cursor, or glancing at it, his whole head goes: far enough up to show the underside of his jaw
                if (brain.Clip == "curious" && Math.Abs(tx - ex) > 34 * px) brain.Facing = tx > ex ? 1 : -1;
                if (brain.Clip == "attention" || brain.Clip == "curious")
                {
                    double angle = Math.Atan2(ey - ty, Math.Max(1, Math.Abs(tx - ex))) * 180 / Math.PI; bool onHim = Math.Abs(tx - ex) < 30 * px && Math.Abs(ty - ey) < 30 * px;
                    look = onHim ? null : Place.LookFor(angle, look); if (look != null && who.Clips.ContainsKey(look)) clip = who.Get(look);
                    m.Lean = look == "look_up" ? (75 - angle) * .2 : look == "look_upish" ? (40 - angle) * .35 : look == "look_down" ? (-45 - angle) * .15 : 0;
                }
                else look = null;
            }
            // the mane lags behind when he moves or turns, swings past, then settles
            m.Pull = Math.Max(-160, Math.Min(160, (brain.X - lastX) / Math.Max(.03, step) / px * brain.Facing)); double pull = (brain.X - lastX) / Math.Max(.03, step) / px * .12 * brain.Facing + (m.GazeY - lastGaze) * 45; lastX = brain.X; lastGaze = m.GazeY;
            for (double t = 0; t < step; t += .015) { swingV += (Math.Max(-40, Math.Min(40, -pull)) * 40 - swing * 60 - swingV * 6) * .015; swing += swingV * .015; } m.HeadSwing = Math.Max(-22, Math.Min(22, swing));
            if (now > blinkAt + .13) blinkAt = now + 1.5 + rnd.NextDouble() * 5; m.Blink = !brain.Still && now >= blinkAt ? 1 : 0;
            stage.Water(m, step);
            if (sense.HoldingItem && list.Selected != cardFor) { cardFor = list.Selected; painter.Card = cardFor == null ? null : Card(cardFor); painter.CardSpot = "hold_up"; }
            if (!sense.HoldingItem) { cardFor = null; painter.Card = out_ != null ? NoteCard() : null; painter.CardSpot = "note_out"; } painter.CardMirrored = m.FaceLeft;
            painter.Draw(clip, m, cell, set.Painted); Point jolt = glass.Jolt;
            pet.Put(painter.Out, painter.W, painter.H, (int)Math.Round(brain.X) - painter.GroundX * cell + jolt.X, (int)Math.Round(floor.Top - brain.Height) - painter.GroundY * cell + jolt.Y); Strike(clip, now);
        }

        /// <summary>Whether the movement being drawn has just hit the screen (REQ-064).</summary>
        void Strike(Clip clip, double now)
        {
            double t = who.Body != null ? who.Body.Now : brain.ClipTime, from = struckIn == clip.Name && t >= struckAt ? struckAt : -1; struckIn = clip.Name; struckAt = t; if (clip.Impact == null || brain.Still || !pet.Visible) { pet.Unseen = false; return; }
            foreach (var h in clip.Struck(from, t)) { glass.Strike(new Point((int)(brain.X + h[1] * px * brain.Facing), (int)(floor.Top + h[2] * px)), 85 * px, Screen.PrimaryScreen.Bounds, set.ShakeOn, now); pet.StayOnTop(); glass.StayOnTop(); }
            pet.Unseen = set.ShakeOn && clip.Impact.Any(h => t > h[0] - .3 && t < h[0]); // not in the picture that is about to be shaken: he moves on top of it
        }
        string spoken, moved; Tex noteCard;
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
            floor = new Rectangle(scr.Bounds.Left, top, scr.Bounds.Width, 1); double zoom; cell = Place.PixelSize(Native.DpiAt(scr.Bounds.Left + 10, scr.Bounds.Bottom - 10), set.Size, (int)Math.Round(who.Height / who.Grow), out zoom); if (painter.Zoom != zoom) painter.Zoom = zoom; px = cell * zoom;
            sense.FloorLeft = floor.Left + 70 * px; sense.FloorRight = floor.Right - 70 * px;
        }
        bool IsFullScreen()
        {
            var h = Native.GetForegroundWindow(); if (h == IntPtr.Zero || h == icon.Handle) return false; Native.RECT r; if (!Native.GetWindowRect(h, out r)) return false;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Windows.UI.Core.CoreWindow" || c == "XamlExplorerHostIslandWindow" || c == "MultitaskingViewFrame" || c == "ForegroundStaging") return false;
            var b = Screen.PrimaryScreen.Bounds; return Place.Covers(new Box(r.L, r.T, r.R - r.L, r.B - r.T), new Box(b.X, b.Y, b.Width, b.Height));
        }
        /// <summary>Whether a screen point is on a drawn pixel of the pet.</summary>
        bool OnBody(int x, int y)
        { int i = x - ((int)Math.Round(brain.X) - painter.GroundX * cell), j = y - ((int)Math.Round(floor.Top - brain.Height) - painter.GroundY * cell); return i >= 0 && j >= 0 && i < painter.W && j < painter.H && painter.Out.Length > j * painter.W + i && painter.Out[j * painter.W + i] != 0 && !OnFountain(x); }
        bool OnFountain(int x) { return brain.Fountain && (x - brain.X) * stage.Side > 42 * px; }
        void Front(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
        {
            if (h == IntPtr.Zero || !known.Add(h)) return; if (known.Count > 3000) known.Clear(); Native.RECT r; if (!Native.IsWindowVisible(h) || !Native.GetWindowRect(h, out r) || r.R - r.L < 200 || r.B - r.T < 120) return;
            string c = Native.ClassOf(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return; windowX = (r.L + r.R) / 2.0; brain.WindowOpened();
        }
        void Switched(object o, SessionSwitchEventArgs e) { if (e.Reason == SessionSwitchReason.SessionLock) locked = true; else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false; }

        // ---- touching him ----
        void PetDown(object o, MouseEventArgs e) { if (e.Button != MouseButtons.Left || brain.Passing) return; pressed = true; pressAt = Cursor.Position; grab = new Point(pressAt.X - (int)brain.X, pressAt.Y - (int)(floor.Top - brain.Height)); pet.Capture = true; }
        void PetMove(object o, MouseEventArgs e) { if (!pressed || dragging || OnFountain(pressAt.X)) return; var c = Cursor.Position; if (Math.Abs(c.X - pressAt.X) + Math.Abs(c.Y - pressAt.Y) > Math.Max(10, 7 * px)) { dragging = true; say.Away(); typing.Away(); } }
        void PetUp(object o, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { OpenMenu(false); return; } if (e.Button != MouseButtons.Left || !pressed) return; pressed = false; pet.Capture = false;
            if (dragging) { dragging = false; set.X = Math.Max(sense.FloorLeft, Math.Min(sense.FloorRight, brain.X)); set.Save(settingsFile); return; }
            if (OnFountain(pressAt.X)) { brain.FountainClicked(); Speak("Ahh, that's better.", 3); return; }
            brain.Clicked(); NewThought();
        }
        void IconClicked() { if (Hidden) { bringOut = fullScreen; ComeBack(); Step(); } else { brain.Clicked(); OpenMenu(true); } }

        public void NewThought() { say.Away(); note.Away(); typing.Open(Tip()); }
        public void OpenMenu(bool keyboard) { say.Away(); menu.Open(Tip(), keyboard, ears.Handle); }
        void Keep(string text, DateTime? due, int repeat)
        { pouch.Add(text, DateTime.Now, due, repeat); brain.Show("tuck"); Speak(due == null ? "Tucked away." : "Got it: " + TimeParser.Say(due.Value, repeat, DateTime.Now), 3); }
        void Speak(string s, double seconds) { if (!Hidden) say.Say(s, null, null, Tip(), seconds, null); }

        void TakeOut(Thought t) { if (t == null) return; out_ = t; ShowNote(); }
        void ShowNote()
        {
            var t = out_; say.Away(); note.Say(t.Text, Pouch.LateNote(t, DateTime.Now), new[] { "Done", "10 more minutes", "1 more hour" }, Tip(), 0, i =>
            { out_ = null; if (i == 0) { pouch.Done(t, DateTime.Now); brain.AllDone(); } else { pouch.PutOff(t, DateTime.Now, i == 1 ? 10 : 60); brain.Show("tuck"); } });
        }

        // ---- the list ----
        public void OpenList(int x, int y, bool byCtrl)
        {
            if (typing.Visible) typing.Away(); listByPet = pet.Visible && OnBody(x, y); hooks.SetListOpen(true); Rectangle? avoid = null;
            if (listByPet) avoid = new Rectangle((int)(brain.X - 62 * px), (int)(floor.Top - 190 * px), (int)(124 * px), (int)(150 * px)); list.Open(ring.Items, x, y, byCtrl, avoid);
        }
        void Load(int index) { var i = ring.Load(index); clips.Load(i, ok => { if (ok) return; bool gone = i.IsFiles && !i.Files.Any(ClipWatcher.Exists); ears.Do(() => Speak(gone ? "I can't find that file any more. It was moved or deleted." : "Another app is holding the clipboard. Try again?", 5)); }); }

        // ---- messages from outside ----
        void Heard(string line)
        {
            if (line == "quit") { Quit(); return; } if (line.StartsWith("who ")) { Become(line.Substring(4)); return; } if (line == "show") { if (hideForNow) ComeBack(); else brain.Clicked(); return; }
            var e = ClaudeEvent.Read(line); if (e == null || !set.ClaudeOn) return; claude.Take(e, clock.Elapsed.TotalSeconds); brain.NeedsYou(claude.NeedsYou); if (e.State == ClaudeState.Done && !Hidden && !brain.Leaving) brain.AllDone();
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
        public Settings Set { get { return set; } } public Care Care { get { return care; } } public Pouch Pouch { get { return pouch; } } public string Name { get { return who.Name; } }
        public void Save() { set.Save(settingsFile); hooks.Logic.Combo = set.Combo; Measure(); drawn = -9; }
        public void HadDrink() { care.HadDrink(); waiting.Remove(Nudge.Water); brain.HappyDrink(); }
        public void HadStretch() { care.HadStretch(); waiting.Remove(Nudge.Stretch); brain.Perform(Nudge.Stretch); }
        public void Forget() { list.Cancel(); ring.Clear(); Speak("All forgotten.", 2.5); }
        public void HideForNow() { Exit(() => { hideForNow = true; bringOut = false; }); }
        public void ListFromMenu() { var t = Tip(); OpenList(t.X, (int)(t.Y + 60 * px), false); }
        public IEnumerable<string> Everyone() { return Casting.Everyone(cast); }
        public bool Strikes { get { return who.Clips.Values.Any(c => c.Impact != null); } }
        public bool DrawnByCode { get { return who.Body != null; } }
        public void Become(string character)
        {
            if (character == set.Character) return; // whoever is here only leaves once the next one is known to work
            if (Casting.Try(cast, character, e => Program.Note(data, e)) == null) { Speak(Casting.Title(character) + " can't be drawn right now, so I'm staying. If they are new, run build.cmd first.", 8); return; }
            set.Character = character; set.X = brain.X; set.Save(settingsFile); Exit(() => { Stop(); Restart("--swap"); });
        }
        static void Restart(string args) { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, args) { UseShellExecute = false }); }
        /// <summary>The one on screen has stopped being drawable: start again without them instead of leaving an empty desktop.</summary>
        void SendAnother() { if (stopped) return; failed.Add(set.Character); Stop(); Restart("--swap --failed " + string.Join(",", failed)); }
        // ---- coming and going (REQ-001.1) ----
        void Greet(string s) { if (brain.Passing) greet = s; else Speak(s, 7); }
        void Enter() { if (sense.Animations && who.Clips.ContainsKey("appear")) brain.Arrive(); }
        void ComeBack() { if (!hideForNow) return; hideForNow = false; Enter(); }
        /// <summary>Plays the way out, then does what was asked. Asking a second time does not wait for the rest of it.</summary>
        void Exit(Action then)
        {
            if (after != null) { Gone(); return; } after = then; say.Away(); note.Away(); typing.Away(); list.Cancel(); greet = null; if (out_ != null) { out_ = null; waiting.Add(Nudge.Thought); }
            if (Hidden || !Native.AnimationsOn() || !who.Clips.ContainsKey("disappear")) Gone(); else brain.Leave();
        }
        void Gone() { var a = after; after = null; brain.SkipIn(); if (a != null) a(); }
        bool stopped;
        public void Quit() { Exit(Stop); }
        void Stop() { if (stopped) return; stopped = true; set.X = brain.X; set.Save(settingsFile); timer.Stop(); glass.Clear(); pet.Hide(); ExitThread(); }
        protected override void Dispose(bool d)
        {
            if (d) { glass.Dispose(); hooks.Dispose(); clips.Dispose(); SystemEvents.SessionSwitch -= Switched; Native.UnhookWinEvent(frontHook); foreach (Form f in new Form[] { pet, list, say, note, typing, icon, ears }) f.Dispose(); }
            base.Dispose(d);
        }
    }
}
