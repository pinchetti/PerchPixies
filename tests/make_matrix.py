"""Writes traceability.md from the Covers tags in the tests plus the checks listed here. Usage: python make_matrix.py"""
import os, re, subprocess
H = os.path.dirname(os.path.abspath(__file__)); spec = open(os.path.join(H, "..", "docs", "spec.md"), encoding="utf-8").read()
rows = [l.split("|") for l in subprocess.check_output([os.path.join(H, "..", "build", "tests.exe"), "--matrix"], text=True).split()]
tests = {}
for i, c, n in rows: tests.setdefault(i, []).append(f"{c}.{n}")
W, L, P, N = "windows/WindowsTests.cs", "windows/live_mouse.py", "windows/measure.py", "windows/notify.py"
extra = {"REQ-001": "manual M1", "REQ-001.1": W + ", manual M13", "REQ-030.1": W + ", manual M14", "REQ-030.2": W + ", manual M14", "REQ-004": L, "REQ-005": "manual M2", "REQ-006": "manual M3", "REQ-006.1": "manual M3", "REQ-006.3": "manual M3", "REQ-022": "manual M4", "REQ-028": W, "REQ-028.1": "manual M12", "REQ-028.2": W, "REQ-029": W, "REQ-028.3": W, "REQ-029.1": W, "REQ-029.2": "`art-source/taurus/taurus-character-sheet.jpg`, by eye", "REQ-064": W + ", manual M15", "REQ-072.1": W, "REQ-030": W, "REQ-031": W, "REQ-033": L, "REQ-034": "manual M5", "REQ-035": L, "REQ-037": W + ", manual M5", "REQ-038": "by design: no code sends a paste; manual M5",
 "REQ-039": L, "REQ-040": W, "REQ-041": W, "REQ-043": "manual M5", "REQ-051.2": "manual M4", "REQ-052": "manual M4", "REQ-055": "manual M4", "REQ-063": N, "REQ-079": "manual M7", "REQ-081": "manual M6", "REQ-091": "manual M16", "REQ-094": "manual M16", "REQ-095": "manual M17", "REQ-097": "manual M17", "REQ-100": "manual M18", "REQ-102": W + ", manual M18", "REQ-104": "manual M18", "REQ-105": W, "REQ-028.4": W, "NFR-001": W + ", " + L, "NFR-002": P, "NFR-003": P, "NFR-004": P + ", " + W, "NFR-005": "manual M8", "NFR-006": "manual M6"}
out = ["# Traceability matrix", "", "Made by `python tests/make_matrix.py`. Rule tests run with `test.cmd`; files under `windows/` say how to run them; manual checks are in `manual-checks.md`.", "", "| Req ID | Requirement (short) | Rule tests | Other checks |", "|---|---|---|---|"]
missing = []
for m in re.finditer(r"^\| (REQ-[\d.]+) \| 1 \| (.+?) \|$|^\| (NFR-\d+) \| (.+?) \|$", spec, re.M):
    i, t = (m[1], m[2]) if m[1] else (m[3], m[4]); a = tests.get(i, []); b = extra.get(i, "")
    if not a and not b: missing.append(i)
    out.append(f"| {i} | {t[:70]}{'…' if len(t) > 70 else ''} | {'<br>'.join(a) or '-'} | {b or '-'} |")
open(os.path.join(H, "traceability.md"), "w", encoding="utf-8").write("\n".join(out) + "\n"); print("not covered:", missing or "none")
