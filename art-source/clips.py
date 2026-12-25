"""Johnny's movements. Times are seconds, turns are degrees (clockwise), distances are art pixels.
lift raises (+) or droops (-) the mane, lid closes the eyes, happy draws them as smiling curves."""
import math

def wave(a, b, t0, t1, n):
    """n swings between a and b from t0 to t1"""
    return [[round(t0 + (t1 - t0) * i / (2 * n), 3), a if i % 2 == 0 else b] for i in range(2 * n + 1)]

def at(off, spans, end):
    """1 during the spans, else 0, switching at once"""
    out = [[0, off]]
    for a, b in spans: out += [[a, off], [a + .001, 1 - off], [b, 1 - off], [b + .001, off]]
    return out + [[end, off]]

def pushups():
    """Six push-ups, each slower than the last, then he flops and gets up again."""
    t, down, sy = .7, [], [[0, .9], [.3, 1], [.6, 1]]
    for i in range(6):
        d = .32 + i * .07; down.append((round(t, 3), round(t + d, 3)))
        sy += [[t - .001, .8], [t, 1.1], [t + d * .5, .97], [t + d - .001, 1.12], [t + d, .82], [t + d + .16, 1.02], [t + d + d * .8, 1]]; t += d * 2 + .16
    flop = (round(t, 3), round(t + 3.2, 3)); end = flop[1] + .5; sy += [[flop[0] - .001, .8], [flop[0], 1.15], [flop[0] + .15, .88], [flop[0] + .35, 1], [flop[0] + 1.1, 1.03], [flop[0] + 1.9, .98], [flop[0] + 2.7, 1.03], [flop[1], 1.05], [end, .92]]
    c = {"pose": "pushups", "length": round(end, 3), "loop": False, "root.sy": [[round(a, 3), b] for a, b in sy if a >= 0]}
    for n in ("pose", "mane"): c["down_%s.show" % n] = at(0, down, end); c["flop_%s.show" % n] = at(0, [flop], end); c["up_%s.show" % n] = at(1, down + [flop], end)
    return c

def ease(a, b, u): u = max(0, min(1, u)); u = u * u * (3 - 2 * u); return a + (b - a) * u

def tumble(keys, step=.03):
    """keys: (time, middle x, height of his middle, turn, width, height). Turning goes round his middle, not his feet, so it is worked out in small steps."""
    out = {k: [] for k in ("root.x", "root.y", "root.rot", "root.sx", "root.sy")}; n = int(round(keys[-1][0] / step))
    for i in range(n + 1):
        t = min(keys[-1][0], i * step); j = next((q for q in range(1, len(keys)) if t <= keys[q][0]), len(keys) - 1); a, b = keys[j - 1], keys[j]
        x, y, r, sx, sy = (ease(p, q, (t - a[0]) / (b[0] - a[0])) for p, q in zip(a[1:], b[1:])); c, s = math.cos(math.radians(r)), math.sin(math.radians(r)); py = -62 * sy
        for k, v in zip(out, (x + s * py, -y - c * py, r, sx, sy)): out[k].append([round(t, 3), round(v, 3)])
    return out

def kicks(*ts):
    out = [[0, 0]]
    for t in ts: out += [[t, 0], [t + .22, .32], [t + .44, .68], [t + .66, 1], [t + .661, 0]]
    return out

def comes_up():
    """The ground breaks open, he peeps out, looks both ways, gets his arms over the edge, heaves twice, and hops out."""
    return {"length": 5.2, "loop": False, "cut": True, "hole": [[0, 0], [.15, .3], [.3, .25], [.55, 1.08], [.7, 1], [4.1, 1], [4.7, 0]], "bury": [[0, 1], [3.05, 1], [3.051, 0]], "dirt": kicks(.12, .8, 3.9),
        "root.y": [[0, 175], [.75, 175], [1.15, 66], [1.35, 71], [2.15, 71], [2.4, 54], [2.6, 58], [2.8, 34], [2.9, 38], [3.15, -26], [3.42, 0]], "root.sx": [[0, .82], [2.6, .84], [3.05, .92], [3.15, .95], [3.42, 1.1], [3.6, .97], [3.8, 1]], "root.sy": [[0, 1], [2.6, .96], [2.8, 1.05], [2.9, .95], [3.15, 1.08], [3.42, .84], [3.6, 1.05], [3.8, 1]],
        "head.rot": [[0, -4], [1.35, -4], [1.6, -9], [1.85, 7], [2.1, 4], [2.4, -8], [3.15, -10], [3.45, 6], [3.8, 0]] + wave(-9, 9, 3.95, 4.55, 3) + [[4.7, 0]], "gaze.x": [[0, 0], [1.35, -.9], [1.65, -.9], [1.8, 1], [2.1, 1], [2.3, 0]], "gaze.y": [[0, -.4], [2.2, -.2], [2.4, 0]],
        "arm_near.rot": [[0, 20], [2.1, 40], [2.35, 96], [2.6, 84], [2.8, 64], [3.15, 100], [3.42, 30], [3.7, 4]], "arm_far.rot": [[0, -20], [2.1, -40], [2.35, -92], [2.6, -80], [2.8, -60], [3.15, -100], [3.42, -30], [3.7, -4]],
        "leg_near.rot": [[0, 0], [3.05, 16], [3.3, 4], [3.42, 0]], "leg_far.rot": [[0, 0], [3.05, -16], [3.3, -4], [3.42, 0]], "lift": [[0, -.5], [1.1, .8], [1.4, .1], [3.15, -.8], [3.42, 1.2], [3.8, .2]] + wave(-.9, .9, 3.95, 4.55, 3) + [[4.7, .1]], "happy": at(0, [(3.95, 5)], 5.2)}

def dives():
    """A crouch, a hop, and head first into the hole. He gets stuck, kicks, and slips in."""
    kick = lambda a, b: wave(a, b, 1.5, 2.2, 4)
    c = {"length": 3.6, "loop": False, "hole": [[0, 0], [.12, 0], [.4, 1.08], [.52, 1], [2.8, 1], [3.3, 0]], "bury": [[0, 0], [1.0, 0], [1.001, 1]], "dirt": kicks(.12, 1.3, 2.5),
        "arm_near.rot": [[0, 0], [.4, -30], [.7, 130], [1.2, 160]], "arm_far.rot": [[0, 0], [.4, 30], [.7, -130], [1.2, -160]], "head.rot": [[0, 0], [.35, 14], [.7, -6]], "gaze.y": [[0, 0], [.2, 1], [.5, .8], [.7, 0]], "lift": [[0, 0], [.4, .6], [.8, -.8], [1.3, .5]],
        "leg_near.rot": [[0, 0], [.7, 14], [1.4, -6]] + kick(-24, 24) + [[2.3, 0]], "leg_far.rot": [[0, 0], [.7, -14], [1.4, 6]] + kick(24, -24) + [[2.3, 0]], "tail.rot": [[0, 0], [1.4, 10]] + kick(-16, 20) + [[2.3, -10]]}
    c.update(tumble([(0, 0, 62, 0, 1, 1), (.38, -3, 52, -6, 1.06, .84), (.5, -2, 66, 0, .97, 1.05), (.8, 0, 104, 80, .95, 1.03), (1.05, 0, 84, 172, .86, 1.05), (1.35, 0, 4, 180, .8, 1.04), (1.5, 0, 10, 180, .84, .97), (1.7, 0, 8, 186, .82, 1), (1.95, 0, 9, 174, .82, 1), (2.2, 0, 14, 180, .84, .95), (2.45, 0, -110, 180, .78, 1.08), (3.6, 0, -110, 180, .78, 1)])); return c

clips = {
 "rest": {"length": 6, "head.rot": [[0, 0], [3, 1.5], [6, 0]], "tail.rot": [[0, 0], [2, 5], [4, -3], [6, 0]], "arm_near.rot": [[0, 0], [3, 3], [6, 0]], "arm_far.rot": [[0, 0], [3, -3], [6, 0]], "gaze.x": [[0, .2], [2.6, .2], [2.8, .7], [5.6, .7], [6, .2]]},
 "attention": {"length": 4, "root.sy": 1.025, "body.sy": 1.02, "lift": .15, "tail.rot": [[0, 6], [1, 12], [2, 6], [3, 12], [4, 6]], "arm_near.rot": 8, "arm_far.rot": -8, "pupil": .04},
 "curious": {"pose": "curious", "length": 3, "pose.rot": [[0, 0], [.4, 3], [2.6, 3], [3, 0]], "pose.x": [[0, 0], [.4, 2], [2.6, 2], [3, 0]]},
 "idle_look": {"length": 4.4, "loop": False, "head.rot": [[0, 0], [.5, -7], [1.8, -7], [2.4, 5], [3.8, 5], [4.4, 0]], "gaze.x": [[0, 0], [.4, 1], [1.8, 1], [2.2, -1], [3.8, -1], [4.4, 0]], "gaze.y": [[0, 0], [.4, -.8], [1.8, -.8], [2.2, .3], [4.4, 0]]},
 "idle_sway": {"length": 5, "loop": False, "body.rot": wave(0, 5, 0, 5, 1)[:1] + [[1, 5], [2.2, -4], [3.4, 5], [5, 0]], "head.rot": [[0, 0], [1.2, -6], [2.4, 6], [3.6, -5], [5, 0]], "happy": [[0, 0], [.6, 0], [.61, 1], [4.2, 1], [4.21, 0], [5, 0]], "tail.rot": [[0, 0], [1, 18], [2.2, -8], [3.4, 18], [5, 0]], "arm_near.rot": [[0, 0], [1, 18], [2.2, 0], [3.4, 18], [5, 0]], "arm_far.rot": [[0, 0], [1, -4], [2.2, -20], [3.4, -4], [5, 0]]},
 "idle_scratch": {"length": 3.4, "loop": False, "head.rot": [[0, 0], [.5, 8], [2.7, 8], [3.4, 0]], "lid": [[0, 0], [.5, .45], [2.7, .45], [3.2, 0]], "arm_near.rot": [[0, 0], [.5, 128]] + wave(128, 140, .6, 2.6, 7) + [[3.3, 0]]},
 "idle_hop": {"length": 1.8, "loop": False, "root.y": [[0, 0], [.25, 0], [.5, -14], [.75, 0], [.95, 0], [1.15, -8], [1.4, 0]], "root.sy": [[0, 1], [.22, .9], [.45, 1.06], [.75, .92], [.95, .93], [1.15, 1.04], [1.4, .94], [1.7, 1]], "arm_near.rot": [[0, 0], [.45, 55], [.8, 8], [1.15, 40], [1.6, 0]], "arm_far.rot": [[0, 0], [.45, -55], [.8, -8], [1.15, -40], [1.6, 0]], "lift": [[0, 0], [.25, .4], [.5, -.7], [.8, .8], [1.8, 0]]},
 "look_up": {"pose": "look_up", "length": 4, "pose.rot": [[0, 0], [2, -1], [4, 0]]},
 "look_upish": {"pose": "look_upish", "length": 4, "pose.rot": [[0, 0], [2, -1], [4, 0]]},
 "look_down": {"pose": "look_down", "length": 4, "pose.rot": [[0, 0], [2, 1], [4, 0]]},
 "idle_sit": dict({"pose": "sit", "length": 16, "loop": False, "root.sy": [[0, .86], [.25, 1.03], [.5, 1]] + [[2.5 + i * 2, 1 if i % 2 else .985] for i in range(7)] + [[16, .9]], "pose.rot": [[0, 3], [.4, -2], [3, 0], [6, -2.5], [9, 1], [12, -2], [16, 0]]}, **{"blink.show": at(0, [(1.9, 2.05), (5, 5.15), (5.4, 5.55), (8.2, 10.4), (13, 13.15)], 16)}),
 "idle_pushups": pushups(),
 "walk": {"length": .8, "root.y": [[0, 0], [.2, -2.4], [.4, 0], [.6, -2.4], [.8, 0]], "leg_near.rot": [[0, -24], [.4, 24], [.8, -24]], "leg_far.rot": [[0, 22], [.4, -22], [.8, 22]], "leg_near.y": [[0, 0], [.4, 0], [.6, -4], [.8, 0]], "leg_far.y": [[0, 0], [.2, -4], [.4, 0], [.8, 0]], "arm_near.rot": [[0, 26], [.4, -20], [.8, 26]], "arm_far.rot": [[0, -28], [.4, 18], [.8, -28]], "body.rot": [[0, 2], [.4, 4], [.8, 2]], "head.rot": [[0, -2], [.2, 1], [.4, -2], [.6, 1], [.8, -2]], "tail.rot": [[0, -6], [.4, 8], [.8, -6]], "gaze.x": .8, "lift": .35},
 "clicked": {"length": 1.3, "loop": False, "root.sy": [[0, 1], [.1, .84], [.3, 1.1], [.55, .97], [.8, 1]], "root.sx": [[0, 1], [.1, 1.1], [.3, .94], [.55, 1.02], [.8, 1]], "root.y": [[0, 0], [.12, 0], [.32, -9], [.55, 0]], "arm_near.rot": [[0, 0], [.3, 95], [.8, 60], [1.3, 8]], "arm_far.rot": [[0, 0], [.3, -100], [.8, -70], [1.3, -8]], "lift": [[0, 0], [.12, -.6], [.35, 1.1], [1.3, .15]], "pupil": .14},
 "petted": {"pose": "petted", "length": 2.6, "loop": False, "pose.rot": wave(-3, 3, 0, 2.6, 2), "root.sy": [[0, 1], [.4, .97], [2.2, .97], [2.6, 1]], "lift": [[0, 0], [.6, .6], [2, .6], [2.6, 0]]},
 "dragged": {"length": 1.2, "arm_near.rot": [[0, 118], [.6, 130], [1.2, 118]], "arm_far.rot": [[0, -150], [.6, -160], [1.2, -150]], "arm_near.sy": 1.25, "arm_far.sy": 1.25, "leg_near.rot": [[0, 14], [.6, -8], [1.2, 14]], "leg_far.rot": [[0, -12], [.6, 10], [1.2, -12]], "root.sy": 1.05, "tail.rot": [[0, -20], [.6, 6], [1.2, -20]], "lift": -.35, "pupil": .1},
 "falling": {"length": .5, "arm_near.rot": [[0, 120], [.25, 140], [.5, 120]], "arm_far.rot": [[0, -120], [.25, -140], [.5, -120]], "leg_near.rot": 18, "leg_far.rot": -18, "lift": 1.6, "root.sy": 1.08, "pupil": .15},
 "landed": {"length": .6, "loop": False, "root.sy": [[0, .74], [.18, 1.1], [.36, .96], [.6, 1]], "root.sx": [[0, 1.16], [.18, .94], [.36, 1.03], [.6, 1]], "arm_near.rot": [[0, 70], [.3, 20], [.6, 0]], "arm_far.rot": [[0, -70], [.3, -20], [.6, 0]], "lift": [[0, 1.4], [.2, -.9], [.4, .3], [.6, 0]], "lid": [[0, 1], [.2, 0]]},
 "droopy": {"pose": "droopy", "length": 5, "pose.rot": [[0, 0], [2.5, 1.5], [5, 0]], "root.sy": [[0, .97], [2.5, .95], [5, .97]], "ripple": .6},
 "sprayed": {"length": 1.8, "loop": False, "head.rot": [[0, 15], [.2, -14], [1.0, -8], [1.8, -4]], "root.sy": [[0, .94], [.15, 1.08], [.4, .98], [1.8, 1]], "lid": [[0, .5], [.12, 0], [.6, 0], [.75, 1], [1.8, 1]], "arm_near.rot": [[0, -8], [.2, 100], [.8, 80], [1.8, 40]], "arm_far.rot": [[0, 6], [.2, -100], [.8, -80], [1.8, -40]], "pupil": .15},
 "shake": {"pose": "shake", "length": 1.7, "loop": False, "pose.rot": wave(-7, 7, 0, 1.5, 5) + [[1.7, 0]], "pose.x": wave(-2, 2, 0, 1.5, 5) + [[1.7, 0]], "lift": wave(-1.6, 1.6, .1, 1.6, 5) + [[1.7, 0]]},
 "turn": {"pose": "turn", "length": .7, "loop": False, "root.sx": [[0, .9], [.16, .5], [.18, .7], [.35, 1], [.52, .7], [.54, .5], [.7, .9]], "root.y": [[0, 0], [.35, -5], [.7, 0]], "side_pose.show": [[0, 1], [.16, 1], [.161, 0], [.54, 0], [.541, 1]], "side_mane.show": [[0, 1], [.16, 1], [.161, 0], [.54, 0], [.541, 1]], "side_tail.show": [[0, 1], [.16, 1], [.161, 0], [.54, 0], [.541, 1]], "back_pose.show": [[0, 0], [.16, 0], [.161, 1], [.54, 1], [.541, 0]], "back_mane.show": [[0, 0], [.16, 0], [.161, 1], [.54, 1], [.541, 0]]},
 "drink": {"pose": "drink", "length": 1.5, "pose.rot": wave(0, 3, 0, 1.5, 3), "root.sy": [[0, 1], [.25, .97], [.5, 1.01], [.75, .97], [1.0, 1.01], [1.25, .97], [1.5, 1]], "lift": .5},
 "refreshed": {"pose": "all_done", "length": 1.3, "loop": False, "root.y": [[0, 0], [.35, -8], [.7, 0]], "pose.rot": [[0, -3], [.6, 3], [1.3, 0]], "lift": .8},
 "stretch": {"pose": "stretch", "length": 5, "loop": False, "root.sy": [[0, .86], [.9, .9], [1.8, 1.1], [3.6, 1.12], [4.3, .95], [5, 1]], "root.sx": [[0, 1.06], [1.8, .95], [3.6, .94], [4.3, 1.03], [5, 1]], "pose.rot": [[0, 0], [1.8, 0], [2.4, 5], [3.2, -5], [3.8, 0]], "lift": [[0, 0], [1.8, .8], [3.6, .8], [4.2, -.6], [5, 0]]},
 "focus_done": {"pose": "focus_done", "length": 3.2, "loop": False, "root.y": [[0, 0], [.3, -12], [.6, 0], [.9, -9], [1.2, 0], [1.9, 0], [2.1, -6], [2.3, 0]], "root.sy": [[0, .92], [.25, 1.05], [.6, .95], [.9, 1.03], [1.2, .97], [1.5, 1]], "pose.rot": [[0, -2], [.9, 3], [1.8, -2], [3.2, 0]], "lift": [[0, 0], [.4, 1.2], [2.6, .8], [3.2, 0]]},
 "work": {"pose": "work", "length": 4, "pose.rot": [[0, 0], [2, 1.2], [4, 0]], "pose.sy": [[0, 1], [1, .99], [2, 1], [3, .99], [4, 1]], "ripple": .8},
 "yawn": {"pose": "yawn", "length": 4, "loop": False, "root.sy": [[0, .95], [1.2, 1.05], [2.8, 1.05], [3.4, .97], [4, 1]], "pose.rot": [[0, 0], [1, -4], [2.6, -5], [3.4, 0]]},
 "asleep": {"pose": "asleep", "length": 5, "root.sy": [[0, .97], [2.5, 1.03], [5, .97]], "ripple": .7},
 "needs_you": {"pose": "needs_you", "length": 1.6, "arm.rot": wave(-7, 9, 0, 1.6, 3), "root.y": [[0, 0], [.2, -4], [.4, 0], [.8, 0], [1.0, -4], [1.2, 0], [1.6, 0]], "pose.rot": [[0, -1.5], [.8, 1.5], [1.6, -1.5]], "lift": .3},
 "all_done": {"pose": "all_done", "length": 2.4, "loop": False, "root.y": [[0, 0], [.25, -10], [.5, 0], [.75, -6], [1, 0]], "root.sy": [[0, .93], [.25, 1.04], [.5, .96], [.75, 1.02], [1, .98], [1.3, 1]], "pose.rot": [[0, -3], [.6, 3], [1.2, -3], [1.8, 2], [2.4, 0]], "lift": [[0, 0], [.3, 1], [2.4, 0]]},
 "tuck": {"length": 1.6, "loop": False, "arm_near.rot": [[0, -80], [.5, -42], [1.1, -46], [1.6, 0]], "arm_near.sy": [[0, 1], [.5, .85], [1.1, .85], [1.6, 1]], "head.rot": [[0, 0], [.5, 12], [1.1, 10], [1.6, 0]], "gaze.y": 1, "happy": [[0, 0], [1.0, 0], [1.01, 1], [1.5, 1], [1.51, 0]], "root.sy": [[0, 1], [.9, 1], [1.05, .95], [1.25, 1.03], [1.6, 1]]},
 "note_out": {"length": 3, "arm_far.rot": [[0, -66], [1.5, -71], [3, -66]], "arm_far.sy": 1.15, "head.rot": [[0, -3], [1.5, 2], [3, -3]], "arm_near.rot": 14, "pupil": .06, "gaze.x": .3},
 "hold_up": {"length": 3, "arm_far.rot": [[0, -140], [1.5, -146], [3, -140]], "arm_near.rot": [[0, 126], [1.5, 131], [3, 126]], "arm_near.sy": 1.6, "arm_far.sy": 1.6, "gaze.y": -1, "head.rot": -8, "lift": .4},
 "appear": comes_up(),
 "disappear": dives(),
}
