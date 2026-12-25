using System;
using System.Collections.Generic;
using System.Linq;

namespace PerchPixies.Core
{
    public enum ClaudeState { NeedsYou, Done, CarriesOn }

    public sealed class ClaudeEvent
    {
        public ClaudeState State; public string Project, Session;
        /// <summary>The session is busy: what comes next is its own work, not an answer.</summary>
        public bool Working;
        /// <summary>Hermes says this after every turn, right behind its "finished". It ends the work and takes nothing back.</summary>
        public bool TurnOver;
        /// <summary>Reads "event|folder|session", from Claude Code or, in small letters, from Hermes. Only the folder's own name is kept (REQ-062).</summary>
        public static ClaudeEvent Read(string line)
        {
            var p = (line ?? "").Split('|'); if (p.Length != 3) return null;
            ClaudeState s;
            switch (p[0])
            {
                case "Notification": case "PermissionRequest": case "PreToolUse": s = ClaudeState.NeedsYou; break;
                case "pre_approval_request": s = ClaudeState.NeedsYou; break;
                case "Stop": case "post_llm_call": s = ClaudeState.Done; break;
                case "UserPromptSubmit": case "PostToolUse": case "SessionEnd": case "pre_llm_call": case "post_tool_call": case "on_session_end": case "post_approval_response": s = ClaudeState.CarriesOn; break;
                default: return null;
            }
            return new ClaudeEvent { State = s, TurnOver = p[0] == "on_session_end", Working = s == ClaudeState.CarriesOn && p[0] != "SessionEnd" && p[0] != "on_session_end" && p[0] != "post_approval_response" /* Hermes sends its approvals without a session number */, Project = p[1].TrimEnd('\\', '/').Split('\\', '/').Last(), Session = p[2] };
        }
    }

    public sealed class ClaudeWatch
    {
        readonly Dictionary<string, ClaudeEvent> open = new Dictionary<string, ClaudeEvent>();
        public bool NeedsYou { get { return open.Values.Any(e => e.State == ClaudeState.NeedsYou); } }
        readonly Dictionary<string, double> working = new Dictionary<string, double>(); const double Forgotten = 1800;
        /// <summary>Whether anyone is still working. A session not heard from for half an hour was closed without saying so.</summary>
        public bool Busy(double now) { return working.Values.Any(t => now - t < Forgotten); }
        public void Take(ClaudeEvent e, double now = 0) { ClaudeEvent was; if (e.Working) working[e.Session] = now; else working.Remove(e.Session); if (e.TurnOver && open.TryGetValue(e.Session, out was) && was.State == ClaudeState.Done) return; if (e.State == ClaudeState.CarriesOn) open.Remove(e.Session); else open[e.Session] = e; }
        public void Seen() { open.Clear(); }
        public string Say()
        {
            var ask = open.Values.Where(e => e.State == ClaudeState.NeedsYou).Select(e => e.Project).Distinct().ToList();
            var done = open.Values.Where(e => e.State == ClaudeState.Done).Select(e => e.Project).Distinct().ToList();
            if (ask.Count > 0) return string.Join(" and ", ask) + (ask.Count == 1 ? " needs you" : " need you");
            return done.Count == 0 ? "" : string.Join(" and ", done) + (done.Count == 1 ? " is done" : " are done");
        }
    }
}
