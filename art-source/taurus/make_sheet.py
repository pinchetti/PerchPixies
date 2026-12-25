"""Draws Taurus's character sheet. Nothing is painted or generated: every picture comes from the drawing code. Usage: python make_sheet.py"""
import os, subprocess, sys, tempfile
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); from poses import *
os.chdir(os.path.join(H, "..", "..")); T = tempfile.mkdtemp(); font = ImageFont.truetype("segoeui.ttf", 30); small = ImageFont.truetype("segoeui.ttf", 21); INK = "#2b1a11"
def draw(poses, scale):
    f = os.path.join(T, "p.png"); env = dict(os.environ, DRAWN="taurus"); subprocess.check_call([r"build\sketch.exe", f, str(len(poses)), str(scale)] + poses, stdout=subprocess.DEVNULL, env=env); im = Image.open(f).convert("RGB"); w = im.width // len(poses); return [im.crop((i * w, 0, i * w + w, im.height)) for i in range(len(poses))]
W = 2000; rows = []
def head(t): im = Image.new("RGB", (W, 64), "white"); ImageDraw.Draw(im).text((34, 14), t, font=font, fill=INK); rows.append(im)
def row(cells, labels=None):
    w = W // len(cells); h = cells[0].height + (34 if labels else 0); im = Image.new("RGB", (W, h), "white"); d = ImageDraw.Draw(im)
    for i, c in enumerate(cells):
        im.paste(c, (i * w + (w - c.width) // 2, 0))
        if labels: d.text((i * w + w / 2, c.height + 14), labels[i], font=small, fill=INK, anchor="mm")
    rows.append(im)
def fit(ims, w): return [i.crop(((i.width - w) // 2, 0, (i.width + w) // 2, i.height)) if i.width > w else i for i in ims]
def size(w, t): os.environ.update(WIDE=str(w), TALL=str(t))
REST = "At ease"; size(200, 200)
head("Views"); row(draw([POSES[REST] + " headYaw=2 bend=12", POSES[REST], "axe=0 headYaw=80", "axe=0 headYaw=172"], 2.5), ["Front", "At ease", "Side", "Back, axe slung"])
head("Faces"); s = 5.6; size(200, 200)
for three in (FACES[:3], FACES[3:]): row([i.crop((int(58 * s), int(26 * s), int(168 * s), int(106 * s))) for i in draw([POSES[f] for f in three], s)], three)
names = [n for n in POSES if n not in FACES + STRETCH]; head("Poses"); size(226, 215)
for i in range(0, len(names), 4): row(fit(draw([POSES[n] for n in names[i:i + 4]], 2.2), 500), names[i:i + 4])
def film(clip, times, scale): # the real movement, springs and all
    fps = 12; w, h = (int(-(-round(x * scale, 6) // 1)) for x in CANVAS); raw = subprocess.run([r"build\reel.exe", "taurus", str(scale), str(fps)] + f"{clip}:{max(times) + .5}".split(), stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, check=True).stdout; n = w * h * 4
    return [Image.frombytes("RGB", (w, h), raw[int(t * fps) * n:int(t * fps) * n + n], "raw", "BGRX") for t in times]
CANVAS = (400, 344)
head("Claude needs you: he runs back, paws the ground, and charges the screen"); row(fit(film("needs_you", (.5, 1.3, 2.9, 4.7), 1.25), 500), ["Turns", "Runs back", "Paws the ground", "Charges"]); row(fit(film("needs_you", (5.33, 5.6, 6.5, 8.5), 1.25), 500), ["Hits the glass", "Rebounds", "Shakes his head", "Thumps the axe until you look"])
head("Waiting for Claude or Hermes: the throne rises and he sits"); row(fit(film("rest:1 waiting", (1.4, 1.8, 2.3, 4), 1.25), 500))
head("Coming and going: the gate of the labyrinth"); row(fit(film("appear", (.6, 1.4, 2.1, 2.8, 4.2), 1), 400))
head("The hourly stretch: neck, back and arms"); size(200, 215); row(fit(draw([POSES[n] for n in STRETCH], 1.63), 333), STRETCH)
head("Actual size on your screen"); size(200, 215); row(draw([POSES[n] for n in (REST, "All done", "Waits on the throne", "Focus: whets the axe", "On guard")], 1.375))
im = Image.new("RGB", (W, sum(r.height for r in rows) + 30), "white"); y = 0
for r in rows: im.paste(r, (0, y)); y += r.height
im.save(os.path.join(H, "taurus-character-sheet.jpg"), quality=92); print(im.size)
