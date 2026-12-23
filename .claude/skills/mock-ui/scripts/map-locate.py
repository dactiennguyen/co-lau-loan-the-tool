#!/usr/bin/env python3
# map-locate.py MAP_BIN SCREENSHOT  (run from the repo root with /usr/bin/python3; MAP_BIN = game-server/data/maps/M1.bin)
# Find where a game screenshot sits on a map: render layer 1 at k px per client unit, slide the screenshot (game area,
# scaled to the same units) over it, score = mean RGB difference where tiles are opaque. Prints best camera (client units).
# Then mock it: mock.sh OUT "world:M1+cx=<x>+cy=<y>" and compare.py. Check the result by eye: similar platforms on other
# rows can win (M8 a5.png matched row 15 instead of row 8); the M1 screenshots matched exactly. Scores ~25-30 = good.
import struct,sys
from PIL import Image, ImageChops, ImageStat
mapfile, shot = sys.argv[1], sys.argv[2]
M='games/Assets/GameAssets/maps/'
b=open(mapfile,'rb').read(); assert b[:5]==b'CLMP\x01', 'not a layout file (npm run export:maps)'
tileset,_,_,R,C=struct.unpack('>5H',b[5:15]); g={'tileset':tileset,'tiles':b[15:15+R*C]}; T=96
ts=Image.open(M+f"{g['tileset']}.png").convert('RGBA'); cols=ts.width//T
k=0.25; cell=48*k  # px per tile at this scale = 12
cell=int(cell)
full=Image.new('RGBA',(C*cell,R*cell),(0,0,0,0)); cache={}
for i,v in enumerate(g['tiles']):
    if not v: continue
    if v not in cache: c,r=(v-1)%cols,(v-1)//cols; cache[v]=ts.crop((c*T,r*T,c*T+T,r*T+T)).resize((cell,cell),Image.BILINEAR)
    full.alpha_composite(cache[v],((i%C)*cell,(i//C)*cell))
im=Image.open(shot).convert('RGB')
# game area: drop the black bar on the right
W=im.width
while W>0 and max(im.getpixel((W-1,y))[0]+im.getpixel((W-1,y))[1] for y in range(0,im.height,20))<30: W-=1
im=im.crop((0,0,W,im.height))
u=500/im.height  # client units per screenshot px
vw,vh=int(W*u*k),int(500*k)
small=im.resize((vw,vh),Image.BILINEAR)
# ignore HUD: top 22% and bottom-right button area by masking
hud=Image.new('L',(vw,vh),255)
from PIL import ImageDraw
d=ImageDraw.Draw(hud); d.rectangle([0,0,vw,int(vh*0.42)],fill=0); d.rectangle([int(vw*0.75),int(vh*0.7),vw,vh],fill=0); d.rectangle([0,int(vh*0.6),int(vw*0.27),vh],fill=0)
rgb=full.convert('RGB'); alpha=full.split()[3]
def score(x,y):
    a=alpha.crop((x,y,x+vw,y+vh)).point(lambda p:255 if p>200 else 0)
    m=ImageChops.multiply(a,hud)
    if ImageStat.Stat(m).mean[0]<40: return 999
    dif=ImageChops.difference(rgb.crop((x,y,x+vw,y+vh)),small)
    return sum(ImageStat.Stat(dif,m).mean)/3
best=(999,0,0)
maxx,maxy=full.width-vw,full.height-vh
for y in range(0,maxy+1,3):
    for x in range(0,maxx+1,3):
        s=score(x,y)
        if s<best[0]: best=(s,x,y)
s,bx,by=best
for y in range(max(0,by-3),min(maxy,by+3)+1):
    for x in range(max(0,bx-3),min(maxx,bx+3)+1):
        s2=score(x,y)
        if s2<best[0]: best=(s2,x,y)
s,bx,by=best
print(f"{shot}: camera x={bx/k:.0f} y={by/k:.0f} (client units), score {s:.1f}, view {W*u:.0f}x500, map {C*48}x{R*48}")
