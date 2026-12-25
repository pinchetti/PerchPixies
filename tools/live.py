"""Shows a sketch.png the way it looks on the desktop: true pixels, enlarged without smoothing, on light, middle and dark grounds. Usage: live.py out.png enlarge in.png [in2.png ...]"""
import sys
from PIL import Image
o, k, ins = sys.argv[1], int(sys.argv[2]), [Image.open(p).convert("RGBA") for p in sys.argv[3:]]
w, h = max(i.width for i in ins), sum(i.height for i in ins); G = [(246, 246, 248), (120, 140, 165), (28, 30, 38)]
s = Image.new("RGB", (w * len(G), h))
for x, g in enumerate(G):
    y = 0
    for i in ins: b = Image.new("RGBA", i.size, g + (255,)); b.alpha_composite(i); s.paste(b.convert("RGB"), (x * w, y)); y += i.height
s.resize((s.width * k, s.height * k), Image.NEAREST).save(o)
