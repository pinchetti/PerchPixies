using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace PerchPixies.Shell
{
    /// <summary>A small picture for copied files: the photo itself if it is one, otherwise the icon Windows uses for that kind of file.</summary>
    static class FileLook
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Info { public IntPtr Icon; public int Index; public uint Attributes; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Kind; }
        [DllImport("shell32", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path, uint attributes, ref Info i, uint size, uint flags);
        [DllImport("user32")] static extern bool DestroyIcon(IntPtr h);
        const long Most = 30000000; const int NotHere = 0x1000 | 0x40000 | 0x400000; // online-only files: opening one would download it

        public static Bitmap For(string[] files, Func<Bitmap, int, Bitmap> shrink)
        {
            string p = files[0]; bool local = !Remote(p), folder = false;
            try
            {
                if (local)
                {
                    int a = (int)File.GetAttributes(p); folder = (a & 0x10) != 0; string x = Path.GetExtension(p).ToLowerInvariant();
                    if (files.Length == 1 && !folder && (a & NotHere) == 0 && (x == ".png" || x == ".jpg" || x == ".jpeg" || x == ".gif" || x == ".bmp") && new FileInfo(p).Length < Most)
                        using (var s = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var b = new Bitmap(s)) return shrink(b, 220);
                }
            }
            catch (Exception) { } // gone, locked or not really a picture: the icon will do
            try
            {
                var i = new Info(); SHGetFileInfo(p, folder ? 0x10u : 0x80u, ref i, (uint)Marshal.SizeOf(typeof(Info)), 0x110); if (i.Icon == IntPtr.Zero) return null; // by kind only, without touching the file
                try { using (var c = Icon.FromHandle(i.Icon)) return c.ToBitmap(); } finally { DestroyIcon(i.Icon); }
            }
            catch (Exception) { return null; }
        }
        static bool Remote(string p) { try { return p.StartsWith("\\\\") || new DriveInfo(Path.GetPathRoot(p)).DriveType == DriveType.Network; } catch (Exception) { return true; } }
    }
}
