"""Taurus's movements, pose to pose. The app joins one movement to the next by itself, so clips only say what happens within them."""
from poses import POSES, SIT, SHOULDER, SLUNG, UP, FIST, EASE, read
def seq(length, keys, loop=False, **more):
    """keys: (time, pose text or pose name). Every joint any pose touches gets a key at every time."""
    ps = [(t, read(POSES.get(p, p))) for t, p in keys]; joints = sorted({j for _, p in ps for j in p}); c = dict(length=length, loop=loop)
    for j in joints: c[j] = [[round(t, 3), p.get(j, EASE.get(j, 0))] for t, p in ps]
    for k, v in more.items(): c[k] = v
    return c
def hold(pose, length=4, **more): return seq(length, [(0, pose)], True, **more)
def wave(a, b, t0, t1, n): return [[round(t0 + (t1 - t0) * i / (2 * n), 3), a if i % 2 == 0 else b] for i in range(2 * n + 1)]
def plus(*p): return " ".join(POSES.get(x, x) for x in p)
def later(dt, keys): return [(t + dt, p) for t, p in keys]
WAIT, WHET, NAP, DONE, GUARD, CHOP, THIRST, NOTE, ITEM = (POSES[n] for n in ("Waits on the throne", "Focus: whets the axe", "Asleep on it", "All done", "On guard", "Chops", "Thirsty", "Holds up a note", "Keeps a copied item"))
GLARE = "brow=.5 lid=.06 headPitch=-10 tall=1.01"
CROUCH = "hipY=49 lean=12 bend=20 headPitch=-18 armFar=-14 elbowFar=30 axeGrip=.36 lid=.3"
THUMP = [(0, "armNear=-22 elbowNear=40 axeGrip=.27 brow=.6 lid=.05 headPitch=-10"), (.16, "armNear=-12 elbowNear=14 brow=.8 lid=.03 rootSy=.985 dust=.9 headPitch=-14"), (.7, GLARE + " steam=.7"), (1.1, GLARE)]
# ---- getting attention: he runs back from the glass, paws the ground, and charges it ----
PAW = "axe=0 headYaw=2 lean=6 bend=26 headPitch=-24 headY=9 brow=1 lid=.04 lift=1 armNear=-46 elbowNear=34 armFar=46 elbowFar=-34 gripFar=1 rootSx=.9 rootSy=.9 rootY=-6 steam=1"
RUSH = "axe=0 headYaw=0 bend=20 tall=.88 headPitch=-32 headY=15 brow=1 lid=.02 lift=1.4 steam=1 dust=1 gripFar=1 open=.4"
AWAY = "axe=0 headYaw=172 lean=0 bend=10 gripFar=1 dust=.6"
def stride(base, left, high=16): # seen from the front or the back, legs work up and down
    return plus(base, f"footNearX=-13 footNearY={high} footNearTurn=14 footFarX=16 armNear=-20 elbowNear=70 armFar=46 elbowFar=-20 hipX=1.5" if left else f"footNearX=-16 footFarX=13 footFarY={high} footFarTurn=-14 armNear=-46 elbowNear=20 armFar=20 elbowFar=-70 hipX=-1.5")
def scale(s, y=0, sy=None): return f" rootSx={s:.3f} rootSy={(sy or s):.3f} rootY={y:.2f}"
def charge(t):
    k = [(t, GLARE), (t + .35, "axe=0 headYaw=80 lean=4 headPitch=-6 gripFar=1")]
    for i in range(6): k.append((t + .6 + i * .19, stride(AWAY, i % 2 == 0) + scale(1 - .1 * (i + 1) / 6, -6 * (i + 1) / 6)))
    k += [(t + 1.95, "axe=0 headYaw=84 bend=14 gripFar=1 rootSx=.9 rootSy=.9 rootY=-6 brow=.6"), (t + 2.25, PAW)]
    for i in range(3): k += [(t + 2.5 + i * .46, plus(PAW, "footNearX=-15 footNearY=12 footNearTurn=6 dust=.3")), (t + 2.72 + i * .46, plus(PAW, "footNearX=-27 footNearY=3 footNearTurn=38 dust=1 headTurn=4"))]
    k += [(t + 3.95, plus(PAW, "hipY=49 lean=-2 bend=32 dust=.6"))]
    for i in range(7): k.append((t + 4.15 + i * .125, stride(RUSH, i % 2 == 0, 18) + scale(.92 + .78 * ((i + 1) / 7) ** 1.7, -5 + 9 * (i + 1) / 7)))
    hit = t + 5.02
    k += [(hit, RUSH + " headPitch=-38 headY=12 dust=0 steam=0 armNear=-70 elbowNear=30 armFar=70 elbowFar=-30 lid=1" + scale(1.86, 4, 1.74)), (hit + .08, RUSH + " headPitch=-30 headY=17 dust=0 steam=0 armNear=-86 elbowNear=-10 armFar=86 elbowFar=10 gripNear=0 gripFar=0 lid=1" + scale(1.98, 4, 1.62)), (hit + .4, RUSH + " headPitch=-28 headY=18 dust=0 steam=0 armNear=-84 elbowNear=-6 armFar=84 elbowFar=6 gripNear=0 gripFar=0 lid=1" + scale(1.94, 4, 1.6)),
          (hit + .72, "axe=0 headYaw=6 lean=-10 bend=-4 headPitch=16 armNear=-50 armFar=50 lid=.8 worry=.5 gripFar=.3" + scale(1.3)), (hit + 1.05, "axe=0 headYaw=10 lean=5 hipY=52 bend=18 headPitch=-14 armNear=-30 armFar=34 lid=.9 worry=.4 dust=.8" + scale(1))]
    k += [(hit + 1.25 + i * .16, "axe=0 headYaw=%d headTurn=%d headPitch=-12 lid=.9 bend=16" % ((-8, -13) if i % 2 else (44, 13))) for i in range(4)]
    return k + later(hit + 2.4, THUMP), hit
CHARGE, HIT = charge(.2)
def needs_you():
    k, t = list(CHARGE), CHARGE[-1][0] + 2.2
    while t < 57: k += later(t, THUMP); t += 3.4
    k.append((60, GLARE)); return seq(60, [(0, GLARE)] + k, True, follow=.35, impact=[[round(HIT, 3), 8, -150]])
SHOW, SHOW_HIT = charge(.5) # the same for the fun of it: once, and then he shakes it off
FLEX = "axe=0 armNear=-84 elbowNear=-104 armFar=84 elbowFar=104 gripNear=1 gripFar=1 lean=-3 bend=2 footNearX=-20 footFarX=20"
SQUAT = "axe=0 armFar=74 elbowFar=8 armNear=-10 elbowNear=88 gripNear=.9 gripFar=.9 footNearX=-22 footFarX=22"
# ---- the gate of the labyrinth ----
def marching(base, left): return plus(base, "footNearX=-19 footFarX=17 footNearY=7 footNearTurn=24 knee=3" if left else "footNearX=-13 footFarX=21 footFarY=7 footFarTurn=20 knee=-1")
INSIDE = "axe=0 depth=0 rootSx=.82 rootSy=.82 rootY=-3 headYaw=8 gripFar=1"
def out_of_the_gate():
    k = [(0, INSIDE + " lid=1"), (1.35, INSIDE + " lid=1"), (1.6, INSIDE + " lid=.05 brow=1"), (2.1, INSIDE + " lid=.02 brow=1 headPitch=-14")]
    for i in range(4): u = (i + 1) / 4; k.append((2.35 + i * .3, marching(f"axe=0 depth={u:.2f} rootSx={.82 + .18 * u:.3f} rootSy={.82 + .18 * u:.3f} rootY={-3 + 3 * u:.2f} headYaw=10 brow=1 lid=.04 headPitch=-14 gripFar=1", i % 2 == 0)))
    return k + [(3.6, "armNear=-22 elbowNear=60 axeGrip=.3 brow=.8 lid=.04")] + later(3.85, THUMP)
def into_the_gate():
    k = [(0, ""), (.75, "axe=0 brow=.3"), (1.1, "axe=0 headYaw=90 gripFar=1")]
    for i in range(5): u = i / 4; k.append((1.4 + i * .3, marching(f"axe=0 depth={1 - u:.2f} rootSx={1 - .18 * u:.3f} rootSy={1 - .18 * u:.3f} rootY={-3 * u:.2f} headYaw=172 gripFar=1", i % 2 == 0)))
    return k + [(2.95, INSIDE + " headYaw=90 lid=.05"), (3.2, INSIDE + " lid=.02 brow=1"), (3.75, INSIDE + " lid=.02 brow=1"), (3.95, INSIDE + " lid=1"), (5.2, INSIDE + " lid=1")]
def leaving(dt): return dict(clump=[[0, 0], [dt + .15, 0], [dt + .8, 1], [dt + 4.1, 1], [dt + 4.95, 0]], veil=[[0, 0], [dt + 3.95, 0], [dt + 4.1, 1]], dust=[[0, 0], [dt + .1, 0], [dt + .3, 1], [dt + .9, 0], [dt + 4.0, 0], [dt + 4.3, 1], [dt + 4.95, 0]])
RISE = [(0, WAIT), (.35, plus(SIT, "lean=20 bend=16 hipY=36 armNear=-30 armFar=20 axeGrip=.6 headPitch=-16")), (.8, "hipY=46 lean=14 footNearX=-20 footFarX=20 footNearY=3 footFarY=3 moon=.62 axeGrip=.45"), (1.2, "hipY=56 lean=2 moon=.12 dust=.7"), (1.5, "")]

clips = {
 "rest": seq(9, [(0, ""), (3, "lean=1.5 hipX=.8 headTurn=3 gazeX=.3 headPitch=-9"), (4.4, "headPitch=-9 steam=.5"), (6, "armFar=14 elbowFar=24 lean=-1 hipX=-.8 headTurn=-2 gazeX=-.2"), (9, "")], True),
 "attention": hold(GLARE), "attention_sit": hold(plus(WAIT, "armFar=26 elbowFar=8 handFar=0 frontFar=0 headTurn=0 lid=.08 brow=.5 headPitch=-8 lean=3"), stance="sit"),
 "curious": hold("lid=.36 brow=.5 lean=5 headTurn=7", 3), "curious_sit": hold(plus(WAIT, "lid=.2 brow=.6 headTurn=3"), 3, stance="sit"),
 "stand_to_sit": seq(1.5, [(0, ""), (.3, "lean=-2 moon=.3 dust=1 axeGrip=.3"), (.6, "hipY=54 lean=8 bend=16 moon=.8 dust=1 footNearX=-20 footFarX=20 footNearY=4 footFarY=4 axeGrip=.34"), (1.05, SIT + " hipY=35.5 lean=9 bend=22 axeGrip=.5 armNear=-36 elbowNear=36 armFar=30 elbowFar=14 lid=.5 dust=.3"), (1.5, WAIT)]),
 "sit_to_stand": seq(1.5, RISE),
 # waiting for Claude or Hermes: he broods, drums his fingers, looks round for somebody to blame, and broods again
 "waiting": seq(30, [(0, WAIT), (4, plus(WAIT, "headTurn=12 lid=.46")), (7, plus(WAIT, "steam=.8 brow=.5 headTurn=10")), (8.6, WAIT), (10, plus(WAIT, "armFar=26 elbowFar=6 handFar=0 gripFar=.8 frontFar=0 headTurn=0 headYaw=58 gazeX=.6 lid=.12 brow=.5")), (13, plus(WAIT, "armFar=26 elbowFar=6 handFar=0 gripFar=.8 frontFar=0 headTurn=0 headYaw=60 gazeX=.6 lid=.12 brow=.5")), (14.4, plus(WAIT, "armFar=26 elbowFar=6 handFar=0 gripFar=.8 frontFar=0 headTurn=-3 headYaw=-22 gazeX=-.6 lid=.2 brow=.5")), (16.6, plus(WAIT, "armFar=26 elbowFar=6 handFar=0 gripFar=.8 frontFar=0 headTurn=-3 headYaw=-22 gazeX=-.6 lid=.2 brow=.5"))]
    + [(17.6 + i * .3, plus(WAIT, "armFar=26 elbowFar=%d handFar=0 gripFar=%s frontFar=0 headTurn=2 headYaw=26 lid=.3" % ((12, ".9") if i % 2 else (2, ".45")))) for i in range(9)] + [(21.6, plus(WAIT, "headPitch=-18 headTurn=13 lid=.5")), (26, plus(WAIT, "headTurn=11 lid=.4")), (30, WAIT)], True, stance="sit"),
 # his own business
 "idle_look": seq(5.4, [(0, ""), (.7, "headYaw=66 headPitch=4 gazeX=.8 lean=4 brow=.4"), (2, "headYaw=66 headPitch=6 gazeX=.6 lean=4 brow=.4"), (3, "headYaw=-28 headPitch=-8 gazeX=-.8 lean=-3 brow=.4"), (4.3, "headYaw=-28 headPitch=-8 gazeX=-.6 lean=-3 steam=.8 brow=.4"), (5.4, "")]),
 "idle_shoulder": seq(6.5, [(0, ""), (.5, "armNear=-34 elbowNear=30 axeGrip=.34 lean=-3"), (1.1, plus(SHOULDER, "lean=-2 brow=.3")), (2.8, plus(SHOULDER, "headYaw=52 headTurn=4 lean=-3 smile=1 happy=.5")), (4.6, plus(SHOULDER, "headYaw=8 headTurn=-3 steam=.7")), (5.4, "armNear=-30 elbowNear=40 axeGrip=.34"), (5.8, "rootSy=.985 dust=.9 brow=.4"), (6.5, "")]),
 "idle_edge": seq(7, [(0, ""), (.9, "armNear=26 elbowNear=70 axeTurn=132 axeGrip=.34 headPitch=-4 gazeX=.6 lid=.3"), (1.7, "armNear=26 elbowNear=70 axeTurn=132 axeGrip=.34 armFar=40 elbowFar=56 gripFar=.4 headPitch=2 gazeX=.7 lid=.4 frontFar=1"), (3.6, "armNear=26 elbowNear=72 axeTurn=138 axeGrip=.34 armFar=64 elbowFar=60 gripFar=.4 headPitch=6 gazeX=.7 lid=.35 frontFar=1"), (4.4, "armNear=26 elbowNear=70 axeTurn=132 axeGrip=.34 smile=1.1 happy=.8 headPitch=0"), (5.6, "armNear=26 elbowNear=70 axeTurn=132 axeGrip=.34 smile=1.1 happy=.8 headPitch=0"), (7, "")]),
 "idle_chop": seq(4.6, [(0, ""), (.6, GUARD), (1.25, "armNear=-160 elbowNear=-26 axeTurn=226 axeGrip=.14 backNear=1 armFar=130 elbowFar=70 gripFar=1 lean=-12 bend=-8 brow=.9 lid=.05 footNearX=-22 footFarX=24 lift=.8 headPitch=6"), (1.42, "armNear=-160 elbowNear=-26 axeTurn=228 axeGrip=.14 backNear=1 armFar=130 elbowFar=70 gripFar=1 lean=-13 bend=-8 brow=1 lid=.03 footNearX=-22 footFarX=24 lift=.8 headPitch=6"), (1.7, plus(CHOP, "axeTurn=62 armNear=44 lean=19 dust=1 spark=1")), (2.2, plus(CHOP, "axeTurn=60 armNear=42 lean=20 steam=1 dust=.2")), (3.1, GUARD), (4.6, "")]),
 "idle_knuckles": seq(5, [(0, ""), (.8, FIST + " brow=.4"), (1.3, FIST + " armNear=22 elbowNear=106 armFar=-12 elbowFar=-114 headTurn=-10 brow=.6"), (1.9, FIST + " headTurn=4"), (2.4, FIST + " armNear=22 elbowNear=106 armFar=-12 elbowFar=-114 headTurn=14 brow=.6"), (3.2, FIST + " headTurn=0 steam=1 smile=1"), (5, "")]),
 "idle_sit": seq(18, [(0, WAIT), (4, plus(WAIT, "headTurn=13 lid=.5")), (8, plus(WAIT, "headYaw=50 headTurn=2 lid=.2")), (11, plus(WAIT, "headYaw=50 headTurn=2 lid=.2 steam=.7")), (14, plus(WAIT, "headTurn=14 lid=.7")), (18, WAIT)], stance="sit"),
 "idle_stomp": seq(2.8, [(0, ""), (.34, "Snorts and stamps"), (.54, "rootSy=.965 rootSx=1.02 lean=5 footNearY=0 brow=1 lid=.03 dust=1.1 headPitch=-16"), (.9, "brow=.9 lid=.04 steam=1 dust=.6 headPitch=-12"), (1.8, "steam=.8 brow=.5"), (2.8, "")]),
 "idle_guard": seq(6.4, [(0, ""), (.8, GUARD), (2, plus(GUARD, "headYaw=-26 headTurn=-6 gazeX=-.6")), (3.3, plus(GUARD, "headYaw=62 headTurn=5 gazeX=.6")), (4.2, plus(GUARD, "steam=1 open=.5 brow=1 lift=.7")), (5.2, GUARD), (6.4, "")]),
 "idle_roar": seq(4.8, [(0, ""), (.6, CROUCH + " steam=.6"), (1.1, CROUCH + " brow=1 steam=1"), (1.5, "axe=0 rootSy=1.03 open=1 brow=1 wide=.5 lid=0 headPitch=20 lift=1.2 lean=-6 bend=-4 armNear=-66 elbowNear=-24 armFar=66 elbowFar=24 gripFar=1 dust=.8 footNearX=-22 footFarX=22"), (2.2, "axe=0 rootSy=1.02 open=1 brow=1 wide=.5 lid=0 headPitch=22 headTurn=5 lift=1.2 lean=-6 bend=-4 armNear=-72 elbowNear=-24 armFar=72 elbowFar=24 gripFar=1 steam=1 footNearX=-22 footFarX=22"), (3, "axe=0 open=.7 brow=1 lid=.03 headPitch=12 headTurn=-4 lift=1 armNear=-50 armFar=50 gripFar=1 steam=1 footNearX=-22 footFarX=22"), (3.8, "brow=.8 lid=.1 steam=.6"), (4.8, "")]),
 "idle_flex": seq(7.4, [(0, ""), (.9, FLEX + " headYaw=-34 brow=.3"), (1.5, FLEX + " elbowNear=-122 elbowFar=122 headYaw=-34 brow=.3 smile=1 happy=.5"), (2.5, FLEX + " headYaw=-34 smile=1 happy=.5"), (3.3, FLEX + " headYaw=62 brow=.3"), (3.9, FLEX + " elbowNear=-122 elbowFar=122 headYaw=62 brow=.3 smile=1 happy=.5"), (4.8, FLEX + " headYaw=62 smile=1 happy=.5"), (5.6, FIST + " bend=20 steam=1 brow=.6"), (6.3, FIST + " bend=22 smile=1.1 happy=.8"), (7.4, "")]),
 "idle_twirl": seq(5.2, [(0, ""), (.6, "armNear=24 elbowNear=64 axeGrip=.45 axeTurn=0 gazeX=.5"), (1.5, "armNear=30 elbowNear=70 axeGrip=.45 axeTurn=360 gazeX=.5"), (2, "armNear=30 elbowNear=70 axeGrip=.45 axeTurn=360 smile=1 happy=.6 gazeX=.5"), (3, "armNear=24 elbowNear=64 axeGrip=.45 axeTurn=0 smile=1 gazeX=.5"), (3.6, "armNear=-20 elbowNear=30"), (3.85, "rootSy=.985 dust=.9 brow=.6 steam=.6"), (5.2, "")]),
 "idle_squats": seq(9.6, [(0, ""), (.8, SQUAT)] + [q for i in range(4) for q in ((1.5 + i * 1.6, SQUAT + " hipY=40 lean=14 bend=16 brow=.6 lid=.3 headPitch=-2 worry=%.1f" % (i * .2)), (2.3 + i * 1.6, SQUAT + " steam=.8 brow=.4"))] + [(8, "axe=0 lean=14 bend=26 armNear=14 elbowNear=8 armFar=20 elbowFar=8 open=.5 worry=.5 lid=.6 steam=1"), (9.6, "")]),
 "charge": seq(round(SHOW_HIT + 4.4, 2), [(0, "")] + SHOW + [(round(SHOW_HIT + 4.4, 2), "")], follow=0, impact=[[round(SHOW_HIT, 3), 8, -150]]),
 # going about
 "walk": seq(1.3, [(0, "Marches"), (.325, SHOULDER + " lean=8 hipY=58.5 footNearX=2 footFarX=6 footNearY=9 footNearTurn=8 knee=5 armFar=2 elbowFar=28 gripFar=1 headYaw=40"), (.65, SHOULDER + " lean=9 footNearX=16 footFarX=-16 footFarY=6 footFarTurn=26 knee=5 armFar=30 elbowFar=30 gripFar=1 headYaw=40 armNear=-10"), (.975, SHOULDER + " lean=8 hipY=58.5 footNearX=-2 footFarX=2 footFarY=9 footFarTurn=8 knee=5 armFar=6 elbowFar=28 gripFar=1 headYaw=40"), (1.3, "Marches")], True),
 "clicked": seq(1.5, [(0, ""), (.12, "rootSy=.95 rootSx=1.03 wide=1 lid=0 brow=1"), (.36, "rootSy=1.03 open=1 brow=1 lid=0 lift=1.2 headPitch=14 steam=1 armNear=-30 elbowNear=30 armFar=50 elbowFar=40 gripFar=1"), (.8, "open=.7 brow=1 lid=.02 lift=1 headPitch=8 steam=.6 armFar=44 elbowFar=40 gripFar=1"), (1.5, GLARE)], sudden=True),
 "clicked_sit": seq(1.5, [(0, WAIT), (.36, plus(WAIT, "open=1 brow=1 lid=0 lift=1.2 headPitch=12 headTurn=0 steam=1 armFar=40 elbowFar=60 handFar=0 frontFar=0 lean=-2")), (.8, plus(WAIT, "open=.7 brow=1 lid=0 lift=1 headPitch=8 headTurn=0 steam=.6 armFar=40 elbowFar=60 handFar=0 frontFar=0 lean=-2")), (1.5, plus(WAIT, "brow=.6 lid=.08 headTurn=2"))], stance="sit"),
 # he would never admit it, but he leans into the hand
 "petted": seq(3, [(0, ""), (.6, "lid=.8 happy=.6 headTurn=12 lean=5 worry=.2 smile=1 brow=-.2 hair=5"), (1.4, "lid=.9 happy=.6 headTurn=-5 lean=-2 worry=.2 smile=1 brow=-.2 hair=5"), (2.2, "lid=.8 happy=.6 headTurn=12 lean=5 worry=.2 smile=1 brow=-.2 steam=.6 hair=5"), (3, "lid=.3")], follow=0),
 "petted_sit": seq(3, [(0, WAIT), (.7, plus(WAIT, "lid=.9 headTurn=18 smile=1 brow=-.2")), (1.6, plus(WAIT, "lid=.9 headTurn=5 smile=1 brow=-.2")), (2.4, plus(WAIT, "lid=.9 headTurn=16 smile=1 brow=-.2 steam=.6")), (3, WAIT)], stance="sit", follow=0),
 "dragged": seq(1.4, [(0, "axe=0 armFar=60 elbowFar=50 armNear=-70 elbowNear=-30 gripNear=.2 gripFar=.2 footNearX=-20 footNearTurn=36 footNearY=6 footFarX=12 footFarTurn=20 footFarY=-3 open=.8 brow=1 lid=0 lean=-5 rootTurn=-3 bend=4"), (.7, "axe=0 armFar=76 elbowFar=20 armNear=-54 elbowNear=-50 gripNear=.2 gripFar=.2 footNearX=-10 footNearTurn=20 footNearY=-3 footFarX=22 footFarTurn=36 footFarY=6 open=.8 brow=1 lid=0 lean=4 rootTurn=3 bend=4"), (1.4, "axe=0 armFar=60 elbowFar=50 armNear=-70 elbowNear=-30 gripNear=.2 gripFar=.2 footNearX=-20 footNearTurn=36 footNearY=6 footFarX=12 footFarTurn=20 footFarY=-3 open=.8 brow=1 lid=0 lean=-5 rootTurn=-3 bend=4")], True, sudden=True),
 "falling": hold("axe=0 armFar=124 elbowFar=20 armNear=-124 elbowNear=-20 gripNear=0 gripFar=0 wide=1 lid=0 open=1 brow=.6 lift=1.6 footNearTurn=24 footFarTurn=24 rootSy=1.03", .6, sudden=True),
 "landed": seq(.9, [(0, "axe=0 rootSy=.9 rootSx=1.06 hipY=44 lean=14 bend=22 armNear=-60 elbowNear=20 armFar=60 elbowFar=-10 lid=.8 dust=1.2 headPitch=-20"), (.28, "axe=0 rootSy=.98 hipY=50 lean=8 armNear=-34 armFar=34 lid=.2 dust=.8 brow=.8"), (.9, "brow=.7 lid=.05 steam=.8")], sudden=True),
 # water
 "droopy": seq(6, [(0, THIRST), (3, plus(THIRST, "bend=34 headTurn=15 lid=.72 open=.5")), (6, THIRST)], True, follow=.5),
 "sprayed": seq(1.8, [(0, "lean=8 bend=16"), (.18, "axe=0 wide=1 lid=0 open=1 brow=.6 armNear=-84 elbowNear=-30 armFar=84 elbowFar=30 gripNear=0 gripFar=0 tall=1.03"), (.7, "axe=0 lid=1 worry=1 open=.3 armNear=-130 elbowNear=-70 armFar=130 elbowFar=70 headTurn=8 bend=20 hair=10 headPitch=-20"), (1.8, "axe=0 lid=1 worry=1 armNear=-124 elbowNear=-74 armFar=124 elbowFar=74 headTurn=4 bend=22 hair=10 headPitch=-20")], follow=0),
 "shake": dict(seq(1.8, [(0, "axe=0 lid=1 brow=.8 armNear=-30 elbowNear=30 armFar=30 elbowFar=-30 gripFar=1 bend=18"), (1.5, "axe=0 lid=1 brow=.8 armNear=-30 elbowNear=30 armFar=30 elbowFar=-30 gripFar=1 bend=18"), (1.8, "axe=0 lid=.05 brow=1 steam=1")], follow=0), headTurn=wave(-15, 15, 0, 1.5, 4) + [[1.8, 0]], headYaw=wave(-20, 54, 0, 1.5, 4) + [[1.8, 26]]),
 "turn": seq(.9, [(0, "axe=0 headYaw=40 brow=.6"), (.4, "axe=0 lid=.6"), (.9, "axe=0 lid=0 wide=.4")], follow=0),
 "drink": seq(1.6, [(0, "axe=0 lean=30 bend=22 headPitch=-12 headYaw=58 armNear=34 elbowNear=30 armFar=26 elbowFar=26 gripNear=.6 gripFar=.6 lid=.8 open=.7 hipY=53"), (.8, "axe=0 lean=33 bend=24 headPitch=-18 headYaw=58 armNear=36 elbowNear=28 armFar=28 elbowFar=24 gripNear=.6 gripFar=.6 lid=.8 happy=.4 open=.25 hipY=52"), (1.6, "axe=0 lean=30 bend=22 headPitch=-12 headYaw=58 armNear=34 elbowNear=30 armFar=26 elbowFar=26 gripNear=.6 gripFar=.6 lid=.8 open=.7 hipY=53")], True, follow=0),
 "refreshed": seq(1.6, [(0, "axe=0 headPitch=10"), (.4, "axe=0 armFar=96 elbowFar=-150 gripFar=.8 headYaw=44 lid=.7 frontFar=1"), (.9, "axe=0 armFar=100 elbowFar=-120 gripFar=.8 headYaw=44 lid=.5 frontFar=1"), (1.6, "smile=1 happy=.5 steam=1")], follow=0),
 # the user's reminders
 "stretch": seq(31, [(0, ""), (.9, "axe=0 armFar=86 elbowFar=60 gripFar=.9 brow=.4"), (2.2, "axe=0 armFar=86 elbowFar=76 gripFar=.9 brow=.4"), (3, FIST),
    (4.2, "Neck, one side"), (6, plus("Neck, one side", "headTurn=-29")), (7.4, "Neck, other side"), (9.2, plus("Neck, other side", "headTurn=29")), (10.2, FIST + " lid=.4"),
    (11.4, UP + " tall=1.06 headPitch=10"), (12.6, "Back, side bend"), (14.2, plus("Back, side bend", "bend=40")), (15.6, "Back, other side"), (17.2, plus("Back, other side", "bend=-40")), (18.2, UP + " tall=1.04"),
    (19.6, "axe=0 lean=46 bend=48 headTurn=18 headPitch=-20 armNear=8 elbowNear=4 armFar=14 elbowFar=4 gripNear=.2 gripFar=.2 lid=.9 hipX=-6 hair=12"), (21, "axe=0 lean=49 bend=53 headTurn=18 headPitch=-22 armNear=8 elbowNear=2 armFar=14 elbowFar=2 gripNear=.2 gripFar=.2 lid=.9 hipX=-6 hair=12"), (22.4, "axe=0 lean=4 bend=14 lid=.5"),
    (23.4, "Arms, across"), (24.9, plus("Arms, across", "armFar=-80")), (25.9, "axe=0 armNear=70 elbowNear=8 gripNear=.9 armFar=10 elbowFar=-112 frontFar=1 gripFar=.9 headYaw=-10 lid=.6"), (27.2, "axe=0 armNear=76 elbowNear=8 gripNear=.9 armFar=10 elbowFar=-112 frontFar=1 gripFar=.9 headYaw=-10 lid=.6"),
    (28.2, "Arms, right up"), (29.3, plus("Arms, right up", "tall=1.12 open=.8")), (30.2, FIST + " smile=1 happy=.5"), (31, "")],
    follow=0, say=[[.4, "Up. We stretch. Now."], [3.4, "Neck first: ear to one shoulder, then the other."], [10.4, "Back: reach up and bend to each side."], [18.4, "Fold forward. Let it hang."], [22.6, "Arms: pull one across, then the other."], [27.5, "And reach all the way up."], [29.9, "Good. Back to the fight."]]),
 "focus_done": seq(3.6, [(0, ""), (.35, CROUCH), (.75, DONE), (1.2, plus(DONE, "steam=1 headTurn=4")), (2.4, plus(DONE, "steam=1 headTurn=-4 armFar=70")), (3.1, "armNear=-30 elbowNear=30"), (3.6, "smile=1 dust=.8")], follow=0),
 "all_done": seq(3, [(0, ""), (.3, CROUCH), (.65, DONE), (1.1, plus(DONE, "steam=1 headTurn=5")), (2, plus(DONE, "headTurn=-4 armFar=70")), (2.6, "armNear=-30 elbowNear=30"), (3, "smile=1 dust=.8")], follow=0),
 "work": seq(6, [(0, WHET), *[(.7 + i * .8, plus(WHET, "elbowFar=-80 spark=1" if i % 2 == 0 else "elbowFar=-122 spark=0")) for i in range(5)], (4.4, plus(WHET, "elbowFar=-60 armFar=30 spark=0 headPitch=-16 lid=.3 axeTurn=106")), (5.3, plus(WHET, "elbowFar=-60 armFar=30 spark=0 headPitch=-16 lid=.5 axeTurn=108")), (6, WHET)], True, stance="sit"),
 "yawn": seq(4.4, [(0, ""), (.8, "lid=.7 lean=-1 armFar=60 elbowFar=60"), (1.5, "Yawns"), (2.8, plus("Yawns", "tall=1.03 headPitch=25")), (3.5, "lid=.8 armFar=40 elbowFar=40"), (4.4, "lid=.5")], follow=0),
 "asleep": seq(6, [(0, NAP), (3, plus(NAP, "tall=1.02 headTurn=19 bend=28")), (6, NAP)], True, stance="sit", follow=0),
 "needs_you": needs_you(),
 "tuck": seq(1.9, [(0, "armFar=60 elbowFar=30 gripFar=.8 gazeX=.6"), (.6, "armFar=30 elbowFar=-60 frontFar=1 gripFar=.9 headPitch=-24 lid=.4"), (1.1, "armFar=16 elbowFar=-72 frontFar=1 gripFar=1 headPitch=-26 lid=.5"), (1.9, "smile=.8")], follow=0),
 "note_out": seq(3, [(0, NOTE), (1.5, plus(NOTE, "armFar=77 headTurn=4")), (3, NOTE)], True, follow=.6), "hold_up": hold(plus(ITEM, "lid=.1 headPitch=-8"), 3, follow=.6),
 # coming and going (REQ-001.1): the gate of the labyrinth grinds up, two eyes open in the dark, he walks out, and it sinks again
 "appear": dict(seq(5, out_of_the_gate(), cut=True, follow=0), clump=[[0, 0], [.1, 0], [.95, 1], [3.9, 1], [4.75, 0]], veil=[[0, 1], [.95, 1], [1.1, 0]], dust=[[0, 0], [.1, 0], [.3, 1], [1, 0], [3.8, 0], [4, 1], [4.8, 0]]),
 "disappear": dict(seq(5.2, into_the_gate(), follow=0), **leaving(0)),
 "disappear_sit": dict(seq(6.6, RISE[:-1] + [(1.4, "")] + later(1.4, into_the_gate()[1:]), stance="sit", follow=0), **leaving(1.4)),
}
# Facing left (his sides differ, so he is never mirrored): his head, lean and feet turn and his arms stay put. Movements where the arms belong with the head
# and lean do not turn at all; at the fountain his empty hands turn as well. The axe never changes hands.
for n in ("stretch work waiting asleep yawn all_done focus_done hold_up note_out tuck refreshed stand_to_sit sit_to_stand curious_sit clicked_sit petted_sit disappear_sit idle_sit "
          "idle_shoulder idle_edge idle_chop idle_knuckles idle_guard").split(): clips[n]["turns"] = "none"
clips["drink"]["turns"] = "all"
