#!/bin/bash
# Development helper: draws code-only poses. Usage: ./sketch.sh out.png columns scale "joint=value ..." ...
set -eo pipefail; cd "$(dirname "$0")/.."
MSYS_NO_PATHCONV=1 /c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe /nologo /optimize+ /r:System.Drawing.dll /r:System.Web.Extensions.dll /platform:x64 /out:build\\sketch.exe tools\\Sketch.cs src\\Core\\Mood.cs src\\Shell\\Character.cs src\\Shell\\Painter.cs src\\Shell\\Canvas.cs src\\Shell\\Body.cs src\\Shell\\Puppet.cs /recurse:src\\Shell\\CodeDrawn\\*.cs | { grep -v '^$' || true; }
build/sketch.exe "$@"
