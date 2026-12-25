"""Side by side at full and taskbar size. Usage: py compare.py out.png a.png b.png"""
import sys
from PIL import Image, ImageDraw
out,*f=sys.argv[1:]
W=Image.new("RGB",(1600,1000),"white"); d=ImageDraw.Draw(W); d.rectangle((0,800,1600,1000),fill="#20252b"); d.rectangle((0,955,1600,1000),fill="#3a4149")
for i,v in enumerate(f):
    im=Image.open(v).convert("RGB"); W.paste(im.resize((790,790)),(i*800+5,5))
    t=im.copy(); w,h=t.size
    for p in [(2,2),(w-3,2),(2,h-3),(w-3,h-3)]: ImageDraw.floodfill(t,p,(255,0,255),thresh=40)
    m=Image.new("L",t.size); m.putdata([0 if q==(255,0,255) else 255 for q in t.getdata()])
    c=im.copy(); c.putalpha(m); c=c.crop(m.getbbox()); c.thumbnail((180,140),Image.LANCZOS); W.paste(c,(i*800+320,957-c.height),c)
W.save(out)
