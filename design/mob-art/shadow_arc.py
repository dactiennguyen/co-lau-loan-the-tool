"""Đo elip bóng Codex vẽ ở từng ô, ghi `ai/<quái>/shadow_ells.json` cho `mob_build.cut(ells=…)` (21/12).
Chạy: python3.13 shadow_arc.py <quái> [<quái> …]    (cần numpy; vài giây mỗi con)
Dò theo cung dưới của bóng: ngay trong cung là điểm tối, ngay ngoài là nền hồng. Quần đen, lưỡi đao tối, đuôi vằn không khớp cung này
nên không bị nhận nhầm như `fit_shadow`. Lượt 2 (`refit`) kéo về bề ngang, độ dày, đáy chung của cả tấm.
Điểm < 1,1 ghi null (ô đó đi đường cũ). Ô nào bóng Codex vẽ nghiêng thì sửa tay số trong file: [tâm x, tâm y, bán kính x, y], đơn vị tấm
bố cục, gốc ở góc ô."""
import json,sys,os
from pathlib import Path
import numpy as np
from PIL import Image
from concurrent.futures import ProcessPoolExecutor
A=str(Path(__file__).resolve().parent/'ai')+'/'
def cells(k,w):
    p=A+f'{k}/codex_{w}.png'
    for v in('fit','nan'):
        q=A+f'{k}/codex_{w}_{v}.png'
        if os.path.exists(q): p=q;break
    L=json.load(open(A+f'{k}/{w}_lay.json'));im=Image.open(p).convert('RGB');f=im.width/L['size'][0]
    im=np.asarray(im.resize((im.width,round(L['size'][1]*f)),Image.BILINEAR)).astype(int)   # Codex trả tấm co dọc 1-2 % (Cốt Binh): nắn cho hai chiều cùng tỉ lệ
    for i,c in enumerate(L['cells']):
        x,y,cw,ch=[round(v*f) for v in c['cell']]; bx,by,bw,bh=[round(v*f) for v in c['box']]
        yield i,f,(x,y),(bx,by,bw,bh),im[y:y+ch,x:x+cw]
def fit(a,f):
    H,W=a.shape[:2];mx=a.max(-1);bg=(np.minimum(a[...,0],a[...,2])-a[...,1]>120)
    dark=(mx<78);t=np.linspace(np.pi*.04,np.pi*.96,60);co,si=np.cos(t),np.sin(t)
    # ung vien: diem day = diem toi co nen ngay duoi
    best=(-1,None);ys,xs=np.where(dark[:-6]&bg[6:]&bg[5:-1]);
    if len(ys)==0:return best
    rng=np.random.default_rng(1)
    def score(cx,cy,rx,ry):
        xi=cx+(rx-1.5)*co;yi=cy+(ry-1.5)*si;xo=cx+(rx+3.5)*co;yo=cy+(ry+3.5)*si
        g=lambda m,x,y:m[np.clip(y.round().astype(int),0,H-1),np.clip(x.round().astype(int),0,W-1)]
        s=(g(dark,xi,yi)&g(bg,xo,yo)).mean()
        fill=g(dark,cx+rx*.8*co,cy+ry*.6*si).mean()
        return s+.25*fill+.0006*rx/f
    lo=np.percentile(ys,60)
    for bot in range(int(max(ys.min(),H*.35)),int(ys.max())+3,3):
        row=xs[np.abs(ys-bot)<=2]
        if len(row)<4:continue
        for cx in np.linspace(row.min()-20*f,row.max()+20*f,24):
            for rx in np.arange(22,110,7)*f:
                for ry in np.array([4,6,8,10.5])*f:
                    v=score(cx,bot-ry,rx,ry)
                    if v>best[0]:best=(v,(cx,bot-ry,rx,ry))
    v,e=best
    if e is None: return best
    for st in(4,2,1,.6):
        for _ in range(250):
            q=(e[0]+rng.normal(0,st),e[1]+rng.normal(0,st*.6),max(8,e[2]+rng.normal(0,st)),max(2.5*f,e[3]+rng.normal(0,st*.4)))
            u=score(*q)
            if u>v:v,e=u,q
    return v,e
def job(kw):
    k,w=kw;out=[]
    for i,f,o,b,a in cells(k,w):
        v,e=fit(a,f);out.append((i,round(float(v),2),None if e is None else [round(float(q)/f,1) for q in e]))
    return k,w,out
def refit(a,f,base,med,oy,starts):
    H,W=a.shape[:2];mx=a.max(-1);bg=(np.minimum(a[...,0],a[...,2])-a[...,1]>120);dark=(mx<88)
    t=np.linspace(np.pi*.03,np.pi*.97,64);co,si=np.cos(t),np.sin(t)
    g=lambda m,x,y:m[np.clip(y.round().astype(int),0,H-1),np.clip(x.round().astype(int),0,W-1)]
    tt=np.linspace(0,2*np.pi,48,endpoint=False);u,v_=np.cos(tt),np.sin(tt)
    mr,my,mb=med
    def sc(e):
        cx,cy,rx,ry=e
        if ry<2*f or ry>rx*.32: return -9
        s=(g(dark,cx+(rx-1.6)*co,cy+(ry-1.6)*si)&g(bg,cx+(rx+3)*co,cy+(ry+3)*si)).mean()
        full=1-g(bg,cx+(rx-1.5)*u,cy+(ry-1.5)*v_).mean()           # ca vong elip khong duoc thua nen
        out=g(bg,cx+(rx+3)*np.array([1,-1]),np.array([cy,cy])).mean()
        return s+.5*full+.12*out-.45*max(0,abs(rx-mr)/mr-.05)-.0035*abs(ry-my)/f-.012*max(0,abs(cy+ry-oy-mb)-4*f)/f
    rng=np.random.default_rng(2);best=(-9,None)
    for e0 in starts:
        for rx in(mr*.85,mr,mr*1.15):
            for dx in np.linspace(-.6,.6,9)*mr:
                for bot in(e0[1]+e0[3],oy+mb,oy+mb-4*f,oy+mb+4*f):
                    e=(e0[0]+dx,bot-my,rx,my);v=sc(e)
                    if v>best[0]:best=(v,e)
    v,e=best
    for st in(6,3,1.5,.7):
        for _ in range(500):
            q=(e[0]+rng.normal(0,st),e[1]+rng.normal(0,st*.5),e[2]+rng.normal(0,st),e[3]+rng.normal(0,st*.5));w=sc(q)
            if w>v:v,e=w,q
    return v,e
def job2(x):
    k,w,o=x;C=list(cells(k,w));f=C[0][1];ok=[(c,e) for c,(_,v,e) in zip(C,o) if e and v>1.15]
    if len(ok)<3: return k,w,[(i,0,None) for i,_,_ in o]
    mr=np.median([e[2] for _,e in ok])*f;my=np.median([e[3] for _,e in ok])*f
    # nua tren: do day that = lay phan vi cao (dot 1 hay chon elip det)
    mr=max(mr,np.percentile([e[2] for _,e in ok],70)*f);my=max(my,np.percentile([e[3] for _,e in ok],75)*f)
    B=lambda c:c[3][1]+c[3][3]-c[2][1];mb=np.median([(e[1]+e[3])*f-B(c) for c,e in ok]);r=[]
    mc=np.median([e[0]*f-(c[3][0]+c[3][2]/2-c[2][0]) for c,e in ok])
    for c,(i,v,e) in zip(C,o):
        cc=c[3][0]+c[3][2]/2-c[2][0]+mc;st=[(cc,B(c)+mb-my,mr,my)]
        if e: st.append(tuple(q*f for q in e))
        v,e=refit(c[4],f,None,(mr,my,mb),B(c),st);r.append((i,round(float(v),2),None if e is None else [round(float(q)/f,1) for q in e]))
    return k,w,r

if __name__=='__main__':
    ks=sys.argv[1:];jobs=[(k,w) for k in ks for w in('battle','walk')]
    with ProcessPoolExecutor(6) as ex: R=list(ex.map(job2,ex.map(job,jobs)))
    for k in ks:
        d={w:[e if v>=1.1 else None for _,v,e in o] for kk,w,o in R if kk==k}
        json.dump(d,open(A+f'{k}/shadow_ells.json','w'))
        for kk,w,o in R:
            if kk==k: print(k,w,' '.join(str(v) for _,v,_ in o))
