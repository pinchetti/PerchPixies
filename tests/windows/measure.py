"""Measures a running pet. Usage: python measure.py minutes [process number]  (NFR-002 needs 10)"""
import ctypes, os, subprocess, sys, time
from ctypes import wintypes as w
import win32gui, win32process
k = ctypes.windll.kernel32; pid = int(sys.argv[2]) if len(sys.argv) > 2 else win32process.GetWindowThreadProcessId(win32gui.FindWindow(None, "PerchPixies listener"))[1]; h = k.OpenProcess(0x410, 0, pid)
def cpu():
    a = [w.FILETIME() for _ in range(4)]; k.GetProcessTimes(h, *[ctypes.byref(x) for x in a]); return sum((x.dwHighDateTime << 32) + x.dwLowDateTime for x in a[2:]) / 1e7
def mem():
    class P(ctypes.Structure): _fields_ = [("cb", w.DWORD), ("pf", w.DWORD)] + [(n, ctypes.c_size_t) for n in "abcdefghi"]
    m = P(); m.cb = ctypes.sizeof(m); ctypes.windll.psapi.GetProcessMemoryInfo(w.HANDLE(h), ctypes.byref(m), m.cb); return m.b / 1e6
def net():
    out = subprocess.run(["netstat", "-ano"], capture_output=True, text=True).stdout; return sum(1 for l in out.splitlines() if l.split()[-1:] == [str(pid)])
n = float(sys.argv[1]); c0, t0, peak, conns = cpu(), time.time(), 0, 0
while time.time() - t0 < n * 60: time.sleep(5); peak = max(peak, mem()); conns += net()
print(f"{n:g} minutes: {(cpu()-c0)/(time.time()-t0)/os.cpu_count()*100:.2f}% of the processor ({(cpu()-c0)/(time.time()-t0)*100:.1f}% of one core), peak memory {peak:.0f} MB, network connections seen {conns}")
