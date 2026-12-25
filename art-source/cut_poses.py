"""Cuts each painted pose into a mane that flows, a tail that sways, an arm that waves, and the rest.
Writes characters/johnny/poses/*.png and poses.json. Usage: python cut_poses.py"""
import json, os
import numpy as np
import scipy.ndimage as nd
from PIL import Image, ImageDraw
import cut_parts as cp, cut_mane as cm

HERE = cp.HERE
OUT = os.path.join(HERE, "..", "characters", "johnny", "poses")
K, U = cm.K, cp.UNIT
GROUND = (552, 967)                                       # between his feet in newt-master.png
TAIL = [(120, 640), (330, 640), (398, 745), (398, 960), (120, 960)]
STANDING = ["curious", "petted", "work", "focus_done", "stretch", "drink", "needs_you", "all_done", "yawn", "side", "shake", "droopy",
            "look_up", "look_upish", "look_down", "sit", "sit_blink"]
LOW = {"work": 552, "sit": 552, "sit_blink": 552, "pushup_up": 520, "pushup_down": 520, "pushup_flop": 520}     # poses on the ground: the middle, across
ARMS = {"needs_you": ([(774, 444), (781, 465), (778, 490), (762, 510), (722, 522), (720, 540), (706, 562), (664, 573), (640, 640), (700, 660), (1010, 400), (1010, 200), (760, 200)], (690, 580))}


def polygon(shape, pts):
    m = Image.new("L", shape[::-1], 0); ImageDraw.Draw(m).polygon(pts, fill=255); return np.array(m) > 0


def spread(S, m, room, n):
    """Lets a piece run on under its neighbours, so no gap opens when it moves."""
    grown = nd.binary_dilation(m, iterations=n) & (room | m)
    i = nd.distance_transform_edt(~nd.binary_erosion(m, iterations=3), return_distances=False, return_indices=True)
    return np.where((grown & ~nd.binary_erosion(m, iterations=1))[..., None] & ~m[..., None], S[i[0], i[1]], S), grown


def save(name, S, a, foot):
    ys, xs = np.nonzero(a > .02); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    cp.shrink(S[y0:y1, x0:x1], a[y0:y1, x0:x1], K * U).save(os.path.join(OUT, name + ".png"))
    def part(piece, z, joint, **k):
        return dict(name=piece, parent=None if piece == "pose" else "pose", image=f"poses/{name}.png", z=z,
                    at=[0, 0] if piece == "pose" else [round((joint[0] - foot[0]) * K, 2), round((joint[1] - foot[1]) * K, 2)],
                    pivot=[round((joint[0] - x0) * K, 2), round((joint[1] - y0) * K, 2)], **k)
    return part


def cut(name):
    S = np.array(Image.open(os.path.join(HERE, "poses", name + ".png")).convert("RGB")).astype(float)
    mane, a = cm.mane_mask(S)
    if name != "work":
        paper, n = nd.label(nd.binary_opening((S.min(2) > 240) & (a > .5), iterations=2))  # bare paper between an arm and the body
        for i in range(1, n + 1):
            if (paper == i).sum() > 150 and S[paper == i].mean(0)[2] > 248: a[nd.binary_dilation(paper == i, iterations=3) & (S.min(2) > 225)] = 0
        S[560:] = np.minimum(S[560:], (252, 238, 217))                                      # his belly is cream, never white
    lab, _ = nd.label(a > .1); a = a * (lab == np.bincount(lab[lab > 0]).argmax())       # loose painted drops go; the painter makes its own
    solid = a > .5; mane &= solid; rest = solid & ~mane; ys, xs = np.nonzero(solid)
    foot = (LOW[name], ys.max()) if name in LOW else ((xs.min() + xs.max()) / 2, ys.max()) if name in ("asleep", "turn") else GROUND
    parts = []
    if name in STANDING:
        t = polygon(solid.shape, TAIL) & rest; lb, _ = nd.label(t); t = lb == np.bincount(lb[lb > 0]).argmax()
        if t.sum() > 4000:
            C, g = spread(S, t, rest, 22); al = np.where(t, a, 1.0) * nd.gaussian_filter(g.astype(float), .8)
            parts.append(save(name + "_tail", C, al, foot)("tail", -1, (398, 880), amp=2.2, len=44, dir=185, waves=.35, phase=1)); rest &= ~t
    if name in ARMS:
        poly, joint = ARMS[name]; t = polygon(solid.shape, poly) & rest; lb, _ = nd.label(t); t = lb == np.bincount(lb[lb > 0]).argmax()
        C, g = spread(S, t, rest, 26); parts.append(save(name + "_arm", C, np.where(t, a, 1.0) * nd.gaussian_filter(g.astype(float), .8), foot)("arm", -2, joint)); rest &= ~t
    C, g = spread(S, mane, rest, 26)
    skull = (xs.min() + 200, ys.min() + 250) if name == "asleep" else (770, 480) if name == "pushup_flop" else (750, 400) if name.startswith("pushup") else (520, 400)
    way = 184 if name not in ("droopy", "turn", "asleep") else {"droopy": 130, "turn": 110, "asleep": 5}[name]
    parts.append(save(name + "_mane", C, np.where(mane, a, 1.0) * nd.gaussian_filter(g.astype(float), .8), foot)
                 ("mane", 1, skull, amp={"droopy": 1.6, "asleep": 1.4, "shake": 3.0}.get(name, 3.2), len=74, dir=way, waves=1.1, lift=4, lag=.8 if name.startswith("look") else .3))
    body = a * nd.gaussian_filter(nd.binary_dilation(rest, iterations=1).astype(float), .7) * ~nd.binary_erosion(mane, iterations=1)
    parts.insert(0, save(name, S, body, foot)("pose", 2, foot))
    return parts


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    names = STANDING + ["turn", "asleep", "pushup_up", "pushup_down", "pushup_flop"]
    poses = {n: cut(n) for n in names}
    def join(**tags):
        """Some movements show several paintings one after the other."""
        out = []
        for tag, n in tags.items():
            for p in poses.pop(n):
                p["name"] = tag + "_" + p["name"]
                if p["parent"]: p["parent"] = tag + "_" + p["parent"]
                out.append(p)
        return out
    poses["turn"] = join(side="side", back="turn")
    poses["pushups"] = join(up="pushup_up", down="pushup_down", flop="pushup_flop")
    blink = next(p for p in poses.pop("sit_blink") if p["name"] == "pose")
    poses["sit"].append(dict(blink, name="blink", parent="pose", at=[0, 0], z=3))
    json.dump(poses, open(os.path.join(HERE, "poses.json"), "w"), indent=1)
    print(len(poses), "poses,", sum(len(v) for v in poses.values()), "pieces")
