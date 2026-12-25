"""Writes characters/johnny/character.json: Johnny's pieces, poses, colours and movements. Usage: python make_character.py"""
import json, os, subprocess, sys
H = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(H, "..", "characters", "johnny")
pal = json.loads(subprocess.check_output([sys.executable, os.path.join(H, "palette.py")], text=True).splitlines()[1])

def part(name, parent, at, pivot, z, **k):
    return dict(name=name, parent=parent, at=at, pivot=pivot, z=z, image=k.pop("image", f"parts/{name}.png"), **k)

B = 0.0813                                              # art pixels per pixel of bald.png
def spot(x, y): return [round((x - 1105) * B, 2), round((y - 1935) * B, 2)]   # a point in bald.png, seen from between his feet
NECK = (1080, 1060); HP = [(NECK[0] - 760) * B, (NECK[1] - 480) * B]
def face(x, y): return [round((x - NECK[0]) * B, 2), round((y - NECK[1]) * B, 2)]
BASE = [0, -14]
def on_body(x, y): p = spot(x, y); return [round(p[0] - BASE[0], 2), round(p[1] - BASE[1], 2)]
FP, FS = [29.2, 77.6], [-5.8, -56.5]
def eye(name, center, half, tx, ty, z):
    return dict(name="eye_" + name, kind="eye", parent="head", at=[0, 0], pivot=HP, z=z, mask=f"parts/eye_{name}.png", pupil=f"parts/pupil_{name}.png", center=center, travel=half, tx=tx, ty=ty)

# The mane: six overlapping sheets cut from the approved painting, already lined up with the head
mane = []
for i, m in enumerate(json.load(open(os.path.join(H, "mane.json")))):
    mane.append(part(m["name"], "head", [m["root"][0] - HP[0], m["root"][1] - HP[1]], m["pivot"], 7 if i == 0 else 7 - i * .1,
                     lift=[5, 8, 11, 13, 14, 12][i], lag=[.35, .55, .7, .85, .95, 1.05][i], amp=[2.0, 2.4, 2.8, 3.0, 3.0, 2.6][i],
                     len=[44, 46, 46, 46, 44, 38][i], dir=[205, 190, 178, 166, 152, 128][i], phase=i * .75, waves=.85))

parts = [
    part("body", "root", BASE, [26.5, 71.5], 0),
    part("tail", "body", on_body(860, 1700), [38, 11], -10, amp=1.2, len=36, dir=170, waves=.5, phase=2),
    part("leg_far", "root", spot(1335, 1612), [10.7, 11], -2),
    part("leg_near", "root", spot(930, 1590), [13, 12], 1),
    part("arm_far", "body", on_body(1262, 1195), [4, 4], -3, sy=.78, sx=.9, rot=-6),
    part("head", "body", on_body(*NECK), HP, 5),
    eye("near", face(1050, 825), 8.6, 2.4, 1.9, 6),
    eye("far", face(1443, 768), 7.2, 1.2, 1.4, 6),
    *mane,
    part("arm_near", "body", on_body(925, 1185), [20.5, 4], 8, sy=.78, sx=.9, rot=4),
]
clips = {"rest": {"length": 6}}
if os.path.exists(os.path.join(H, "clips.py")):
    sys.path.insert(0, H); import clips as C; clips = C.clips
poses = {}
pf = os.path.join(H, "poses.json")
if os.path.exists(pf): poses = json.load(open(pf))
json.dump(dict(name="Johnny", unit=3, canvas=[300, 214], ground=[140, 206], height=144, outline="#4a2a30", lid="#fac8aa", lidPainted="#f2b27a",
               palette=pal, mouth=spot(1500, 1010), crown=-118, handFar=[15, 44.7], handNear=[-11.8, 47],
               fountain=dict(name="fountain", image="parts/fountain.png", at=[70, 0], pivot=FP, center=FS), parts=parts, poses=poses, clips=clips), open(os.path.join(OUT, "character.json"), "w"), indent=1)
