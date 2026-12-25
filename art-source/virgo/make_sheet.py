"""Draws Virgo's character sheet. Nothing is painted or generated: every picture comes from the drawing code. Usage: python make_sheet.py"""
import os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); from poses import *
os.chdir(os.path.join(H, "..", "..")); T = tempfile.mkdtemp(); font = ImageFont.truetype("segoeui.ttf", 30); small = ImageFont.truetype("segoeui.ttf", 21); INK = "#5a3a30"
def draw(poses, scale):
    f = os.path.join(T, "p.png"); subprocess.check_call([r"build\sketch.exe", f, str(len(poses)), str(scale)] + poses, stdout=subprocess.DEVNULL); im = Image.open(f).convert("RGB"); w = im.width // len(poses); return [im.crop((i * w, 0, i * w + w, im.height)) for i in range(len(poses))]
W = 2000; rows = []
def head(t): im = Image.new("RGB", (W, 64), "white"); ImageDraw.Draw(im).text((34, 14), t, font=font, fill=INK); rows.append(im)
def row(cells, labels=None):
    w = W // len(cells); h = cells[0].height + (34 if labels else 0); im = Image.new("RGB", (W, h), "white"); d = ImageDraw.Draw(im)
    for i, c in enumerate(cells):
        im.paste(c, (i * w + (w - c.width) // 2, 0))
        if labels: d.text((i * w + w / 2, c.height + 14), labels[i], font=small, fill=INK, anchor="mm")
    rows.append(im)
def fit(ims, w): return [i.crop(((i.width - w) // 2, 0, (i.width + w) // 2, i.height)) if i.width > w else i for i in ims]
head("Views"); row(fit(draw(["headYaw=0", "", "headYaw=58", "headYaw=180"], 2.44), 500), ["Front", "At ease", "Side", "Back"])
head("Faces"); s = 4.7; row([i.crop((int(74 * s), int(14 * s), int(74 * s) + 330, int(14 * s) + 345)) for i in draw([POSES[f] for f in FACES], s)], [f.capitalize() for f in FACES])
names = [n for n in POSES if n not in FACES + STRETCH]; head("Poses")
for i in range(0, len(names), 5): row(fit(draw([POSES[n] for n in names[i:i + 5]], 1.95), 400), names[i:i + 5])
head("The hourly stretch: neck, back and arms"); row(fit(draw([POSES[n] for n in STRETCH], 1.63), 333), STRETCH)
head("From standing to sitting: every step in between is drawn, not swapped"); row(fit(draw([mix(POSES["at ease"], POSES["Sits in the moon"], t) for t in (0, .2, .4, .6, .8, 1)], 1.63), 333))
head("Actual size on your screen"); row(draw([POSES[n] for n in ("at ease", "All done", "Sits in the moon", "Checks the list", "Arms, right up")], 1.1))
im = Image.new("RGB", (W, sum(r.height for r in rows) + 30), "white"); y = 0
for r in rows: im.paste(r, (0, y)); y += r.height
im.save(os.path.join(H, "virgo-character-sheet.jpg"), quality=92); print(im.size)
