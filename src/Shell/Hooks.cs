using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using PerchPixies.Core;

namespace PerchPixies.Shell
{
    /// <summary>
    /// Watches the mouse on its own thread, so nothing Johnny does can slow the pointer. Every message is passed on
    /// except the ones HookLogic keeps. Windows removes the hook by itself if the program ends for any reason.
    /// </summary>
    sealed class Hooks : IDisposable
    {
        public readonly HookLogic Logic = new HookLogic();
        public volatile bool ListOpen;
        public event Action<int, int> Open = delegate { };         // the combination was pressed, at x, y
        public event Action<int, int> Press = delegate { };        // a click passed by while the list was open
        public event Action<int> Wheel = delegate { };
        public event Action<ListKey> Key = delegate { };

        readonly Control ui; Control own; Thread thread; IntPtr mouse, keys; readonly Native.HookProc onMouse, onKey; uint keyOwed;

        public Hooks(Control ui)
        {
            this.ui = ui; onMouse = OnMouse; onKey = OnKey;
            var ready = new ManualResetEvent(false);
            thread = new Thread(() =>
            {
                own = new Control(); own.CreateControl(); var force = own.Handle; Install(); ready.Set();
                var again = new System.Windows.Forms.Timer { Interval = 600000 }; again.Tick += (s, e) => { if (!ListOpen) Install(); }; again.Start(); // Windows can drop a hook silently
                Application.Run(); Remove();
            });
            thread.IsBackground = true; thread.Priority = ThreadPriority.Highest; thread.SetApartmentState(ApartmentState.STA); thread.Start(); ready.WaitOne();
        }
        public bool Working { get { return mouse != IntPtr.Zero; } }
        void Install() { if (mouse != IntPtr.Zero) Native.UnhookWindowsHookEx(mouse); mouse = Native.SetWindowsHookEx(14, onMouse, Native.GetModuleHandle(null), 0); }
        void Remove() { if (mouse != IntPtr.Zero) Native.UnhookWindowsHookEx(mouse); if (keys != IntPtr.Zero) Native.UnhookWindowsHookEx(keys); mouse = keys = IntPtr.Zero; }

        /// <summary>The keyboard is watched only while the list is open, and only its own few keys are kept.</summary>
        public void SetListOpen(bool open)
        {
            ListOpen = open;
            own.BeginInvoke((Action)(() =>
            {
                if (open && keys == IntPtr.Zero) keys = Native.SetWindowsHookEx(13, onKey, Native.GetModuleHandle(null), 0);
                else if (!open && keys != IntPtr.Zero && keyOwed == 0) { Native.UnhookWindowsHookEx(keys); keys = IntPtr.Zero; }
            }));
        }
        void Post(Action a) { try { ui.BeginInvoke(a); } catch (InvalidOperationException) { } }

        IntPtr OnMouse(int code, IntPtr w, IntPtr l)
        {
            try
            {
                if (code == 0 && (int)w != 0x200)
                {
                    var m = (Native.MSLL)Marshal.PtrToStructure(l, typeof(Native.MSLL)); int x = m.Pt.X, y = m.Pt.Y;
                    switch (Logic.Mouse((int)w, Native.Down(0x11), ListOpen, Native.Down(0x10)))
                    {
                        case HookAct.SwallowAndOpen: Post(() => Open(x, y)); return (IntPtr)1;
                        case HookAct.Swallow: if ((int)w == 0x20A) { int d = (short)(m.Data >> 16); Post(() => Wheel(d)); } return (IntPtr)1;
                        case HookAct.PassAndTell: Post(() => Press(x, y)); break;
                    }
                }
            }
            catch (Exception) { }
            return Native.CallNextHookEx(mouse, code, w, l);
        }
        IntPtr OnKey(int code, IntPtr w, IntPtr l)
        {
            try
            {
                if (code == 0)
                {
                    uint vk = (uint)Marshal.ReadInt32(l); bool down = (int)w == 0x100 || (int)w == 0x104;
                    if (!down && vk == keyOwed) { keyOwed = 0; if (!ListOpen) SetListOpen(false); return (IntPtr)1; }
                    if (down && (ListOpen || vk == keyOwed))
                    {
                        ListKey? k = vk == 0x1B ? ListKey.Esc : vk == 0x0D ? ListKey.Enter : vk == 0x26 ? ListKey.Up : vk == 0x28 ? ListKey.Down : (ListKey?)null;
                        if (k != null) { keyOwed = vk; if (ListOpen) Post(() => Key(k.Value)); return (IntPtr)1; }
                    }
                }
            }
            catch (Exception) { }
            return Native.CallNextHookEx(keys, code, w, l);
        }
        public void Dispose() { if (own != null && own.IsHandleCreated) { own.BeginInvoke((Action)Application.ExitThread); thread.Join(1000); } }
    }
}
