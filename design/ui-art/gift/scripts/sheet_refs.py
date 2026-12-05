import sys
from PIL import Image, ImageDraw
X1=sys.argv[4] if len(sys.argv)>4 else '/Volumes/D/TEST/co-lau-loan-the/games/Assets/GameAssets/ui/x1/'
names=sys.argv[2].split(',')
sc=int(sys.argv[3]) if len(sys.argv)>3 else 3
ims=[Image.open(X1+n+'.png').convert('RGBA') for n in names]
ims=[i.resize((i.width*sc,i.height*sc),Image.NEAREST) for i in ims]
W=min(2400,max(i.width for i in ims)+20)
# simple flow layout
x=y=10; rowh=0; pos=[]
for i in ims:
    if x+i.width>W and x>10: x=10; y+=rowh+30; rowh=0
    pos.append((x,y)); x+=i.width+20; rowh=max(rowh,i.height)
H=y+rowh+30
out=Image.new('RGBA',(max(W,x),H),(40,48,64,255)); d=ImageDraw.Draw(out)
for (px,py),i,n in zip(pos,ims,names):
    out.alpha_composite(i,(px,py+16)); d.text((px,py),n,fill='white')
out.save(sys.argv[1])
