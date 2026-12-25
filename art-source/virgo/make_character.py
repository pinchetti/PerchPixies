"""Writes characters/virgo/character.json from the poses and clips. Usage: python make_character.py"""
import json, os, sys
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H); from clips import clips
out = os.path.join(H, "..", "..", "characters", "virgo"); os.makedirs(out, exist_ok=True)
json.dump(dict(name="Virgo", drawnBy="virgo", unit=3, canvas=[320, 224], ground=[150, 214], height=148, grow=1.1, tip=172, outline="#4a2b20", lid="#a9694a", lidPainted="#a9694a", palette=["#000000", "#ffffff"],
               idles=["idle_look", "idle_dust", "idle_star", "idle_list", "idle_sway", "idle_sit"], mouth=[27, -82], crown=-134, handNear=[0, 0], handFar=[0, 0], parts=[], clips=clips), open(os.path.join(out, "character.json"), "w"), indent=1)
