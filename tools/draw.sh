#!/bin/bash
# Development helper: builds the picture tool and draws clips. Usage: ./draw.sh out.png columns scale pixel|painted clip[@time[:gx,gy]] ...
set -eo pipefail; cd "$(dirname "$0")/.."
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
python art-source/make_character.py && MSYS_NO_PATHCONV=1 $CSC /nologo /optimize+ /r:System.Web.Extensions.dll /r:System.Drawing.dll /platform:x64 /out:bin\\draw.exe tools\\Draw.cs src\\Core\\Mood.cs src\\Shell\\Character.cs src\\Shell\\Painter.cs src\\Shell\\Canvas.cs src\\Shell\\Body.cs src\\Shell\\Puppet.cs /recurse:src\\Shell\\CodeDrawn\\*.cs | { grep -v '^$' || true; }
bin/draw.exe "$@"
