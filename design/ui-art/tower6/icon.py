import sys
from pathlib import Path
from PIL import Image, ImageFilter, ImageChops
T=str(Path(__file__).resolve().parents[3]/'games/Assets/GameAssets/ui/tower')+'/'
def go(fl,kx):
    ims=[Image.open(T+f'floor_{n}.png').convert('RGBA') for n in fl]
    LAP=24; W=ims[0].width
    # mỗi tầng rộng dần: ép ngang theo bậc
    H=sum(i.height-LAP for i in ims)+LAP; c=Image.new('RGBA',(W,H)); y=H
    pos=[]
    y=0
    for i in ims: pos.append(y); y+=i.height-LAP
    n=len(ims)
    for k in range(n-1,-1,-1):
        im=ims[k]; bb=im.getbbox(); im=im.crop((bb[0],0,bb[2],im.height)); w=int(W*(.52+.48*k/(n-1)))
        im=im.resize((w,im.height),Image.LANCZOS); c.alpha_composite(im,((W-w)//2,pos[k]))
    c=c.crop(c.getbbox()); w=int(c.width*kx); c=c.resize((w,c.height),Image.LANCZOS)
    s=72/max(c.size); c=c.convert('RGBa').resize((round(c.width*s),round(c.height*s)),Image.LANCZOS).convert('RGBA')
    o=Image.new('RGBA',(88,88)); o.alpha_composite(c,((88-c.width)//2,(88-c.height)//2)); return o
outs=[go((12,7,5,1),.42)]
G=str(Path(__file__).resolve().parents[3]/'games/Assets/GameAssets/ui')+'/'
outs[0].save(G+'npc_tower.png')
