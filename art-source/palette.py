"""Picks the fixed colours from the approved pixel target plus Johnny's pieces, and water. Prints JSON."""
import glob, json, os
import numpy as np
from PIL import Image
H = os.path.dirname(os.path.abspath(__file__))
t = np.array(Image.open(os.path.join(H, "johnny-pixel-144.png")).convert("RGBA")).reshape(-1, 4)
cols = {tuple(c[:3]) for c in t if c[3] > 200}
cols |= {(236, 246, 252), (176, 220, 244), (112, 182, 230), (70, 132, 196), (120, 170, 110), (255, 255, 255), (150, 60, 70), (214, 120, 124), (20, 16, 18)}
cols |= {(250, 200, 170), (240, 172, 144)}                 # the blush on his cheeks
# greys in the target read as dust in the mane; give those places to the mane and belly instead
cols -= {(203, 194, 186), (176, 168, 154), (159, 129, 160)}
cols |= {(249, 236, 214), (222, 200, 238), (186, 162, 218), (156, 126, 196),
         (92, 130, 56), (146, 184, 92), (62, 92, 44), (214, 200, 176)}  # the fern and stone of the fountain
print(len(cols)); print(json.dumps(sorted("#%02x%02x%02x" % tuple(int(v) for v in c) for c in cols)))
