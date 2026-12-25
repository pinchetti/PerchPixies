"""Films a scene for the build log. Usage: python tools/film.py scene out.gif [--strip out.png] [--painted]"""
import glob, os, subprocess, sys, tempfile
from PIL import Image
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
csc = r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if "--built" not in sys.argv:
    subprocess.check_call([csc, "/nologo", "/unsafe", "/optimize+", "/platform:x64", "/r:System.Web.Extensions.dll", r"/out:build\film.exe", r"tools\Film.cs", r"src\Shell\Character.cs", r"src\Shell\Painter.cs", r"src\Shell\Canvas.cs", r"src\Shell\Body.cs", r"src\Shell\Puppet.cs", r"src\Shell\Stage.cs", r"/recurse:src\Shell\CodeDrawn\*.cs", r"/recurse:src\Core\*.cs"])
d = tempfile.mkdtemp(); subprocess.check_call([r"build\film.exe", d, sys.argv[1], "2"] + (["painted"] if "--painted" in sys.argv else []))
f = [Image.open(p).convert("RGB") for p in sorted(glob.glob(d + "/*.png"))]
pal = Image.new("RGB", (f[0].width, f[0].height * 3)); [pal.paste(f[len(f) * i // 3], (0, f[0].height * i)) for i in range(3)]
pal = pal.quantize(128, dither=0); g = [i.quantize(palette=pal, dither=0) for i in f]
g[0].save(sys.argv[2], save_all=True, append_images=g[1:], duration=67, loop=0, optimize=False)
if "--strip" in sys.argv:
    n = 12; s = Image.new("RGB", (600 * 3, 214 * 4))
    for i in range(n): s.paste(f[min(len(f) - 1, len(f) * i // n)].resize((600, 214)), (i % 3 * 600, i // 3 * 214))
    s.save(sys.argv[sys.argv.index("--strip") + 1])
