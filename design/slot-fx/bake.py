"""Viền ô đồ +17…+20: dựng 48 khung mỗi cấp, gộp thành một tấm 8 × 6 ô cho `Resources/SlotBlaze/<cấp>.png`.

    python3.13 design/slot-fx/bake.py [cấp ...]

Đơn vị là điểm stage: ô món 48, vùng vẽ 72 (lề 12 cho lửa và sét), ảnh 2 điểm ảnh / đơn vị. Cách vẽ và bảng cấp:
docs/app/hud-windows.md#viền-17-20-của-bản-làm-lại.
"""
import math, random, sys
from multiprocessing import Pool
from pathlib import Path
import numpy as np
from PIL import Image
OUT=Path(__file__).resolve().parents[2]/'games/Assets/Games/Resources/SlotBlaze'
C=72; S=2; SS=3; COLS=8; N=C*S*SS; K=S*SS; STEPS=48
yy,xx=np.mgrid[0:N,0:N]; X=(xx+.5)/K-C/2; Y=(yy+.5)/K-C/2
def rbox(x,y,h,r):
    qx=np.abs(x)-h+r; qy=np.abs(y)-h+r
    return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
def ss(a,b,v): t=np.clip((v-a)/(b-a),0,1); return t*t*(3-2*t)
def ramp(v,stops):
    p=[s[0] for s in stops]; return np.stack([np.interp(v,p,[s[1][i] for s in stops]) for i in range(len(stops[0][1]))],-1)
def hx(s,a=255): return tuple(int(s[i:i+2],16) for i in (0,2,4))+(a,)
def premul_down(a):
    a=a.astype('float32'); al=a[...,3:]/255; b=np.concatenate([a[...,:3]*al,a[...,3:]],-1)
    b=b.reshape(C*S,SS,C*S,SS,4).mean((1,3)); al=np.maximum(b[...,3:]/255,1e-4)
    return np.concatenate([np.clip(b[...,:3]/al,0,255),b[...,3:]],-1)
D0=rbox(X,Y,24,5.5)                      # âm là bên trong khung
# khung
FR={ 'fire':[(0,hx('4a0508')),(.10,hx('8c0d0c')),(.30,hx('e8330c')),(.52,hx('ff7a12')),(.66,hx('ffc93c')),(.80,hx('fff3b8')),(.92,hx('ffd25a')),(1,hx('a83208'))],
     'gold':[(0,hx('4d2003')),(.10,hx('8f4a06')),(.26,hx('e08a08')),(.46,hx('ffc01e')),(.66,hx('ffe680')),(.80,hx('ffffff')),(.92,hx('ffe27a')),(1,hx('9a5206'))]}
def frame(kind,w=4.2):
    v=np.clip(-D0/w,0,1); c=ramp(v,FR[kind]).astype('float32')
    lit=1+.16*np.clip(-(X+Y)/48,-1,1); c[...,:3]=np.clip(c[...,:3]*lit[...,None],0,255)
    a=ss(.18,-.18,D0)*ss(-w-.25,-w+.25,D0); c[...,3]=255*a
    return c
def corner_caps(kind,gem):
    """Bốn góc bọc vàng; gem: thêm viên ngọc tím ở mỗi góc."""
    out=np.zeros((N,N,4),'float32'); ax,ay=24-np.abs(X),24-np.abs(Y)   # 0 ở mép ngoài, dương vào trong
    u=np.minimum(ax,ay); l=np.maximum(ax,ay)
    th=5.0*np.clip(1-l/11.5,0,1)**.7                                   # dày ở góc, thuôn dần
    d=np.maximum(u-th, np.maximum(-1.3-u, rbox(X,Y,25.3,6.2)))
    a=ss(.2,-.2,d); e=np.clip(-d/1.5,0,1)
    c=ramp(e,[(0,hx('3d1402')),(.38,hx('7a3604')),(.62,hx('f09a10')),(1,hx('ffcb32'))])
    hl=ss(1.2,.2,np.abs(u-.9))*ss(13,3,l); c[...,:3]+= (255-c[...,:3])*(hl*.6)[...,None]
    c[...,3]=255*a; out=c
    if gem:
        gx,gy=np.abs(X)-22.4,np.abs(Y)-22.4; r=np.hypot(gx,gy)
        rr=np.abs(gx)+np.abs(gy); dg=rr*.74+r*.26-3.5
        rim=ss(.2,-.2,dg-.95); o=ramp(np.clip(-(dg-.95)/.95,0,1),[(0,hx('5a2503')),(.5,hx('ffcf3f')),(1,hx('fff3b0'))]); out=over(out,o,rim)
        sx,sy=X-np.sign(X)*22.4,Y-np.sign(Y)*22.4; shade=np.clip(.5-(sx*.5+sy)/5.5,0,1)
        o=ramp(shade,[(0,hx('4a0fa0')),(.4,hx('9a2cf0')),(.7,hx('d98bff')),(1,hx('ffffff'))]); out=over(out,o,ss(.2,-.2,dg))
    return out
def over(dst,src,a):
    a=np.clip(a,0,1)[...,None]; da=dst[...,3:]/255; oa=a+da*(1-a)
    rgb=(src[...,:3]*a+dst[...,:3]*da*(1-a))/np.maximum(oa,1e-4)
    return np.concatenate([rgb,oa*255],-1)
# quầng
def glow(col,out,inn,power):
    a=np.where(D0>0,np.exp(-(np.maximum(D0,0)/out)**1.5),0)+np.where(D0<-3.6,np.exp(-(np.maximum(-3.6-D0,0)/inn)**1.3)*.55,0)+((D0<=0)&(D0>=-3.6))*1.
    o=np.zeros((N,N,4),'float32'); o[...,:3]=col[:3]; o[...,3]=255*np.clip(a*power,0,1); return o
# lửa: nhiễu tuần hoàn theo t nên khung cuối nối khung đầu
def pnoise(n,seed):
    r=np.random.default_rng(seed); g=r.random((n,n))
    def f(x,y):
        xi=np.floor(x).astype(int); yi=np.floor(y).astype(int); fx=x-xi; fy=y-yi; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
        a=g[yi%n,xi%n]; b=g[yi%n,(xi+1)%n]; c=g[(yi+1)%n,xi%n]; d=g[(yi+1)%n,(xi+1)%n]
        return (a*(1-fx)+b*fx)*(1-fy)+(c*(1-fx)+d*fx)*fy
    return f
n1,n2=pnoise(8,3),pnoise(16,5)
def fire(t,cols,top,side,inner):
    """t 0…1 là một vòng. Lưỡi lửa cao ở cạnh trên, rìa nhỏ ở hai bên, lửa thấp ở đáy trong ô."""
    xs=X+1.1*np.sin(2*np.pi*(Y/13+t*2))*np.clip((-Y-22)/8,0,1)
    def tong(x,y,sc,sp):        # 0…1, lưỡi nhọn
        a=n1(x/sc+3,y/(sc*2.6)+t*8*sp); b=n2(x/(sc*.5)+9,y/(sc*1.5)+t*16*sp); return np.clip((a*.68+b*.32-.2)/.6,0,1)
    def edge(v):                # mép khung bo góc tại toạ độ v dọc cạnh
        k=np.clip(np.abs(v)-18.5,0,5.5); return 18.5+np.sqrt(np.maximum(5.5**2-k**2,0))-.8
    def lick(d,h,w): return np.where((d>-1.2)&w,1-np.clip(d,0,99)/np.maximum(h,.05),0)
    e=np.zeros_like(X)
    h=(1.0+top*tong(xs,Y,4.4,1)**1.35)*(.25+.75*ss(24.3,19,np.abs(xs)))
    e=np.maximum(e,lick(-Y-edge(xs),h,np.abs(xs)<24))
    h=(.7+side*tong(Y*.8+np.sign(X)*7,Y+3*np.abs(X),5,1)**1.2)*ss(24.5,19,np.abs(Y))
    e=np.maximum(e,lick(np.abs(X)-edge(Y),h,np.abs(Y)<24))
    h=(.5+side*.5*tong(X*.9,Y*0+2,5,1))*ss(24.5,18,np.abs(X))
    e=np.maximum(e,lick(Y-edge(X),h,np.abs(X)<24))
    ib=20.6-Y; h=(.8+inner*tong(xs*1.05+5,Y,4.6,1)**1.5)*ss(20.5,15,np.abs(X))
    e=np.maximum(e,np.where((ib>-1)&(np.abs(X)<20.5),1-np.clip(ib,0,99)/np.maximum(h,.05),0))
    e=np.clip(e,0,1); c=ramp(e,cols); c[...,3]=255*ss(0,.14,e)*np.interp(e,[0,.3,1],[.55,.9,1]); return c
RED=[(0,hx('c4140a')),(.22,hx('ee3a0c')),(.45,hx('ff7a14')),(.7,hx('ffc236')),(1,hx('fff4c0'))]
GOLD=[(0,hx('e0480a')),(.2,hx('ff8412')),(.45,hx('ffbe2a')),(.7,hx('ffe77a')),(1,hx('ffffff'))]
# chu vi và vệt sáng
def peri(s):
    s%=1; L=45.; p=s*4; k=int(p); f=(p-k)*L-L/2; r=22.5
    return [(f,-r),(r,f),(-f,r),(-r,-f)][k]
def streak(s,col,core,length,width):
    g=np.zeros((N,N),'float32'); w=np.zeros((N,N),'float32'); n=110
    for i in range(n):
        q=1-i/(n-1); x,y=peri(s-length*i/(n-1)); R=width*(.35+.65*q)
        d2=(X-x)**2+(Y-y)**2
        g=np.maximum(g,q**1.6*np.exp(-d2/(2*(R*1.5)**2))); w=np.maximum(w,q**1.2*np.exp(-d2/(2*(R*.55)**2)))
    c=np.zeros((N,N,4),'float32'); c[...,:3]=np.array(col[:3])*(1-w[...,None])+np.array(core[:3])*w[...,None]; c[...,3]=255*np.clip(g*.85+w,0,1); return c
def star(cx,cy,R,col,a=1,th=.42):
    dx,dy=np.abs(X-cx),np.abs(Y-cy); v=np.clip(1-((dx/R)**.55+(dy/R)**.55),0,1); core=ss(0,.16,v); gl=np.exp(-(dx**2+dy**2)/(2*(R*.32)**2))
    c=np.zeros((N,N,4),'float32'); c[...,:3]=np.array(col[:3])*(1-core[...,None])+255*core[...,None]; c[...,3]=255*np.clip(core+gl*.6,0,1)*a; return c
# sét tím
def seg_dist(x0,y0,x1,y1):
    vx,vy=x1-x0,y1-y0; t=np.clip(((X-x0)*vx+(Y-y0)*vy)/(vx*vx+vy*vy+1e-6),0,1); return np.hypot(X-x0-t*vx,Y-y0-t*vy)
def bolt_paths(r,ln,reach):
    """Tia bám khung: đi dọc chu vi, giật ra ngoài, có nhánh."""
    s=r.random(); n=r.randint(5,7); d=r.choice((-1,1))*ln/n; pts=[]
    for i in range(n+1):
        x,y=peri(s+d*i); m=max(abs(x),abs(y)); o=(r.uniform(-.3,1)*reach*math.sin(math.pi*i/n)) + (r.uniform(-1,1)*.8)
        if abs(x)>abs(y): x+=math.copysign(o,x)
        else: y+=math.copysign(o,y)
        pts.append((x,y))
    P=[(pts,1.)]
    for _ in range(r.choice((1,1,2))):
        x,y=pts[r.randint(1,n-1)]; a=math.atan2(y,x)+r.uniform(-.9,.9); l=r.uniform(2.5,5.0); b=[(x,y)]
        for j in range(3): a+=r.uniform(-.8,.8); x+=math.cos(a)*l/3; y+=math.sin(a)*l/3; b.append((x,y))
        P.append((b,.6))
    return P
def bolts(paths,a):
    core=np.zeros((N,N),'float32'); gl=np.zeros((N,N),'float32')
    for pts,w in paths:
        L=len(pts)-1
        for i in range(L):
            d=seg_dist(*pts[i],*pts[i+1]); tp=w*(1-.45*abs(2*(i+.5)/L-1))
            core=np.maximum(core,ss(.62*tp+.28,.62*tp-.1,d)); gl=np.maximum(gl,np.exp(-(d/(1.9*w+.3))**1.5)*.8)
    c=np.zeros((N,N,4),'float32'); v=core[...,None]; c[...,:3]=np.array(hx('9b2bff')[:3])*(1-v)+np.array(hx('fbeaff')[:3])*v; c[...,3]=255*np.clip(core+gl,0,1)*a; return c
def schedule(seed,count,life,ln,reach):
    r=random.Random(seed); ev=[]
    for i in range(count):
        st=(i*STEPS/count+r.uniform(-1,1)); ev.append((int(st)%STEPS,life,[bolt_paths(random.Random(seed*97+i*7+(j//2)),ln,reach) for j in range(life)]))
    return ev
TIER={
 17:dict(frame='fire',fire=RED,top=9,side=3,inner=7,glow=('ff3a0a',4.2,5,.62),comets=3,ccol='ffd98a',caps=None,run=0,ev=(0,)),
 18:dict(frame='fire',fire=RED,top=10,side=3.4,inner=8,glow=('ff4a0c',4.8,6,.72),comets=2,ccol='ffd98a',caps='gold',run=1,ev=(0,)),
 19:dict(frame='gold',fire=GOLD,top=10,side=3.4,inner=8,glow=('ffa414',5,6,.75),comets=2,ccol='fff3c0',caps='gold',run=1,ev=(19,9,6,.13,3.6)),
 20:dict(frame='gold',fire=GOLD,top=11.5,side=4,inner=9,glow=('ffb01e',4.2,7,.95),comets=2,ccol='fff3c0',caps='gem',run=2,ev=(20,36,6,.17,6)),
}
def lay(a): return Image.fromarray(np.clip(premul_down(a),0,255).astype('uint8'),'RGBA')
def build(p):
    t=TIER[p]; fr=lay(frame(t['frame'])); g=lay(glow(hx(t['glow'][0]),*t['glow'][1:])); cap=lay(corner_caps('gold',t['caps']=='gem')) if t['caps'] else None
    if p==20:
        v=glow(hx('8a2cff'),5.2,3,.8); v[...,3]*=(D0>-1)*ss(11,6,D0); b=Image.new('RGBA',g.size); b.alpha_composite(lay(v)); b.alpha_composite(g); g=b
    fires=[lay(fire(i/24,t['fire'],t['top'],t['side'],t['inner'])) for i in range(24)]
    ev=schedule(*t['ev']) if t['ev'][0] else []
    out=[]
    for s in range(STEPS):
        im=Image.new('RGBA',(C*S,C*S)); pul=.82+.18*math.sin(2*math.pi*s/(24 if p==20 else 48))
        q=g.copy(); q.putalpha(g.getchannel('A').point(lambda v:int(v*pul))); im.alpha_composite(q)
        im.alpha_composite(fires[s%24]); im.alpha_composite(fr)
        if cap and t['caps']!='gem': im.alpha_composite(cap)
        for i in range(t['comets']): im.alpha_composite(lay(streak(s/STEPS+i/t['comets'],hx(t['ccol']),(255,255,255),.11,.8)))
        for i in range(t['run']):
            d=1 if i==0 else -1; h=(d*s/STEPS+.25*(1+i*2)+ (0.02))%1
            a=streak(h if d>0 else (1-((s/STEPS+.4)%1)),hx('ffcf4a'),(255,255,255),.26*d,1.5); im.alpha_composite(lay(a))
            x,y=peri(h if d>0 else (1-((s/STEPS+.4)%1))); im.alpha_composite(lay(star(x,y,7.5,hx('ffe9a0'))))
        if cap and t['caps']=='gem':
            im.alpha_composite(cap)
            for j,(x,y) in enumerate(((-22.4,-22.4),(22.4,-22.4),(22.4,22.4),(-22.4,22.4))):
                v=max(0,math.sin(2*math.pi*(s/24-j/4)))**3
                if v>.05: im.alpha_composite(lay(star(x-1,y-1,5.5*(.5+.5*v),hx('e6b0ff'),v)))
        for st,life,ps in ev:
            j=(s-st)%STEPS
            if j<life: im.alpha_composite(lay(bolts(ps[j],[1,1,.8,1,.85,.5][j%6])))
        out.append(im)
    return out
# Ảnh mờ hẳn ở mép vùng vẽ, không thì quầng lộ cạnh vuông.
EDGE=np.clip((C*S/2-np.maximum(*np.abs(np.mgrid[0:C*S,0:C*S]+.5-C*S/2)))/4,0,1)
def bake(p):
    z=C*S; W=Image.new('RGBA',(COLS*z,STEPS//COLS*z))
    for i,im in enumerate(build(p)):
        a=np.asarray(im).copy(); a[...,3]=(a[...,3]*EDGE).astype('uint8'); W.paste(Image.fromarray(a,'RGBA'),(i%COLS*z,i//COLS*z))
    OUT.mkdir(parents=True,exist_ok=True); W.save(OUT/f'{p}.png',optimize=True)
if __name__=='__main__':
    with Pool(4) as pool: pool.map(bake,[int(a) for a in sys.argv[1:]] or sorted(TIER))
