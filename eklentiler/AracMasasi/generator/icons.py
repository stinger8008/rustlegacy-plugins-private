import numpy as np, sys, math
from PIL import Image, ImageDraw, ImageFilter
out=sys.argv[1]; S=512
def key():
    im=Image.new("RGBA",(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
    brass=(176,138,62,255); dark=(96,70,28,255)
    # bow: a rounded head with a hole, rubber-capped like a car key
    d.rounded_rectangle((60,150,230,330),radius=60,fill=(30,30,32,255),outline=(10,10,10,255),width=8)
    d.ellipse((95,210,145,260),fill=(0,0,0,0))
    # blade
    d.rectangle((225,210,450,270),fill=brass,outline=dark,width=6)
    for x in range(260,440,36): d.polygon([(x,270),(x+18,300),(x+36,270)],fill=brass,outline=dark)
    d.line((240,240,440,240),fill=dark,width=5)
    # ring
    d.ellipse((20,90,120,190),outline=(150,150,155,255),width=12)
    return im.rotate(28,resample=Image.BICUBIC)
def pick():
    im=Image.new("RGBA",(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
    wire=(150,150,158,255); rust=(120,70,35,255)
    # two bent wires and a cloth-taped handle
    d.line([(90,330),(330,330),(400,300),(430,250)],fill=wire,width=16,joint="curve")
    d.line([(90,370),(360,370),(420,370)],fill=rust,width=14)
    d.line([(420,370),(420,345)],fill=rust,width=14)
    d.rounded_rectangle((60,300,200,400),radius=18,fill=(120,104,80,255),outline=(60,50,38,255),width=6)
    for x in range(75,200,22): d.line((x,300,x-12,400),fill=(90,76,58,255),width=5)
    return im.rotate(20,resample=Image.BICUBIC)
for name,fn in (("vehicle_key",key),("handmade_lockpick",pick)):
    im=fn(); sh=im.split()[3].filter(ImageFilter.GaussianBlur(6))
    base=Image.new("RGBA",(S,S),(0,0,0,0)); base.putalpha(sh.point(lambda v:int(v*0.5)))
    base=Image.alpha_composite(base,im)
    base.resize((128,128),Image.LANCZOS).save(f"{out}/{name}.png")
