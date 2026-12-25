"""One page with the master first, then each pose. Usage: python contact.py out.png name ..."""
import os, sys
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
n = ["../newt-master"] + sys.argv[2:]; S = 450; o = Image.new("RGB", (S * 4, S * -(-len(n) // 4)), "white")
for i, k in enumerate(n):
    if os.path.exists(k + ".png"): o.paste(Image.open(k + ".png").convert("RGB").resize((S, S)), (i % 4 * S, i // 4 * S))
o.save(sys.argv[1])
