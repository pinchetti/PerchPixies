"""Cuts the fountain. Usage: python cut_props.py"""
import os
import numpy as np
from PIL import Image
import cut_parts as cp
rgb = np.array(Image.open(os.path.join(cp.HERE, "sheet", "fountain.png")).convert("RGB")).astype(float)
a = cp.matte(rgb); ys, xs = np.nonzero(a > .02); K = 0.092
l, r, t, b = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
cp.shrink(rgb[t:b, l:r], a[t:b, l:r], K * cp.UNIT).save(os.path.join(cp.OUT, "fountain.png"))
print("pivot", (518 - l) * K, (944 - t) * K, "spout from pivot", (455 - 518) * K, (330 - 944) * K)
