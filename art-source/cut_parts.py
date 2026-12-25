"""Cuts Johnny's moving pieces: the head from sheet/bald.png (newt-master.png without its mane), the body from
sheet/body2.png, the limbs and tail from sheet/parts.png. Usage: python cut_parts.py
Each piece is saved at 3 picture pixels per art pixel in characters/johnny/parts/."""
import os
import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "characters", "johnny", "parts")
UNIT = 3
BODY = 0.093                       # art pixels per sheet pixel, for the limbs
HEAD = 0.0813                      # the same for bald.png; newt-master.png is half that size, so twice this
HBOX = (760, 480, 1620, 1190)      # the head in bald.png


def matte(rgb):
    """Alpha for a painting on white: only white reachable from the outside is clear."""
    near_white = rgb.min(2) > 236
    lab, _ = nd.label(near_white)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    solid = nd.binary_erosion(~np.isin(lab, list(edge)), iterations=1)
    return nd.gaussian_filter(solid.astype(float), 0.7)


def shrink(rgb, a, k):
    """Resize with premultiplied colour so white never bleeds into the edge."""
    h, w = a.shape
    size = (max(1, round(w * k)), max(1, round(h * k)))
    ch = [Image.fromarray((rgb[..., c] * a).astype("f")).resize(size, Image.BOX if k < .2 else Image.LANCZOS) for c in range(3)]
    al = np.clip(np.array(Image.fromarray(a.astype("f")).resize(size, Image.LANCZOS)), 0, 1)
    out = np.stack([np.clip(np.array(c) / np.maximum(al, 1e-3), 0, 255) for c in ch] + [al * 255], 2)
    return Image.fromarray(out.astype("uint8"), "RGBA")


def load(name):
    return np.array(Image.open(os.path.join(HERE, "sheet", name)).convert("RGB")).astype(float)


def main():
    os.makedirs(OUT, exist_ok=True)
    # name: sheet, box in the sheet, scale
    pieces = {
        "head": ("bald.png", HBOX, HEAD), "body": ("body2.png", (245, 155, 780, 880), 0.1),
        "arm_near": ("parts.png", (166, 672, 434, 1293), BODY), "arm_far": ("parts.png", (945, 691, 1240, 1289), BODY),
        "leg_near": ("parts.png", (400, 1275, 660, 1710), BODY), "leg_far": ("parts.png", (755, 1265, 1031, 1677), BODY),
        "tail": ("parts.png", (1028, 1335, 1467, 1653), BODY),
    }
    sheets = {n: load(n) for n in {v[0] for v in pieces.values()}}
    alphas = {n: matte(v) for n, v in sheets.items()}
    for name, (sheet, (l, t, r, b), k) in pieces.items():
        rgb, a = sheets[sheet][t:b, l:r].copy(), alphas[sheet][t:b, l:r].copy()
        if name == "head":                                # cut along the jaw; the neck belongs to the body
            m = Image.new("L", (a.shape[1], a.shape[0]), 0)
            ImageDraw.Draw(m).polygon([(x - l, y - t) for x, y in JAW], fill=255)
            a *= nd.gaussian_filter(np.array(m) / 255.0, 1.2)
        lb, _ = nd.label(a > 0.05)
        a[lb != np.bincount(lb[lb > 0]).argmax()] = 0     # drop slivers of neighbours
        if name == "head":
            rgb = eyes(rgb, a, l, t, k)
        im = shrink(rgb, a, k * UNIT)
        im.save(os.path.join(OUT, name + ".png"))
        print(name, "size", round(im.width / UNIT, 1), round(im.height / UNIT, 1))


JAW = [(740, 470), (740, 1000), (850, 1068), (905, 1100), (980, 1116), (1060, 1122), (1150, 1118), (1230, 1108), (1300, 1101),
       (1420, 1085), (1520, 1055), (1640, 1000), (1640, 470)]


def eyes(rgb, a, l, t, k):
    """Lifts the pupils out, leaves blank eyes, and saves each eye's opening as a mask."""
    yy, xx = np.mgrid[t:t + a.shape[0], l:l + a.shape[1]].astype(float)
    for name, cx, cy, rx, ry, tilt, box in (("near", 1041, 829, 87, 90, 0, (922, 705, 1178, 945)),
                                            ("far", 1441, 772, 38, 74, 0.12, (1392, 672, 1506, 866))):
        dx, dy = xx - cx, yy - cy
        u, v = dx * np.cos(tilt) - dy * np.sin(tilt), dx * np.sin(tilt) + dy * np.cos(tilt)
        d = (u / rx) ** 2 + (v / ry) ** 2
        inside = (xx > box[0]) & (xx < box[2]) & (yy > box[1]) & (yy < box[3])
        light = (rgb[..., 2] > 178) & (rgb.min(2) > 170) & inside
        lab, _ = nd.label(light | (nd.binary_dilation(d <= .97, iterations=3) & inside))
        opening = nd.binary_fill_holes(nd.binary_closing(lab == lab[int(cy - t), int(cx - l)], iterations=5))
        opening = nd.binary_opening(opening, iterations=7) & inside
        pupil = (d <= 1) & opening
        shrink_crop(rgb, nd.gaussian_filter(pupil.astype(float), 1.2), k, "pupil_" + name)
        white = np.median(rgb[opening & (d > 1.2)], axis=0)
        shade = np.clip((yy - box[1]) / 90, 0, 1)[..., None] * 0.10 + 0.90      # a soft shadow under the lid
        blank = white * shade
        m = nd.gaussian_filter(opening.astype(float), 1.2)
        shrink_crop(np.broadcast_to(blank, rgb.shape).copy(), m, k, "eye_" + name)
        rgb = np.where(nd.binary_dilation(opening, iterations=1)[..., None], blank, rgb)
        ys, xs = np.nonzero(opening)
        print("  eye", name, "opening", xs.min() + l, xs.max() + l, ys.min() + t, ys.max() + t, "white", white.round())
    return rgb


def shrink_crop(rgb, a, k, name):
    """Saved on the head's own grid, so each lines up with the head without extra numbers."""
    shrink(rgb, a, k * UNIT).save(os.path.join(OUT, name + ".png"))


if __name__ == "__main__":
    main()
