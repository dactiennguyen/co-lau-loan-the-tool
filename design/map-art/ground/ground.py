"""Đất trải mảng lớn của M30, M31, M33, M34: python3.13 ground.py <30|31|33|34> <thư mục ra>
Thử vách khác mà không ghi đè: WALL=<ảnh> python3.13 ground.py ...
<map>/edge.png (dải mép trên nền xanh lá) + <map>/wall.png (vách đá) -> sheet.png (chép vào GameAssets/maps/20.png, 21.png, 24.png, 25.png)
và half.png (cả map dựng lại từ sheet, cỡ 0.5 như game). Nhà, cây, thang, bóng ô lấy từ <map>/base.png nếu có (M33, M34),
không thì từ tileset 768 px ở commit OLD.
Luật chọn ô phải khớp games/Assets/Games/Core/Map/MapGround.cs:
ô = BASE + thứ tự mã × 36 + (hàng % 3) × 12 + cột % 12 ; mã 20, 21, 22 coi như 19."""
import io,struct,subprocess,sys,os
from pathlib import Path
import numpy as np
from PIL import Image,ImageChops
from scipy import ndimage as nd
HERE=Path(__file__).resolve().parent; R=str(HERE.parents[2])+'/'; C=96; OLD='3de5e96c'
def box(n): i=n-1; return (i%8*C,i//8*C,i%8*C+C,i//8*C+C)
# cảnh mẫu: mọi mã đất ở cạnh đúng ô hàng xóm của nó
GRID=[[0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
      [0, 0, 0, 0, 10, 6, 6, 6, 6, 6, 13, 0, 0, 0],
      [0, 0, 0, 10, 11, 27, 19, 21, 20, 29, 12, 13, 0, 0],
      [0, 0, 10, 11, 0, 0, 27, 28, 29, 0, 0, 12, 6, 9],
      [4, 6, 11, 0, 0, 0, 0, 0, 0, 0, 0, 0, 27, 29],
      [27, 29, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
      [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
      [0, 0, 0, 0, 1, 2, 2, 2, 3, 0, 0, 0, 0, 0],
      [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0]]
mm,out=sys.argv[1:3]; os.makedirs(out,exist_ok=True); m='M'+mm
PW,PH,PER=12,3,20; CODES=(1,2,3,4,6,9,10,11,12,13,19,27,28,29,33,34,35); BASEOF={33:6,34:19,35:28}; ALIAS={20:19,21:19,22:19}
b=open(R+f'game-server/data/maps/{m}.bin','rb').read(); ts,far,near,rows,cols=struct.unpack_from('>5H',b,5)
code=np.frombuffer(b[15:15+rows*cols],np.uint8).reshape(rows,cols); tw,th=PW*C,PH*C
def cutline(d,L,Rr,wrap):
    if wrap: d=np.vstack([d,d,d])
    acc=d.copy(); acc[:,:L]=acc[:,Rr:]=1e18; pv=np.zeros(d.shape,int)
    for i in range(1,len(d)):
        e=np.pad(acc[i-1],1,constant_values=1e18); st=np.stack([e[:-2],e[1:-1],e[2:]]); g=st.argmin(0); pv[i]=g-1; acc[i]+=st.min(0)
    j=int(acc[-1].argmin()); cut=[j]; tot=acc[-1].min()
    for i in range(len(d)-1,0,-1): j+=pv[i][j]; cut.append(j)
    cut=np.array(cut[::-1]); return (cut[len(cut)//3:2*len(cut)//3] if wrap else cut),tot/len(d)
def seam(a,n,wrap,dark):
    O=a.shape[1]-n; x,y=a[:,n:n+O],a[:,:O]; d=((x-y)**2).sum(-1)
    if dark: d=d+25*(x.mean(-1)+y.mean(-1))                    # đường nối đi theo khe tối giữa các viên đá
    cut,t=cutline(d,12,O-12,wrap); w=np.clip((np.arange(O)[None]-cut[:,None])/3+.5,0,1)[...,None]
    r=a[:,:n].copy(); r[:,:O]=x*(1-w)+y*w; return r,t
# vách đá
W0=np.asarray(Image.open(os.environ.get('WALL') or HERE/mm/'wall.png').convert('RGB')).astype(float); best=None; O=330; OY=240
for y0 in range(0,1024-th-OY+1,40):
    for x0 in range(0,1536-tw-O+1,18):
        s,t1=seam(W0[y0:y0+th+OY:4,x0:x0+tw+O:4],tw//4,False,True); s,t2=seam(s.transpose(1,0,2),th//4,True,True)
        if best is None or t1+t2<best[0]: best=(t1+t2,x0,y0)
_,x0,y0=best; a,_=seam(W0[y0:y0+th+OY,x0:x0+tw+O],tw,False,True); a=seam(a.transpose(1,0,2),th,True,True)[0].transpose(1,0,2)
# dải mép: tách nền xanh lá
ei=Image.open(HERE/mm/'edge.png')
if ei.mode=='RGBA':                                  # M33: tone.py đã tách nền và chỉnh màu (rêu xanh hơn, tách nền xanh lá ở đây sẽ ăn mất)
    e=np.asarray(ei).astype(float); al=e[...,3]/255; e=e[...,:3]
else:
    e=np.asarray(ei.convert('RGB')).astype(float); g=e[...,1]-np.maximum(e[...,0],e[...,2])
    al=1-np.clip((g-12)/110,0,1); e[...,1]=np.where(g>0,np.maximum(e[...,0],e[...,2])+np.minimum(g,6),e[...,1])
solid=(al>.5).mean(1); y1=int(np.argmax(solid>.9)); E=np.dstack([e*al[...,None],al*255])[y1:y1+130]        # nhân trước alpha
bs=None
for x0 in range(0,1536-tw-200+1,23):
    s,t=seam(E[:,x0:x0+tw+200],tw,False,False)
    if bs is None or t<bs[0]: bs=(t,s)
E=bs[1]; D=len(E); ea=E[...,3:]/255; ec=E[...,:3]
p=np.concatenate([ea[...,0],np.zeros((70,tw))]); s1=nd.gaussian_filter(np.roll(p,11,0),(7,5),mode=('nearest','wrap'))
shade=1-.50*np.clip(s1,0,1)                                                                    # bóng mép đổ xuống vách
ea=np.concatenate([ea,np.zeros((70,tw,1))]); ec=np.concatenate([ec,np.zeros((70,tw,3))]); D+=70
# bóng dưới: thuỳ bo tròn theo viên đá, chu kỳ tw
# ở mỗi ranh giới ô luôn là giữa một thuỳ sâu 96, nên ô xiên 27/29 giáp ô thân 19 hay ô đáy 28 đều khớp
rng=np.random.default_rng(int(mm)); cn=np.zeros(tw)
def lobe(x,w,h):
    t=(np.arange(w)+.5)/w*2-1; cn[np.arange(x,x+w)%tw]=h-(5+w*.10)*np.abs(t)**3.2
hw=[int(v) for v in rng.integers(16,31,PW)]
LO=(64,92) if mm in ('33','34') else (82,94)            # M33 (30/12): đáy vách răng đều bị chê, thuỳ chênh sâu hơn
for q in range(PW):
    lobe(q*C-hw[q],2*hw[q],96.4); x,e=q*C+hw[q],(q+1)*C-hw[(q+1)%PW]; n=1 if e-x<52 else int(rng.integers(1,3)); k=x+int((e-x)*rng.uniform(.4,.6)) if n==2 else e
    lobe(x,k-x,rng.uniform(*LO))
    if n==2: lobe(k,e-k,rng.uniform(*LO))
gr=np.array(GRID); gr=np.where(np.isin(gr,(20,21,22)),19,gr); gh,gw=gr.shape
if (HERE/mm/'base.png').exists():                       # M33, M34: tileset 768 px do m33_ai.py / m34_ai.py dựng (out/24.png, 25.png), chép vào ground/<map>/base.png
    T=old=Image.open(HERE/mm/'base.png').convert('RGBA')
else:
    T=old=Image.open(io.BytesIO(subprocess.run(['git','-C',R,'show',f'{OLD}:games/Assets/GameAssets/maps/{ts}.png'],capture_output=True,check=True).stdout)).convert('RGBA')
S=np.zeros(((gh+2)*C,(gw+2)*C))
for r in range(gh):
    for c in range(gw):
        if gr[r,c]: S[(r+1)*C:(r+2)*C,(c+1)*C:(c+2)*C]=np.asarray(T.crop(box(int(gr[r,c]))).getchannel('A'))/255
where={1:(7,4),3:(7,8),2:(7,6),6:(1,7),9:(3,13),4:(4,0),10:(2,3),11:(2,4),13:(2,11),12:(2,10),19:(2,7),27:(2,5),28:(3,7),29:(2,9)}
n0=int(max(code.max(),37))
BASE=n0+1; total=n0+len(CODES)*tw*th//C//C; H=-(-total//PER); nb=lambda n:((n-1)%PER*C,(n-1)//PER*C)
if mm=='31':
    # 21/12: thông tro hết mũ tuyết (ai/m31/ash.png vẽ lại chỗ đó), ô 149–161 của tileset cũ
    ash=Image.open(HERE.parent/'ai/m31/ash.png').convert('RGBA'); q=149
    for i in range(16):
        if i in (11,12,15): continue
        old.paste(ash.crop((i%4*C,i//4*C,i%4*C+C,i//4*C+C)),box(q)[:2]); q+=1
def rails(im,ribbon=False):
    """Thang M31 vẽ lệch phải, thanh dọc phải bị mép ô xén mất (21/12): dời thanh trái về x 8–26, thanh phải là bản lật của nó, bậc nối giữa.
    Dải lụa đỏ ở đầu thang bên trái thanh thì bóp ngang cho rủ sát thanh."""
    if mm!='31': return im
    a=np.asarray(im); o=np.zeros_like(a); rail=a[:,23:42]; o[:,26:70]=a[:,44:88]; o[:,70:89]=rail[:,::-1]
    if ribbon:                                                    # dải lụa chỉ ở thanh trái: thanh phải lấy từ ô thân thang, cùng nhịp bậc
        body=np.asarray(old.crop(box(36)))[:,23:42]; o[40:,70:89]=body[40:,::-1]
        tail=im.crop((0,0,24,C)).resize((9,C),Image.LANCZOS); o[:,0:9]=np.asarray(tail)
    o[:,8:27]=np.where(rail[...,3:]>0,rail,o[:,8:27]); return Image.fromarray(o,'RGBA')
sh=Image.new('RGBA',(PER*C,H*C))
for n in range(1,n0+1):
    if n not in CODES and n not in ALIAS: sh.paste(rails(old.crop(box(n))) if n in (36,37) else old.crop(box(n)),nb(n))
o6=old.crop(box(6)); o33=old.crop(box(33)); d=ImageChops.difference(o33.convert('RGB'),o6.convert('RGB')).convert('L').point(lambda v:255 if v>6 else 0)
head=o33.copy(); head.putalpha(ImageChops.multiply(d,o33.getchannel('A'))); lad=rails(old.crop(box(36))); head=rails(head,True)
rimc=np.array({'31':[62,24,30.],'33':[52,46,40.],'34':[64,54,44.]}.get(mm,[30,34,92.])); yy=np.arange(C)[:,None]; xx=np.arange(C)
aa=lambda cv:np.clip(cv[None]-yy,0,1)
for pc in range(PW):
    A=S.copy(); cv=lambda q:cn[(q%PW)*C:(q%PW)*C+C]
    for k in (28,2,27,1,29,3):
        for r,c in np.argwhere(gr==k):
            q=pc+c-where[k][1]; v=cv(q); sl=(slice((r+1)*C,(r+2)*C),slice((c+1)*C,(c+2)*C)); o=S[sl]
            if k in (28,2): A[sl]=aa(v)
            else:
                u=np.clip((xx-60)/24,0,1) if k in (27,1) else np.clip((36-xx)/24,0,1)          # phía giáp ô 28/2 theo đường bo chung
                low=np.where(o>.5,yy+1,0).max(0); tgt=low*(1-u)+v*u; keep=np.where(yy<40,o,1); A[sl]=np.where(u[None]>0,keep*aa(tgt),o)
    sol=A>.5; run=np.zeros(A.shape,int)
    for y in range(1,len(A)): run[y]=np.where(sol[y],run[y-1]+1,0)
    dep=np.maximum(run-1,0); da=nd.distance_transform_edt(sol); bot=sol&~np.roll(sol,-1,0); db=nd.distance_transform_edt(~bot)
    for i,k in enumerate(CODES):
        bc=BASEOF.get(k,k); r,c=where[bc]; sl=(slice((r+1)*C,(r+2)*C),slice((c+1)*C,(c+2)*C)); dp=np.minimum(dep[sl],D-1); X=pc*C+xx[None].repeat(C,0)
        for pr in range(PH):
            t=a[pr*C:pr*C+C,pc*C:pc*C+C]*(1-np.clip(1-db[sl]/24,0,1)[...,None]*np.array({'31':[.34,.34,.30],'33':[.36,.32,.28],'34':[.32,.32,.30]}.get(mm,[.40,.34,.16])))*shade[dp,X][...,None]
            rw=np.clip(4-da[sl],0,1)[...,None]; t=t*(1-rw)+rimc*rw
            t=t*(1-ea[dp,X])+ec[dp,X]
            side=rw*(dep[sl]>5)[...,None]; t=t*(1-side)+rimc*side                                   # viền bên của đầu phiến đè lên mép
            x=Image.fromarray(np.dstack([t,A[sl]*255]).clip(0,255).round().astype('uint8'),'RGBA')
            if k!=bc: x.alpha_composite(head if k==33 else lad)
            sh.paste(x,nb(BASE+i*PW*PH+pr*PW+pc))
            if pr==pc==0:                                            # chỗ mã cũ: bản game chưa biết luật pha vẫn thấy đất
                for n in [k]+[q for q,v in ALIAS.items() if v==k]: sh.paste(x,nb(n))
sh.save(out+'/sheet.png',optimize=True)
im=Image.new('RGBA',(cols*C,rows*C),(200,220,240,255))
for k_,y in ((far,0),(near,1)):
    f=Image.open(R+f'games/Assets/GameAssets/maps/{k_}.png').convert('RGBA'); f=f.resize((f.width*2,f.height*2))
    for x in range(0,im.width,f.width): im.alpha_composite(f,(x,(im.height-f.height)*y))
for r in range(rows):
    for c in range(cols):
        v=int(code[r,c]); v=ALIAS.get(v,v)
        if not v: continue
        if v in CODES: v=BASE+CODES.index(v)*PW*PH+r%PH*PW+c%PW
        x,y=nb(v); im.alpha_composite(sh.crop((x,y,x+C,y+C)),(c*C,r*C))
im.resize((im.width//2,im.height//2),Image.LANCZOS).convert('RGB').save(out+'/half.png'); print(m,'BASE',BASE,'sheet',sh.size,[round(q) for q in best])
