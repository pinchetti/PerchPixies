"""Lifts the whole mane off newt-master.png, which lines up exactly with the head from sheet/bald.png, and splits it into six overlapping sheets. Usage: python cut_mane.py"""
import json, os
import numpy as np
import scipy.ndimage as nd
from PIL import Image
import cut_parts as cp

HERE = cp.HERE
K = cp.HEAD * 2                                                         # newt-master.png is half the size of bald.png


def mane_mask(S):
    """Finds the mane by its violet to raspberry colours, with its own brown outline but none of the face."""
    hsv = np.array(Image.fromarray(S.astype("uint8")).convert("HSV")).astype(int)
    hue, sat = hsv[..., 0], hsv[..., 1]
    a = cp.matte(S)
    violet = (hue > 150) & (sat > 14) & (a > .3) & ~((hue > 246) & (hsv[..., 2] > 235) & (sat > 60))
    violet = nd.binary_closing(violet, iterations=7)
    violet = nd.binary_opening(violet, iterations=3)
    lab, _ = nd.label(violet); mane = lab == np.bincount(lab[lab > 0]).argmax()
    skin = nd.binary_opening((hue < 38) & (sat > 35) & (hsv[..., 2] > 170) & ~mane, iterations=3)
    mane = nd.binary_fill_holes(mane | (nd.binary_dilation(mane, iterations=6) & ~nd.binary_dilation(skin, iterations=2) & (a > .3)))
    return mane, a


def main():
    S = np.array(Image.open(os.path.join(HERE, "newt-master.png")).convert("RGB")).astype(float)
    mane, a = mane_mask(S)
    ma = nd.gaussian_filter(nd.binary_erosion(mane, iterations=1).astype(float), .8) * np.clip(a * 1.2, 0, 1)
    near, k = (520.5, 414.5), K
    off = -np.array(cp.HBOX[:2]) * cp.HEAD                                  # head grid = picture * k + off
    NEAR = np.array(near) * k + off

    yy, xx = np.mgrid[0:S.shape[0], 0:S.shape[1]].astype(float)
    ang = np.degrees(np.arctan2(yy - near[1], -(xx - near[0])))             # 0 is straight back, -90 is up, 90 is down
    CUTS = [-180, -42, -20, 0, 18, 36, 180]
    OVER = 26
    out = []
    ORDER = [5, 4, 3, 2, 1, 0]                                              # the top sheet lies over the ones below it
    for i in range(6):
        lo, hi = CUTS[i], CUTS[i + 1]
        m = ma * np.clip((ang - lo) / 1.5 + .5, 0, 1) * np.clip((hi + OVER - ang) / 1.5 + .5, 0, 1) if i < 5 else ma * np.clip((ang - lo) / 1.5 + .5, 0, 1)
        ys, xs = np.nonzero(m > .02); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        name = f"mane_{i+1}"
        cp.shrink(S[y0:y1, x0:x1], m[y0:y1, x0:x1], k * cp.UNIT).save(os.path.join(cp.OUT, name + ".png"))
        mid = np.radians([-62, -30, -10, 9, 27, 52][i]); r = 20.0
        root = NEAR + np.array([-np.cos(mid) * r, np.sin(mid) * r])          # where this sheet grows from the skull
        pivot = (root - (np.array([x0, y0]) * k + off))
        out.append(dict(name=name, root=[round(v, 2) for v in root], pivot=[round(v, 2) for v in pivot]))
        print(name, "size", round((x1 - x0) * k, 1), round((y1 - y0) * k, 1), out[-1])
    json.dump(out, open(os.path.join(HERE, "mane.json"), "w"), indent=1)
    Image.fromarray(np.dstack([S, ma * 255]).astype("uint8")).save(os.path.join(HERE, "sheet", "mane-cut.png"))


if __name__ == "__main__":
    main()
