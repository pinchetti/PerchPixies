using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

/// Tells the pet what Claude Code is doing. Reads the hook's note, passes on only the event, folder and session,
/// and always ends quietly within a second, whether or not the pet is running (REQ-063).
static class Notify
{
    [StructLayout(LayoutKind.Sequential)] struct COPYDATA { public IntPtr Tag; public int Size; public IntPtr Data; }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, ref COPYDATA l, uint flags, uint ms, out IntPtr r);

    static int Main()
    {
        var h = FindWindow(null, "PerchPixies listener"); if (h == IntPtr.Zero) return 0;
        var t = new Thread(() => { try { Send(h); } catch (Exception) { } }) { IsBackground = true }; t.Start(); t.Join(700); return 0;
    }
    static void Send(IntPtr h)
    {
        var j = new JavaScriptSerializer { MaxJsonLength = 1 << 28 }.Deserialize<Dictionary<string, object>>(new StreamReader(Console.OpenStandardInput(), Encoding.UTF8).ReadToEnd());
        Func<string, string> get = k => { object o; return j.TryGetValue(k, out o) && o is string ? ((string)o).Replace("|", " ") : ""; };
        string ev = get("hook_event_name"), kind = get("notification_type"); if (ev == "Notification" && kind != "" && kind != "permission_prompt" && kind != "elicitation_dialog" && kind != "agent_needs_input") return;
        if (get("agent_id") != "" && ev == "PostToolUse") return; // a helper working does not mean the question was answered
        string line = ev + "|" + get("cwd") + "|" + get("session_id"); var p = Marshal.StringToHGlobalUni(line);
        var d = new COPYDATA { Tag = (IntPtr)0x5050, Size = line.Length * 2, Data = p }; IntPtr r; SendMessageTimeout(h, 0x4A, IntPtr.Zero, ref d, 2, 300, out r);
    }
}
