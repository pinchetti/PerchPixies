using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PerchPixies.Shell
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFO { public int Size, Width, Height; public short Planes, Bits; public int Compression, ImageSize, Xp, Yp, Used, Important, Colors; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLL { public POINT Pt; public uint Data, Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KBLL { public uint Vk, Scan, Flags, Time; public IntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)] public struct LASTINPUT { public int Size; public uint Time; }
        [StructLayout(LayoutKind.Sequential)] public struct APPBAR { public int Size; public IntPtr Hwnd; public uint Msg, Edge; public RECT Rc; public IntPtr L; }
        [StructLayout(LayoutKind.Sequential)] public struct COPYDATA { public IntPtr Tag; public int Size; public IntPtr Data; }

        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
        public delegate void WinEvent(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

        [DllImport("user32", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src, ref POINT from, int key, ref BLEND b, int flags);
        [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint how);
        [DllImport("gdi32")] public static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, int op);
        [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint use, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("user32", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, uint thread);
        [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32")] public static extern bool GetLastInputInfo(ref LASTINPUT l);
        [DllImport("user32")] public static extern bool AddClipboardFormatListener(IntPtr h);
        [DllImport("user32")] public static extern bool RemoveClipboardFormatListener(IntPtr h);
        [DllImport("user32", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
        [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
        [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, WinEvent p, uint proc, uint thread, uint flags);
        [DllImport("user32")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32")] public static extern bool SystemParametersInfo(uint a, uint b, ref int v, uint w);
        [DllImport("shell32")] public static extern IntPtr SHAppBarMessage(uint m, ref APPBAR d);
        [DllImport("shell32", CharSet = CharSet.Unicode)] public static extern int SetCurrentProcessExplicitAppUserModelID(string id);
        [DllImport("user32")] public static extern IntPtr MonitorFromPoint(POINT p, uint f);
        [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
        [DllImport("user32")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32")] public static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32", SetLastError = true)] public static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, ref COPYDATA l, uint flags, uint ms, out IntPtr r);

        public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
        public static double IdleSeconds() { var l = new LASTINPUT { Size = 8 }; GetLastInputInfo(ref l); return unchecked((uint)Environment.TickCount - l.Time) / 1000.0; }
        public static bool AnimationsOn() { int v = 1; SystemParametersInfo(0x1042, 0, ref v, 0); return v != 0; }
        public static int DpiAt(int x, int y) { uint a = 96, b; try { GetDpiForMonitor(MonitorFromPoint(new POINT { X = x, Y = y }, 2), 0, out a, out b); } catch (Exception) { } return (int)a; }
        public static string ClassOf(IntPtr h) { var s = new StringBuilder(80); GetClassName(h, s, 80); return s.ToString(); }

        /// <summary>Sends a short line to the running pet. False if it is not running or is busy.</summary>
        public static bool Tell(string line)
        {
            var h = FindWindow(null, Title); if (h == IntPtr.Zero) return false;
            var p = Marshal.StringToHGlobalUni(line);
            try { var d = new COPYDATA { Tag = (IntPtr)0x5050, Size = line.Length * 2, Data = p }; IntPtr r; return SendMessageTimeout(h, 0x4A, IntPtr.Zero, ref d, 2, 300, out r) != IntPtr.Zero; }
            finally { Marshal.FreeHGlobal(p); }
        }
        public const string Title = "PerchPixies listener";
    }
}
