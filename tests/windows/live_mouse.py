"""Checks the mouse combination against a running Johnny. Waits for the PC to be idle, uses its own small window,
moves the pointer for about three seconds, and cancels the list, so the clipboard is not changed.
Usage: python live_mouse.py"""
import ctypes, sys, threading, time, tkinter as tk
u = ctypes.windll.user32; u.SetProcessDPIAware()
class LI(ctypes.Structure): _fields_ = [("s", ctypes.c_uint), ("t", ctypes.c_uint)]
def idle():
    l = LI(8, 0); u.GetLastInputInfo(ctypes.byref(l)); return (ctypes.windll.kernel32.GetTickCount() - l.t) / 1000
class PT(ctypes.Structure): _fields_ = [("x", ctypes.c_long), ("y", ctypes.c_long)]
t0 = time.time()
while idle() < 20:
    if time.time() - t0 > 50: sys.exit("PC in use, not tested")
    time.sleep(1)
if not u.FindWindowW(None, "PerchPixies listener"): sys.exit("Johnny is not running")
got = []; r = tk.Tk(); r.title("Mouse check"); r.geometry("500x420+500+150"); r.attributes("-topmost", True)
for ev in ("<ButtonPress-1>", "<ButtonPress-2>", "<ButtonPress-3>", "<ButtonRelease-3>", "<MouseWheel>"): r.bind(ev, lambda e, n=ev: got.append(n))
def lists():
    """visible see-through windows of the pet about the size of the list"""
    n = []; me = ctypes.c_uint(); u.GetWindowThreadProcessId(u.FindWindowW(None, "PerchPixies listener"), ctypes.byref(me)); P = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
    class RC(ctypes.Structure): _fields_ = [(k, ctypes.c_long) for k in "ltrb"]
    def f(h, _):
        o = ctypes.c_uint(); u.GetWindowThreadProcessId(ctypes.c_void_p(h), ctypes.byref(o)); c = RC()
        if o.value == me.value and u.IsWindowVisible(ctypes.c_void_p(h)): u.GetWindowRect(ctypes.c_void_p(h), ctypes.byref(c)); n.append((c.l, c.t, c.r - c.l, c.b - c.t))
        return True
    cb = P(f); u.EnumWindows(cb, 0); return [w for w in n if abs(w[2] - 358 * dpi) < 12 and w[3] != pet_h]
dpi = u.GetDpiForSystem() / 96; pet_h = 0
M = lambda f, d=0: u.mouse_event(f, 0, 0, ctypes.c_uint(d & 0xffffffff), 0); K = lambda k, up=0: u.keybd_event(k, 0, 2 if up else 0, 0)
res = []; ok = lambda c, w: res.append(("ok    " if c else "FAIL  ") + w)
def go():
    old = PT(); u.GetCursorPos(ctypes.byref(old)); time.sleep(.5); u.SetCursorPos(700, 350); time.sleep(.2)
    global pet_h; b = lists(); pet_h = b[0][3] if b else 0   # Johnny's own window can be about as wide as the list
    try:
        M(8); M(16); time.sleep(.2); ok("<ButtonPress-3>" in got and "<ButtonRelease-3>" in got, "REQ-004 an ordinary right-click reaches the window"); got.clear()
        M(0x800, 120); time.sleep(.2); ok("<MouseWheel>" in got, "the wheel reaches the window while the list is closed"); got.clear()
        K(0x11); time.sleep(.05); t = time.perf_counter(); M(8)
        while not lists() and time.perf_counter() - t < 1: time.sleep(.002)
        ms = (time.perf_counter() - t) * 1000; M(16); time.sleep(.2)
        ok(bool(lists()), "REQ-033 Ctrl and right-click opens the list"); ok(ms < 150, f"NFR-001 it was on screen in {ms:.0f} ms"); ok(not got, "REQ-033 the window underneath saw nothing: " + str(got)); got.clear()
        M(0x800, -120); time.sleep(.2); ok(not got, "REQ-035 the wheel turns the list, not the page"); got.clear()
        K(0x1B); K(0x1B, 1); time.sleep(.2); ok(not lists(), "REQ-039 Esc closes the list"); K(0x11, 1); time.sleep(.1)
        K(0x11); M(8); M(16); time.sleep(.25); seen = bool(lists()); got.clear(); u.SetCursorPos(980, 550); time.sleep(.05); M(2); M(4); time.sleep(.2)
        ok(seen and not lists(), "REQ-039 a click outside closes it"); ok("<ButtonPress-1>" in got, "REQ-004 and that click still reaches the window")
    finally:
        K(0x11, 1); M(16); u.SetCursorPos(old.x, old.y); r.after(50, r.destroy)
threading.Thread(target=go).start(); r.mainloop(); print("\n".join(res)); sys.exit(any(x.startswith("FAIL") for x in res))
