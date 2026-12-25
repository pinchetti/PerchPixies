"""Joins the approved views, faces and pieces into one page. Usage: python make_sheet.py out.png"""
import glob, os, sys
import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw, ImageFont
W = 1800
page = Image.new("RGB", (W, 100), "white")
font = ImageFont.truetype("segoeui.ttf", 30)


def grid(files, cols, cell):
    o = Image.new("RGB", (cols * cell, -(-len(files) // cols) * cell), "white")
    for i, f in enumerate(files):
        p = Image.open(f).convert("RGBA"); p.thumbnail((cell - 20, cell - 20), Image.LANCZOS)
        o.paste(p, (i % cols * cell + (cell - p.width) // 2, i // cols * cell + (cell - p.height) // 2), p)
    return o


def row(ims, cell, h):
    """Figures side by side, all the same height, standing on one line."""
    o = Image.new("RGB", (W, h), "white"); w = W // len(ims)
    for i, p in enumerate(ims):
        p = p.resize((round(p.width * (h - 20) / p.height), h - 20), Image.LANCZOS); o.paste(p, (i * w + (w - p.width) // 2, 10))
    return o


def figures(name):
    """Each separate figure on a picture, cut out whole, left to right and top to bottom."""
    im = Image.open(name).convert("RGB"); a = np.array(im)
    lab, _ = nd.label(nd.binary_dilation(a.min(2) < 236, iterations=2)); out = []
    for i, box in enumerate(nd.find_objects(lab)):
        if (lab[box] == i + 1).sum() > a.shape[0] * a.shape[1] / 100:
            c = a[box].copy(); c[lab[box] != i + 1] = 255; out.append((box[0].start * 3 // a.shape[0], box[1].start, Image.fromarray(c)))
    return [c for _, _, c in sorted(out, key=lambda q: q[:2])]


v, f, side = figures("views2.png"), figures("faces3.png"), figures("../poses/side.png")
print(len(v), "views", len(f), "faces")
# the side view and the wet and droopy looks are shown as poses, which are the better paintings
views = row([v[0], v[1], side[0], v[3]], 4, 560)
faces = row([f[i] for i in (0, 1, 2, 5, 6, 7)], 6, 260)
pieces = [f"../../characters/johnny/parts/{n}.png" for n in ("head", "body", "arm_near", "arm_far", "leg_near", "leg_far", "tail", "mane_1", "mane_2", "mane_3", "mane_4", "mane_5", "mane_6")]
ims = [("Views", views), ("Faces", faces),
       ("Poses", grid(sorted(p for p in glob.glob("../poses/*.png") if "old-" not in p), 5, 440)), ("Moving pieces", grid(pieces, 7, 257))]
ims = [(t, i.resize((W, i.height * W // i.width), Image.LANCZOS)) for t, i in ims]
page = Image.new("RGB", (W, sum(i.height + 50 for _, i in ims)), "white")
y, d = 0, ImageDraw.Draw(page)
for t, i in ims:
    d.text((30, y + 8), t, fill="#6b4a3a", font=font)
    page.paste(i, (0, y + 50)); y += i.height + 50
page.save(sys.argv[1], quality=90)
