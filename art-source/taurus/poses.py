"""Taurus's poses: only what differs from standing at ease (EASE below, which also goes into character.json; the joints are in src/Shell/CodeDrawn/Joints.cs).
Arms and the axe: 0 hangs straight down, 90 points the way he faces, 180 is straight up, -90 behind him."""
EASE = dict(rootSx=1, rootSy=1, hipY=57, tall=1, bend=10, headYaw=26, headPitch=-6, smile=.2, lid=.16, flare=1, armNear=-12, elbowNear=14, armFar=18, elbowFar=18, reachNear=1, reachFar=1, gripNear=1, gripFar=.7,
            footNearX=-17, footFarX=17, behind=1, depth=1, axe=1, axeTurn=0, axeGrip=.27, axeSide=-1)
def read(s): return {k: float(v) for k, v in (p.split("=") for p in s.split())}
def mix(a, b, t):
    a, b = read(a), read(b); return " ".join(f"{k}={a.get(k, EASE.get(k, 0)) * (1 - t) + b.get(k, EASE.get(k, 0)) * t:.3f}" for k in sorted({*a, *b}))
SIT = "hipY=38 footNearX=-23 footFarX=23 footNearY=8 footFarY=8 moon=1 bend=12"
SLUNG = "axe=0"                                                    # both hands free, the axe on his back
SHOULDER = "armNear=-14 elbowNear=78 axeTurn=-128 axeGrip=.3"      # carried over the shoulder
UP = "axe=0 armFar=150 elbowFar=18 reachFar=1.15 armNear=-150 elbowNear=-18 reachNear=1.15 gripFar=.3 gripNear=.3 backNear=1"
FIST = "axe=0 armNear=16 elbowNear=100 armFar=-6 elbowFar=-108 frontFar=1 gripFar=1"   # knuckles together
POSES = {
 # faces
 "At ease": "", "Suspicious": "lid=.45 brow=.7 headTurn=5 gazeX=.6", "Grim smile": "smile=1.1 happy=.9 brow=.4", "Roaring": "open=1 brow=1 wide=.5 lid=0 headPitch=12", "Yawning": "lid=1 open=.9 worry=.5 headPitch=14", "Worn out": "lid=.62 worry=.9 headPitch=-16 smile=0 hair=8",
 # poses
 "Claude needs you": SLUNG + " headYaw=4 lean=8 bend=26 headPitch=-22 headY=9 brow=1 lid=.05 steam=1 dust=.7 lift=1 footNearX=-25 footNearY=9 footNearTurn=34 footFarX=18 armNear=-46 elbowNear=34 armFar=46 elbowFar=-34 gripFar=1",
 "Charges the screen": SLUNG + " headYaw=0 bend=20 tall=.86 headPitch=-32 headY=16 brow=1 lid=.02 steam=1 dust=1 lift=1.4 footNearX=-13 footNearY=17 footNearTurn=16 footFarX=16 armNear=-58 elbowNear=60 armFar=40 elbowFar=-70 gripFar=1 open=.5",
 "Waits on the throne": SIT + " armNear=-42 elbowNear=44 axeGrip=.62 axeTurn=-3 armFar=34 elbowFar=-150 handFar=20 frontFar=1 gripFar=1 headTurn=9 headPitch=-10 lid=.34 lean=5 brow=.2",
 "Focus: whets the axe": SIT + " armNear=14 elbowNear=52 axeTurn=99 axeGrip=.42 armFar=24 elbowFar=-104 frontFar=1 gripFar=.9 whet=1 spark=.8 lean=6 bend=20 headPitch=-26 lid=.4 gazeY=.5",
 "Asleep on it": SIT + " armNear=-40 elbowNear=40 axeGrip=.62 axeTurn=-3 armFar=22 elbowFar=10 gripFar=.3 lid=1 headTurn=17 headPitch=-28 bend=26 lean=5 zed=1 headY=4",
 "All done": "armNear=-158 elbowNear=-10 reachNear=1.1 axeTurn=-196 axeGrip=.2 armFar=62 elbowFar=70 gripFar=1 open=1 brow=.8 lid=.04 headPitch=22 lift=.8 bend=-6 backNear=1 footNearX=-22 footFarX=22",
 "On guard": "armNear=2 elbowNear=52 axeTurn=122 axeGrip=.2 armFar=14 elbowFar=-36 frontFar=1 gripFar=1 lean=4 brow=.7 lid=.1 footNearX=-22 footFarX=22 hipY=54",
 "Chops": "lean=20 bend=18 armNear=52 elbowNear=8 axeTurn=74 axeGrip=.12 armFar=6 elbowFar=20 gripFar=1 brow=1 open=.6 lid=.05 headPitch=-14 footNearX=-22 footFarX=24 hipY=52",
 "Snorts and stamps": "lean=-4 footNearY=15 footNearX=-19 footNearTurn=10 brow=.9 lid=.04 steam=1 armFar=30 elbowFar=-24 gripFar=1 headPitch=-14",
 "Marches": SHOULDER + " lean=9 footNearX=-20 footFarX=18 footNearY=7 footNearTurn=28 knee=5 armFar=-16 elbowFar=26 gripFar=1 headYaw=40",
 "Holds up a note": "armFar=72 elbowFar=34 gripFar=.8 brow=.2 lid=.08 headPitch=-2 gazeX=.6",
 "Keeps a copied item": "axe=0 armNear=24 elbowNear=66 armFar=-2 elbowFar=-74 frontFar=1 gripNear=.7 gripFar=.7 lid=.3 headPitch=-18",
 "Thirsty": "lean=16 bend=30 headTurn=12 headPitch=-30 lid=.6 worry=.9 brow=-.2 open=.35 armNear=6 elbowNear=2 axeTurn=-4 axeGrip=.12 armFar=8 elbowFar=2 gripFar=.2 hair=8 hipY=53",
 "Looks right up": "headPitch=40 gazeY=-.6 lid=0", "Looks down": "headPitch=-34 gazeY=.8 lid=.35 bend=16", "Yawns": "armFar=118 elbowFar=44 gripFar=.9 lid=1 open=1 worry=.4 headPitch=20 lean=-5",
 # the hourly stretch
 "Neck, one side": FIST + " headTurn=-26 headX=-5 lid=.8", "Neck, other side": FIST + " headTurn=26 headX=5 lid=.8",
 "Back, side bend": UP + " lean=10 bend=36 headTurn=12 lid=.7 hipX=-4", "Back, other side": UP + " lean=-10 bend=-36 headTurn=-12 lid=.7 hipX=5",
 "Arms, across": "axe=0 armFar=-74 elbowFar=-6 frontFar=1 gripFar=.9 armNear=0 elbowNear=112 gripNear=.9 headYaw=48 lid=.6", "Arms, right up": UP + " tall=1.1 headPitch=20 open=.4",
}
FACES = ["At ease", "Suspicious", "Grim smile", "Roaring", "Yawning", "Worn out"]
STRETCH = ["Neck, one side", "Neck, other side", "Back, side bend", "Back, other side", "Arms, across", "Arms, right up"]
