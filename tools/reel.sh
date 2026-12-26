#!/bin/bash
# Films a character's movements. Usage: ./reel.sh out.mp4 character pixels-per-unit fps clip:seconds[:left|:gaze|:drag] ...
set -eo pipefail; cd "$(dirname "$0")/.."; O=$1; shift
MSYS_NO_PATHCONV=1 /c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe /nologo /optimize+ /r:System.Web.Extensions.dll /r:System.Drawing.dll /platform:x64 /out:build\\reel.exe tools\\Reel.cs src\\Core\\Mood.cs src\\Shell\\Character.cs src\\Shell\\Painter.cs src\\Shell\\Canvas.cs src\\Shell\\Body.cs src\\Shell\\Puppet.cs /recurse:src\\Shell\\CodeDrawn\\*.cs | { grep -v '^$' || true; }
read W H <<< $(python -c "
import json,math,sys;c=json.load(open('characters/$1/character.json'));s=float('$2');k=math.ceil(s);print(*(math.ceil(round(x*s/k,6))*k//2*2 for x in c['canvas']))")
build/reel.exe "$@" | ffmpeg -y -loglevel error -f rawvideo -pix_fmt bgr0 -s ${W}x${H} -r $3 -i - -c:v libx264 -crf 17 -pix_fmt yuv420p "$O"
