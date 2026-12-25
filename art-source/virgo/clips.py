"""Virgo's movements, pose to pose. The app joins one movement to the next by itself, so clips only say what happens within them."""
from poses import POSES, SIT, UP, EASE, read
def seq(length, keys, loop=False, **more):
    """keys: (time, pose text or pose name). Every joint any pose touches gets a key at every time."""
    ps = [(t, read(POSES.get(p, p))) for t, p in keys]; joints = sorted({j for _, p in ps for j in p}); c = dict(length=length, loop=loop)
    for j in joints: c[j] = [[round(t, 3), p.get(j, EASE.get(j, 0))] for t, p in ps]
    for k, v in more.items(): c[k] = v
    return c
def hold(pose, length=4, **more): return seq(length, [(0, pose)], True, **more)
def wave(a, b, t0, t1, n): return [[round(t0 + (t1 - t0) * i / (2 * n), 3), a if i % 2 == 0 else b] for i in range(2 * n + 1)]
def plus(*p): return " ".join(POSES.get(x, x) for x in p)
CLASP = "armNear=-26 elbowNear=88 armFar=26 elbowFar=-88 frontFar=1 gripNear=.6 gripFar=.6"
LIST, STAR, DUST, GLAD, MOON = (POSES[n] for n in ("Checks the list", "Polishes a star", "Dusts with wheat", "Glad to see you", "Sits in the moon"))
CROUCH = "hipY=42 footNearX=2 footFarX=12 lean=16 bend=14 armNear=-34 elbowNear=30 armFar=-20 elbowFar=40 headPitch=-14 lid=.4"
FOLD = "lean=58 bend=58 hipX=-7 headTurn=30 headX=6 headY=8 armNear=8 elbowNear=6 armFar=14 elbowFar=4 gripNear=0 gripFar=0 lid=1 smile=.6 headPitch=-14 hair=34"
ACROSS2 = "armNear=74 elbowNear=8 gripNear=0 armFar=16 elbowFar=-112 frontFar=1 gripFar=.7 headYaw=-12 headTurn=-5 lid=1 smile=.8"

PART = "lean=6 armFar=74 elbowFar=16 armNear=-20 elbowNear=20 gripFar=0 gripNear=0 lid=.1 smile=.7 headYaw=24"
BYE = [(1.7, plus(MOON, "armFar=104 elbowFar=34 gripFar=0 smile=.9 lid=.1 headTurn=4 headYaw=12")), (2, plus(MOON, "armFar=104 elbowFar=62 gripFar=0 smile=.9 lid=.1 headTurn=6 headYaw=12")), (2.3, plus(MOON, "armFar=104 elbowFar=30 gripFar=0 smile=.9 lid=.1 headTurn=4 headYaw=12")), (2.8, plus(MOON, "lid=1 smile=.9 headTurn=10")), (6, plus(MOON, "lid=1 smile=.9 headTurn=12"))]
FADE = dict(wax=[[0, 0], [2.2, 0], [3.6, 1]], wane=[[0, 0], [4, 0], [5.6, .97], [5.85, 1]], veil=[[0, 0], [2.8, 0], [3.4, 1]])

clips = {
 "rest": seq(9, [(0, ""), (3, "armNear=-12 elbowNear=36 lean=1 hipX=.8 headTurn=2 gazeX=.3"), (6, "armFar=10 elbowFar=22 lean=-1 hipX=-.8 headTurn=-2 gazeX=-.2"), (9, "")], True),
 "attention": hold("smile=.7 lid=.06 brow=.2 tall=1.015 " + CLASP),
 "attention_sit": hold(plus(MOON, "smile=.7 lid=.1"), stance="sit"),
 "curious": hold("smile=.35 wide=.4 brow=.5 lid=0 lean=4 bend=8 headTurn=6 armNear=30 elbowNear=122 gripNear=.8", 3),
 "curious_sit": hold(plus(MOON, "wide=.4 brow=.5 lid=0"), 3, stance="sit"),
 "stand_to_sit": seq(1.25, [(0, ""), (.32, CROUCH + " moon=.25"), (.62, "hipY=30 footNearX=12 footFarX=19 lean=14 bend=20 moon=.8 armNear=-30 elbowNear=30 armFar=20 elbowFar=24 headPitch=-8"), (.88, SIT + " hipY=24.5 lean=3 bend=22 armNear=-10 elbowNear=60 armFar=30 elbowFar=28 lid=.7 moon=1.03"), (1.25, MOON)]),
 "sit_to_stand": seq(1.15, [(0, MOON), (.3, SIT + " hipY=26 lean=20 bend=14 footNearX=10 footFarX=17 armNear=-28 elbowNear=20 armFar=24 elbowFar=10 headPitch=-6 moon=.95"), (.62, "hipY=42 footNearX=2 footFarX=11 lean=12 bend=4 moon=.45 armNear=-24 elbowNear=24 armFar=30 elbowFar=20 tall=1.02"), (.86, "hipY=51 tall=1.03 lean=-2 moon=.05 headPitch=4"), (1.15, "")]),
 # her own quiet business
 "idle_look": seq(5, [(0, ""), (.6, "headYaw=52 headPitch=14 gazeX=.8 gazeY=-.4 lean=3"), (2, "headYaw=52 headPitch=16 gazeX=.6 gazeY=-.5 lean=3"), (2.9, "headYaw=-24 headPitch=-6 gazeX=-.8 lean=-3 hipX=-1"), (4.1, "headYaw=-24 headPitch=-6 gazeX=-.6 lean=-3 hipX=-1"), (5, "")]),
 "idle_dust": seq(8, [(0, ""), (.9, DUST)] + [(1.5 + i * .45, plus(DUST, ("armNear=34 elbowNear=52 lean=9 hipX=2 handNear=-8" if i % 2 else "armNear=64 elbowNear=40 lean=3 handNear=24"))) for i in range(10)] + [(6.3, plus(DUST, "armNear=30 elbowNear=100 handNear=20 headPitch=-16 lid=.5")), (7, plus("happy=1 smile=1 wheat=1 gripNear=.9 armNear=20 elbowNear=100 headTurn=5 spark=1")), (8, "")]),
 "idle_star": seq(8, [(0, ""), (.9, STAR)] + [(1.5 + i * .34, plus(STAR, "armNear=%d elbowNear=%d" % ((41, 74) if i % 2 else (30, 70)))) for i in range(10)] + [(5.4, plus(STAR, "armFar=70 elbowFar=74 headPitch=8 armNear=-14 elbowNear=40 lid=0 wide=.5 gazeY=-.4 spark=1 smile=.9")), (6.8, plus(STAR, "armFar=74 elbowFar=74 headPitch=10 armNear=-14 elbowNear=40 happy=1 spark=1 smile=1")), (8, "")]),
 "idle_list": seq(9, [(0, ""), (.9, plus(LIST, "tick=0")), (2.2, plus(LIST, "tick=0 gazeY=.7")), (3, plus(LIST, "tick=0 lid=.1 headPitch=4 gazeX=-.4 gazeY=-.6 armNear=30 elbowNear=112")), (4.3, plus(LIST, "tick=0 lid=.1 headPitch=6 gazeX=.4 gazeY=-.6 armNear=30 elbowNear=112")), (5, plus(LIST, "tick=0 armNear=34 elbowNear=76")), (5.6, plus(LIST, "tick=1 armNear=38 elbowNear=84")), (6.4, plus(LIST, "happy=1 smile=1 armNear=24 elbowNear=100 headTurn=6")), (7.6, plus(LIST, "happy=1 smile=1 armNear=24 elbowNear=100 headTurn=6")), (9, "")]),
 "idle_sway": seq(6, [(0, ""), (1.1, "lean=8 bend=10 hipX=-3 headTurn=9 armNear=-34 elbowNear=20 armFar=34 elbowFar=-4 lid=1 smile=.8"), (2.4, "lean=-8 bend=-8 hipX=3 headTurn=-9 armNear=-30 elbowNear=12 armFar=38 elbowFar=0 lid=1 smile=.8"), (3.7, "lean=8 bend=10 hipX=-3 headTurn=9 armNear=-34 elbowNear=20 armFar=34 elbowFar=-4 lid=1 smile=.8"), (4.9, "lean=-3 hipX=1 lid=.6 smile=.8"), (6, "")]),
 "idle_sit": seq(18, [(0, MOON), (3, plus(MOON, "headTurn=4 headPitch=2")), (5, plus(MOON, "headYaw=44 headPitch=12 gazeY=-.4 gazeX=.4 lid=.1")), (8, plus(MOON, "headYaw=44 headPitch=14 gazeY=-.4 gazeX=.4 lid=.1 smile=.7")), (10, plus(MOON, "lid=1 headTurn=13 lean=4 hair=-5")), (13, plus(MOON, "lid=1 headTurn=10 lean=9 hair=4 smile=.7")), (15, plus(MOON, "lid=.2")), (18, MOON)], stance="sit"),
 # going about
 "walk": seq(1.1, [(0, "Walks"), (.275, "lean=4 hipY=51 footNearX=0 footFarX=2 footNearY=6 footNearTurn=8 armNear=2 elbowNear=22 armFar=0 elbowFar=16 hair=-14 gazeX=.5"), (.55, "lean=5 footNearX=16 footFarX=-14 footFarY=4 footFarTurn=22 armNear=-26 elbowNear=16 armFar=26 elbowFar=16 hair=-12 gazeX=.5"), (.825, "lean=4 hipY=51 footNearX=2 footFarX=0 footFarY=6 footFarTurn=8 armNear=2 elbowNear=22 armFar=0 elbowFar=16 hair=-14 gazeX=.5"), (1.1, "Walks")], True),
 "clicked": seq(1.4, [(0, ""), (.12, "rootSy=.93 rootSx=1.04 wide=1 lid=0 open=.25"), (.36, "rootY=-8 rootSy=1.04 rootSx=.98 armNear=-62 elbowNear=-20 armFar=62 elbowFar=20 gripNear=0 gripFar=0 happy=.2 open=.6 smile=1 brow=.6 wide=.8"), (.62, "rootSy=.96 rootSx=1.02 smile=1 open=.3 armNear=-40 armFar=40"), (.9, "happy=1 smile=1 " + CLASP), (1.4, "smile=.7 " + CLASP)], sudden=True),
 "petted": seq(3, [(0, ""), (.5, "happy=1 smile=1 headTurn=10 lean=4 blush=1 " + CLASP), (1.3, "happy=1 smile=1 headTurn=-6 lean=-3 blush=1 " + CLASP), (2.1, "happy=1 smile=1 headTurn=9 lean=4 blush=1 " + CLASP), (3, "blush=1 " + CLASP)], follow=0),
 "petted_sit": seq(3, [(0, MOON), (.6, plus(MOON, "happy=1 smile=1 headTurn=16 blush=1")), (1.5, plus(MOON, "happy=1 smile=1 headTurn=2 blush=1")), (2.3, plus(MOON, "happy=1 smile=1 headTurn=14 blush=1")), (3, MOON)], stance="sit", follow=0),
 "dragged": seq(1.6, [(0, "armFar=150 elbowFar=14 reachFar=1.4 armNear=-60 elbowNear=10 gripNear=0 footNearX=-8 footNearTurn=40 footFarX=4 footFarTurn=46 wide=.8 brow=.6 lid=0 open=.2 lean=-4 rootTurn=-3 hair=-8"), (.8, "armFar=154 elbowFar=8 reachFar=1.4 armNear=-74 elbowNear=20 gripNear=0 footNearX=2 footNearTurn=46 footFarX=9 footFarTurn=38 wide=.8 brow=.6 lid=0 open=.2 lean=3 rootTurn=3 hair=4"), (1.6, "armFar=150 elbowFar=14 reachFar=1.4 armNear=-60 elbowNear=10 gripNear=0 footNearX=-8 footNearTurn=40 footFarX=4 footFarTurn=46 wide=.8 brow=.6 lid=0 open=.2 lean=-4 rootTurn=-3 hair=-8")], True, sudden=True),
 "falling": hold("armFar=118 elbowFar=20 armNear=-118 elbowNear=-20 gripNear=0 gripFar=0 wide=1 lid=0 open=.5 brow=.8 lift=1.1 footNearTurn=30 footFarTurn=30 flare=1.7 rootSy=1.03", .6, sudden=True),
 "landed": seq(.8, [(0, "rootSy=.86 rootSx=1.07 hipY=42 footNearX=0 footFarX=12 armNear=-70 elbowNear=20 armFar=70 elbowFar=-10 lid=1 flare=1.7"), (.24, "rootSy=1.03 rootSx=.98 armNear=-40 armFar=40 lid=.2 flare=1.3"), (.5, "rootSy=.985 armNear=-20 armFar=20 smile=.7"), (.8, "smile=.7")], sudden=True),
 # water
 "droopy": seq(6, [(0, "Thirsty"), (3, plus("Thirsty", "bend=27 headTurn=13 lid=.72")), (6, "Thirsty")], True, follow=.5),
 "sprayed": seq(1.8, [(0, "lean=6 bend=16"), (.18, "wide=1 lid=0 open=.8 brow=1 armNear=-90 elbowNear=-30 armFar=90 elbowFar=30 gripNear=0 gripFar=0 tall=1.05 hair=10"), (.7, "lid=1 worry=1 smile=-.6 open=.15 armNear=-120 elbowNear=-60 armFar=120 elbowFar=60 headTurn=8 bend=16 hair=14"), (1.8, "lid=1 worry=1 smile=-.8 armNear=-110 elbowNear=-70 armFar=110 elbowFar=70 headTurn=4 bend=18 hair=14")], follow=0),
 "shake": dict(seq(1.8, [(0, "lid=1 worry=.9 smile=-.6 armNear=-30 elbowNear=60 armFar=30 elbowFar=-60 gripNear=1 gripFar=1"), (1.5, "lid=1 worry=.6 smile=-.4 armNear=-30 elbowNear=60 armFar=30 elbowFar=-60 gripNear=1 gripFar=1"), (1.8, "lid=.2 smile=0")], follow=0), headTurn=wave(-15, 15, 0, 1.5, 4) + [[1.8, 0]], headYaw=wave(-20, 48, 0, 1.5, 4) + [[1.8, 21]]),
 "turn": seq(.9, [(0, "headYaw=30"), (.4, "tall=1.02 lid=.8"), (.9, "smile=.8 lid=0 wide=.4")], follow=0),
 "drink": seq(1.8, [(0, "lean=16 bend=16 headPitch=6 armNear=36 elbowNear=88 armFar=30 elbowFar=84 frontFar=1 gripNear=.3 gripFar=.3 lid=1 open=.35 smile=.9 blush=.8"), (.9, "lean=20 bend=18 headPitch=2 armNear=40 elbowNear=88 armFar=34 elbowFar=84 frontFar=1 gripNear=.3 gripFar=.3 happy=1 open=.22 smile=1 blush=1"), (1.8, "lean=16 bend=16 headPitch=6 armNear=36 elbowNear=88 armFar=30 elbowFar=84 frontFar=1 gripNear=.3 gripFar=.3 lid=1 open=.35 smile=.9 blush=.8")], True, follow=0),
 "refreshed": seq(1.6, [(0, "happy=1 smile=1"), (.4, plus("All done", "halo=0 rootY=-6")), (.8, plus("All done", "halo=0")), (1.6, "happy=1 smile=1")], follow=0),
 # the user's reminders
 "stretch": seq(31, [(0, ""), (.9, GLAD), (2.2, plus(GLAD, "armFar=100 elbowFar=44")), (3, CLASP),
    (4.2, "Neck, one side"), (6, plus("Neck, one side", "headTurn=-30")), (7.4, "Neck, other side"), (9.2, plus("Neck, other side", "headTurn=32")), (10.2, CLASP + " lid=.4"),
    (11.4, UP + " tall=1.08 lid=.5 headPitch=10"), (12.6, "Back, side bend"), (14.2, plus("Back, side bend", "bend=40")), (15.6, "Back, other side"), (17.2, plus("Back, other side", "bend=-40")), (18.2, UP + " tall=1.05 lid=.6"),
    (19.6, FOLD), (21, plus(FOLD, "bend=64 lean=61")), (22.4, "lean=4 bend=12 lid=.6"),
    (23.4, "Arms, across"), (24.9, plus("Arms, across", "armFar=-84")), (25.9, ACROSS2), (27.2, plus(ACROSS2, "armNear=80")),
    (28.2, "Arms, right up"), (29.3, plus("Arms, right up", "tall=1.15 spark=1")), (30.2, "happy=1 smile=1 spark=1 " + CLASP), (31, "smile=.8")],
    follow=0, say=[[.4, "Time to stretch! Do it with me."], [3.4, "Neck first: ear to one shoulder, then the other."], [10.4, "Now your back: reach up and bend to each side."], [18.4, "Fold forward, nice and loose."], [22.6, "Arms: pull one across, then the other."], [27.5, "And reach all the way up."], [29.9, "Lovely. Back to it, a little taller."]]),
 "focus_done": seq(3.4, [(0, ""), (.35, "hipY=46 footNearX=0 footFarX=10 lid=.6"), (.7, plus("All done", "rootY=-7")), (1.1, "All done"), (2.4, plus("All done", "armFar=106 armNear=-106 headTurn=5")), (3.4, "smile=.9")], follow=0),
 "all_done": seq(2.8, [(0, ""), (.3, "hipY=47 footNearX=0 footFarX=9"), (.6, plus("All done", "rootY=-5")), (1, "All done"), (1.9, plus("All done", "headTurn=6 armFar=105 armNear=-105")), (2.8, "smile=.8")], follow=0),
 "work": seq(7, [(0, "Focus time"), (1, plus("Focus time", "armNear=38 elbowNear=84")), (1.6, plus("Focus time", "armNear=36 elbowNear=76 gazeX=.7")), (2.2, plus("Focus time", "armNear=39 elbowNear=83")), (3.2, plus("Focus time", "armNear=32 elbowNear=112 headPitch=-2 gazeY=-.4 lid=.2")), (5, plus("Focus time", "armNear=32 elbowNear=112 headPitch=0 gazeX=.1 gazeY=-.5 lid=.2")), (6, plus("Focus time", "armNear=37 elbowNear=82")), (7, "Focus time")], True, stance="sit"),
 "yawn": seq(4.4, [(0, ""), (.8, "lid=.7 lean=-1 armNear=10 elbowNear=100"), (1.5, "Yawns"), (2.8, plus("Yawns", "tall=1.05 headPitch=16")), (3.5, "lid=.8 smile=.3 armNear=0 elbowNear=60"), (4.4, "lid=.5")], follow=0),
 "asleep": seq(6, [(0, "Asleep"), (3, plus("Asleep", "tall=1.025 headTurn=19 bend=28 armNear=33")), (6, "Asleep")], True, stance="sit", follow=0),
 "needs_you": dict(seq(1.8, [(0, "Claude needs you"), (.45, plus("Claude needs you", "tall=1.025 headTurn=5")), (.9, plus("Claude needs you", "headTurn=0")), (1.35, plus("Claude needs you", "tall=1.025 headTurn=5")), (1.8, "Claude needs you")], True, follow=.5), elbowFar=wave(14, 56, 0, 1.8, 3)),
 "tuck": seq(1.9, [(0, STAR), (.5, "armFar=26 elbowFar=-80 frontFar=1 star=.7 armNear=16 elbowNear=96 headPitch=-14 lid=.5"), (1, "Keeps a copied item"), (1.5, plus("Keeps a copied item", "happy=1 blush=1")), (1.9, "smile=.8")], follow=0),
 "note_out": seq(3, [(0, "armFar=78 elbowFar=36 frontFar=1 gripFar=.8 armNear=-20 elbowNear=80 gripNear=.5 smile=.7 brow=.3 lid=.05"), (1.5, "armFar=82 elbowFar=36 frontFar=1 gripFar=.8 armNear=-20 elbowNear=84 gripNear=.5 smile=.8 brow=.4 lid=.05 headTurn=4"), (3, "armFar=78 elbowFar=36 frontFar=1 gripFar=.8 armNear=-20 elbowNear=80 gripNear=.5 smile=.7 brow=.3 lid=.05")], True, follow=.6),
 "hold_up": hold("armNear=20 elbowNear=62 armFar=2 elbowFar=-44 frontFar=1 gripNear=.7 gripFar=.7 smile=.7 lid=.1", 3, follow=.6),
 # coming and going: a clump of wheat shoots up and she walks out through it; she sits in the crescent, it fills to a full moon over her, then wanes to nothing
 "appear": dict(seq(5.4, [(0, PART + " rootX=-34 rootSx=.86 rootSy=.86"), (1.5, PART + " rootX=-34 rootSx=.86 rootSy=.86"), (1.95, PART + " footNearX=2 footNearY=5 footFarX=4 rootX=-29 rootSx=.89 rootSy=.89"), (2.3, PART + " footNearX=16 footFarX=-12 footFarTurn=18 footFarY=3 rootX=-20 rootSx=.93 rootSy=.93"),
    (2.7, "lean=4 footNearX=2 footFarX=2 footFarY=6 armFar=58 elbowFar=10 armNear=-58 elbowNear=-6 gripNear=0 gripFar=0 rootX=-11 rootSx=.97 rootSy=.97 smile=.8 hair=-10"), (3.1, "lean=3 footNearX=-10 footFarX=14 footNearTurn=14 footNearY=2 armFar=26 elbowFar=14 armNear=-30 elbowNear=10 rootX=-3 smile=.9 hair=-6"),
    (3.6, "smile=.9 lid=.1"), (4.2, plus(GLAD, "headYaw=14")), (4.7, plus(GLAD, "headYaw=14 headTurn=0")), (5.4, "smile=.7")], cut=True, follow=0),
    clump=[[0, 0], [1.15, 1.03], [1.4, 1], [3.5, 1], [4.7, 0]], part=[[0, 0], [1.2, 0], [1.42, .16], [1.6, .04], [2.25, 1], [2.75, 1], [3.5, .12], [4.7, 0]], veil=[[0, 1], [1.5, 1], [1.95, 0]], depth=[[0, 0], [2.1, 0], [2.8, 1]]),
 "disappear": dict(seq(6, [(0, ""), (.32, CROUCH), (.62, "hipY=30 footNearX=12 footFarX=19 lean=14 bend=20 armNear=-30 elbowNear=30 armFar=20 elbowFar=24 headPitch=-8"), (1.1, MOON)] + BYE, follow=0), moon=[[0, 0], [.32, .25], [.62, .8], [.95, 1], [3.7, 1], [3.75, 0]], **FADE),
 "disappear_sit": dict(seq(6, [(0, MOON), (1.1, MOON)] + BYE, stance="sit", follow=0), moon=[[0, 1], [3.7, 1], [3.75, 0]], **FADE),
}
