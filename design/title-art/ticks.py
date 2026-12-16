"""ticks.py OUT.png TICK:N ...: single ticks of packed titles, doubled, on a plain ground."""
import sys
from PIL import Image
from cut import H
from refs import frames
p=[]
for a in sys.argv[2:]:
    k,n=map(int,a.split(':')); f=frames(n,H/'out/sheet')[0][k]; p.append(f.resize((f.width*2,f.height*2),Image.LANCZOS))
h=max(q.height for q in p); c=2 if len(p)<5 else 3
b=Image.new('RGB',(600*c,h*-(-len(p)//c)),(84,104,88))
for i,q in enumerate(p): b.paste(q,(i%c*600,i//c*h+h-q.height),q)
b.save(sys.argv[1])
