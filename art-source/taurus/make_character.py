"""Writes characters/taurus/character.json from the poses and clips. Usage: python make_character.py"""
import json, os, sys
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); from clips import clips; from poses import EASE
out = os.path.join(H, "..", "..", "characters", "taurus"); os.makedirs(out, exist_ok=True)
json.dump(dict(name="Taurus", drawnBy="taurus", unit=3, canvas=[400, 344], ground=[200, 312], height=150, grow=1.25, tip=168, outline="#120b0a", lid="#553c32", lidPainted="#553c32", palette=["#000000", "#ffffff"], ease=EASE,
               idles=["idle_look", "idle_shoulder", "idle_edge", "idle_chop", "idle_knuckles", "idle_stomp", "idle_guard", "idle_sit", "idle_roar", "idle_flex", "idle_twirl", "idle_squats"], stunt="charge", restless=1.8, mouth=[36, -74], crown=-128, handNear=[0, 0], handFar=[0, 0], parts=[], clips=clips), open(os.path.join(out, "character.json"), "w"), indent=1)
