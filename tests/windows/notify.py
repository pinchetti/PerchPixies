"""REQ-063: Claude Code is never held up. Runs the hook helper with made-up notes and times it. Usage: python notify.py path-to-perch-notify.exe"""
import json, subprocess, sys, time
bad = 0
for name, text in (("ordinary", json.dumps({"hook_event_name": "PostToolUse", "cwd": "C:\\made-up\\demo", "session_id": "test"})), ("large", json.dumps({"hook_event_name": "PostToolUse", "cwd": "C:\\made-up\\demo", "session_id": "test", "x": "y" * 3000000})), ("garbled", "{nope"), ("empty", "")):
    worst = 0
    for _ in range(4):
        t = time.perf_counter(); r = subprocess.run([sys.argv[1]], input=text.encode(), capture_output=True); worst = max(worst, time.perf_counter() - t)
        if r.returncode or r.stdout or r.stderr: bad += 1
    print(f"{'ok   ' if worst < 1 else 'FAIL '} {name}: {worst*1000:.0f} ms at worst"); bad += worst >= 1
sys.exit(bad)
