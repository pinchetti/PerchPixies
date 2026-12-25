"""Virgo's poses: only what differs from standing at ease (see src/Shell/CodeDrawn/Joints.cs)."""
SIT = "hipY=27 footNearX=19 footFarX=25 lean=7 bend=16 moon=1"
UP = "armFar=140 elbowFar=34 reachFar=1.55 armNear=-140 elbowNear=-34 reachNear=1.55 gripFar=0 gripNear=0 backNear=1"
POSES = {
 # faces
 "at ease": "", "curious": "wide=.8 brow=.6 smile=.2 open=.12 lid=0 headTurn=6 gazeX=.5", "pleased": "lid=1 smile=.8", "delighted": "happy=1 open=.75 smile=1 brow=.5 blush=1", "yawning": "lid=1 open=.95 smile=-.1 brow=.6 headPitch=10", "tired": "lid=.58 smile=-.7 worry=.7 brow=-.1 headPitch=-8 blush=.1",
 # poses
 "Glad to see you": "armFar=112 elbowFar=30 reachFar=1.1 gripFar=0 armNear=-22 elbowNear=70 happy=1 open=.6 smile=1 headTurn=5",
 "Claude needs you": "armFar=128 elbowFar=34 reachFar=1.25 gripFar=0 star=0 armNear=-24 elbowNear=88 gripNear=.5 wide=.7 brow=.6 open=.3 smile=.8 spark=1",
 "All done": "armFar=100 elbowFar=28 armNear=-100 elbowNear=-28 gripFar=0 gripNear=0 halo=1 happy=1 smile=1 spark=1",
 "Checks the list": "armNear=28 elbowNear=80 armFar=38 elbowFar=56 frontFar=1 scroll=1 quill=1 tick=1 headPitch=-14 lid=.35 gazeX=.6 gazeY=.4",
 "Dusts with wheat": "armNear=48 elbowNear=48 handNear=10 wheat=1 gripNear=.9 armFar=-6 elbowFar=-46 lean=6 bend=8 lid=.3 headPitch=-8 smile=.7",
 "Polishes a star": "armFar=44 elbowFar=82 frontFar=1 star=1 armNear=34 elbowNear=70 headPitch=-10 lid=.42 smile=.6 gazeX=.5",
 "Sits in the moon": SIT + " armNear=32 elbowNear=126 gripNear=.9 armFar=34 elbowFar=30 lid=.3 headTurn=8 headPitch=-4",
 "Asleep": SIT + " armNear=34 elbowNear=132 gripNear=.9 armFar=34 elbowFar=30 lid=1 headTurn=17 headPitch=-12 zed=1 bend=26 smile=.3",
 "Focus time": SIT + " armFar=52 elbowFar=36 frontFar=1 scroll=1 armNear=36 elbowNear=78 quill=1 lid=.45 headPitch=-16 gazeX=.5",
 "Keeps a copied item": "armNear=24 elbowNear=104 armFar=-4 elbowFar=-96 frontFar=1 gripNear=.7 gripFar=.7 lid=1 smile=.8 headPitch=-8",
 "Thirsty": "hair=6 lean=6 bend=22 headTurn=10 headPitch=-16 lid=.6 smile=-.8 worry=.8 armNear=4 elbowNear=4 armFar=12 elbowFar=-2 blush=.1",
 "Looks right up": "headPitch=44 gazeY=-.6 lid=0 brow=.5 open=.15 smile=.3 armNear=-24",
 "Looks down": "headPitch=-28 gazeY=.8 lid=.5 bend=10",
 "Walks": "lean=5 footNearX=-14 footFarX=16 footNearY=4 footNearTurn=22 armNear=24 elbowNear=16 armFar=-18 elbowFar=14 hair=-12 gazeX=.5",
 "Yawns": "armNear=22 elbowNear=128 armFar=118 elbowFar=40 reachFar=1.2 gripFar=.8 lid=1 open=.95 smile=-.1 headPitch=12 lean=-3",
 # the hourly stretch
 "Neck, one side": "headTurn=-27 headX=-4 headY=2 armNear=-30 elbowNear=96 armFar=30 elbowFar=-96 lid=1 smile=.6",
 "Neck, other side": "headTurn=29 headX=5 headY=2 armNear=-30 elbowNear=96 armFar=30 elbowFar=-96 lid=1 smile=.6",
 "Back, side bend": "lean=10 bend=36 " + UP + " headTurn=12 lid=1 smile=.7 hipX=-4",
 "Back, other side": "lean=-10 bend=-36 " + UP + " headTurn=-12 lid=1 smile=.7 hipX=5",
 "Arms, right up": UP + " tall=1.12 headPitch=16 happy=1 smile=.9 footNearY=0",
 "Arms, across": "armFar=-78 elbowFar=-8 frontFar=1 gripFar=0 armNear=-8 elbowNear=118 gripNear=.7 headYaw=46 headTurn=5 lid=1 smile=.8",
}
FACES = ["at ease", "curious", "pleased", "delighted", "yawning", "tired"]
STRETCH = ["Neck, one side", "Neck, other side", "Back, side bend", "Back, other side", "Arms, across", "Arms, right up"]
EASE = dict(rootSx=1, rootSy=1, hipY=50, tall=1, bend=4, headYaw=21, smile=.45, blush=.5, lid=.16, flare=1, armNear=-16, elbowNear=30, armFar=14, elbowFar=14, reachNear=1, reachFar=1, gripNear=.1, gripFar=.1, footNearX=-4, footFarX=6, behind=1, depth=1)
def read(s): return {k: float(v) for k, v in (p.split("=") for p in s.split())}
def mix(a, b, t):
    a, b = read(a), read(b); return " ".join(f"{k}={a.get(k, EASE.get(k, 0)) * (1 - t) + b.get(k, EASE.get(k, 0)) * t:.3f}" for k in sorted({*a, *b}))
