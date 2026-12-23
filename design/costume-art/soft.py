"""soft.py: tô mềm 3 tấm cải trang cho giống nét và màu của đồ gốc (chủ game 16/12: "nét và màu nhìn nhựa", "nét ngoài răng
cưa quá"). Ghi đè ai/<bộ>/pose/out/<tấm>.png, giữ cỡ khung và .meta. Làm lần lượt trên từng khung:
- bỏ vòng viền đen mà posesheet.py (outer_ring) thêm ngoài viền có sẵn; nét đổi sang nâu đen ấm như gốc
- màu: vàng chanh -> vàng kim, tím / hồng / chàm / đỏ bớt chói, da ấm hơn, tóc và vải đen ngả xanh than, lọn tóc nổi khối
- bóng: mỗi mảng kín có bóng mềm góc dưới phải, sáng nhẹ góc trên trái; màu bóng theo chất (da, đỏ, vàng, trắng, xanh)
- mép ngoài: vẽ lại đường bao ở cỡ x4, thu về cho mép gọn dưới 1 điểm, làm sắc nét trong: game lọc mượt thêm khi phóng
- cuối cùng warm(): nét gần đen sang nâu ấm, mép mềm nhẹ (chủ game chọn "bản A" 16/12 tối)
Chạy sau posesheet.py (tự gọi recolour.py, touch.py), trước icon.py và install.py. Tấm đã làm (md5 trong pose/out/soft.json) thì bỏ qua; muốn đổi số
thì dựng lại tấm bằng posesheet.py rồi chạy lại.
  /opt/homebrew/bin/python3.13 soft.py"""
import hashlib
import json
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
EDGE,CRISP,SHARP=1.0,2.2,1.8
WARM_BLUR,WARM_BELOW,WARM_LIFT=.5,70,(34,22,26)
LUM=np.array([.299,.587,.114])
def hsv(rgb):
    return np.asarray(Image.fromarray(rgb.clip(0,255).astype(np.uint8)).convert('RGB').convert('HSV')).astype(np.float32)/255
def bil(rgb,mask,R=3,ss=1.6,sr=38):
    out=np.zeros_like(rgb); w=np.zeros(mask.shape,np.float32)
    for dy in range(-R,R+1):
        for dx in range(-R,R+1):
            q=np.roll(rgb,(dy,dx),(0,1)); m=np.roll(mask,(dy,dx),(0,1))
            k=np.exp(-(dx*dx+dy*dy)/(2*ss*ss)-((q-rgb)**2).sum(-1)/(2*sr*sr))*m
            out+=q*k[...,None]; w+=k
    return np.where(w[...,None]>0,out/np.maximum(w,1e-6)[...,None],rgb)
def soft(im,peel=1,shade=.34,light=.16):
    P=8; im=im.convert('RGBA'); c=Image.new('RGBA',(im.width+2*P,im.height+2*P)); c.paste(im,(P,P))
    a=np.asarray(c).astype(np.float32); rgb=a[...,:3].copy(); al=a[...,3]
    solid=al>=128
    er=nd.binary_erosion(solid,nd.generate_binary_structure(2,1),iterations=peel) if peel else solid
    v=rgb.max(-1)/255
    H0=hsv(rgb); dyed=(H0[...,0]>.56)&(H0[...,0]<.95)&(H0[...,1]>.35)&(v>.2)  # vải chàm, tím sẫm: là mảng, không phải nét hay đen
    line=(v<.36)&er&~dyed
    # mảng tối thật (tóc, mũ đen) dày hơn nét
    thick=nd.binary_opening(line,np.ones((6,6)))
    thick=nd.binary_dilation(thick,iterations=2)&line
    edge=nd.distance_transform_edt(er)<=2.5
    soft_dk=er&(v<.56)&~dyed&((rgb.max(-1)-rgb.min(-1))<.48*rgb.max(-1))
    body=nd.binary_closing(nd.binary_propagation(thick,mask=thick|soft_dk),np.ones((5,5)))
    thick|=body&line&(v>.17)  # chỗ tối vừa giữa lọn tóc không phải nét
    ln=line&(~thick|edge); fill=er&~ln
    # màu
    H=hsv(rgb); h,s,vv=H[...,0]*360,H[...,1],H[...,2]
    h2=h.copy(); s2=s.copy(); v2=vv.copy()
    y=(h>44)&(h<75)&(s>.35); h2=np.where(y,46-(60-h)*.2,h2); s2=np.where(y,s*.78,s2)
    o=(h>15)&(h<=44)&(s>.6); s2=np.where(o,s*.86,s2)
    p=(h>260)&(h<310)&(s>.3); h2=np.where(p,h-12,h2); s2=np.where(p,s*.74,s2)
    m=(h>=310)&(h<352)&(s>.3); h2=np.where(m,h+10,h2); s2=np.where(m,s*.80,s2)
    b=(h>215)&(h<=260)&(s>.5); h2=np.where(b,h-12,h2); s2=np.where(b,s*.82,s2)
    r=((h<=15)|(h>=352))&(s>.5); s2=np.where(r,s*1.02,s2); v2=np.where(r,v2*.90,v2)
    sk=(h>18)&(h<42)&(s>.10)&(s<.45)&(vv>.85); h2=np.where(sk,h-5,h2); s2=np.where(sk,s*1.18+.03,s2)
    hs=np.dstack([(h2%360)/360,s2,v2]); rgb=np.asarray(Image.fromarray((hs*255).clip(0,255).astype(np.uint8),'HSV').convert('RGB')).astype(np.float32)
    H=hsv(rgb)
    # đen phẳng -> xanh than/nâu có khối
    soft_dk=fill&(vv<.56)&(s<.48)&~dyed  # chỗ sáng của lọn tóc, nếp vải đen nằm liền với mảng đen
    dk=nd.binary_propagation(thick&fill,mask=(thick&fill)|soft_dk)
    dk|=nd.binary_closing(dk,np.ones((9,9)))&fill&(vv<.60)&(s<.72)&~dyed  # lỗ ám nâu trong lọn tóc
    g=(rgb@LUM)/255; g=nd.gaussian_filter(g*dk,.7)/np.maximum(nd.gaussian_filter(dk.astype(np.float32),.7),.05)
    g=(g+(g-.17)*.9).clip(.08,.62)*255  # kéo giãn sáng tối có sẵn trong tranh: lọn tóc nổi, khung nào cũng ra như nhau
    ink=g[...,None]*np.array([.88,.90,1.22])+np.array([3,3,8])
    w=((.55-H[...,1])/.2).clip(0,1); w=np.where((H[...,0]<.14)&(H[...,1]<.72),1,w); w=(nd.gaussian_filter(w*dk,2)/np.maximum(nd.gaussian_filter(dk.astype(np.float32),2),.05))[...,None]  # vải chàm, tím, đỏ sẫm (rực hơn) giữ sắc riêng
    rgb=np.where(dk[...,None],ink*w+rgb*(1-w),rgb)
    rgb=np.where(fill[...,None],bil(rgb,fill.astype(np.float32)),rgb)
    # khối: bóng góc dưới phải, sáng góc trên trái theo từng mảng kín
    lab,n=nd.label(fill); sh=np.zeros(al.shape,np.float32); hl=sh.copy()
    for i,sl in enumerate(nd.find_objects(lab),1):
        mk=(lab[sl]==i)
        if mk.sum()<30: continue
        size=np.sqrt(mk.sum()); sg=float(np.clip(size*.11,1.5,6)); pad=int(sg*4)
        M=np.pad(mk.astype(np.float32),pad); G=nd.gaussian_filter(M,sg); d=sg*.9
        A=nd.shift(G,(-d,-d*.6),order=1); B=nd.shift(G,(d,d*.6),order=1)
        A=A[pad:-pad,pad:-pad]; B=B[pad:-pad,pad:-pad]
        sh[sl][mk]=np.clip((.95-A)/.75,0,1)[mk]; hl[sl][mk]=np.clip((.95-B)/.75,0,1)[mk]
    hl=np.clip(hl-sh,0,1)
    dl,dn=nd.label(dk); size=np.bincount(dl.ravel())[dl]; hl=np.where(dk,hl*((size-250)/400).clip(0,1),hl)  # khe đen nhỏ không có vệt sáng
    L=(rgb@LUM)/255
    tint=np.array([.93,.60,.55]) # bóng ngả đỏ nâu như gốc
    cool=(rgb[...,2]>rgb[...,0]+4)[...,None]; mul=np.where(cool,np.array([.62,.70,.88]),tint)
    HS=hsv(rgb); wh=((HS[...,1]<.14)&(HS[...,2]>.7))[...,None]; mul=np.where(wh,np.array([.72,.74,.86]),mul)
    rd=(((HS[...,0]<.04)|(HS[...,0]>.96))&(HS[...,1]>.55))[...,None]; mul=np.where(rd,np.array([.62,.35,.40]),mul)
    gd=((HS[...,0]>.09)&(HS[...,0]<.16)&(HS[...,1]>.45))[...,None]; mul=np.where(gd,np.array([.84,.60,.35]),mul)
    k=(sh*shade*1.6).clip(0,.75)[...,None]
    q=rgb*(1-k+k*mul*.95); k2=(hl*light)[...,None]*np.where(L[...,None]<.3,2.3,1)*np.where(rd,.5,1)
    q=q+(255-q)*k2
    rgb=np.where(fill[...,None],q,rgb)
    # nét: nâu đen, pha màu mảng kề
    idx=nd.distance_transform_edt(~(fill&~thick),return_distances=False,return_indices=True)
    near=nd.gaussian_filter(rgb,(1,1,0))[idx[0],idx[1]]
    base=np.array([18,6,6]); col=base*.85+near*.10
    t=((.36-v)/.16).clip(0,1)[...,None]
    rgb=np.where(ln[...,None],rgb*(1-t)+col*t,rgb)
    # mép mượt: vẽ lại đường bao ở cỡ x4 rồi thu về, thêm chuyển mềm như mép cải trang gốc
    Sx=4; big=nd.zoom(er.astype(np.float32),Sx,order=1,grid_mode=True,mode='nearest')
    big=(nd.gaussian_filter(big,EDGE*Sx)>=.5).astype(np.float32)
    cov=big.reshape(al.shape[0],Sx,al.shape[1],Sx).mean((1,3))
    cov=((cov-.5)*CRISP+.5).clip(0,1)*255  # chuyển mép gọn lại: game còn lọc mượt thêm một lần
    idx=nd.distance_transform_edt(~er,return_distances=False,return_indices=True)
    rgb=np.where(er[...,None],rgb,rgb[idx[0],idx[1]])
    # bù phần mềm đi do game lọc mượt khi phóng 1,08 lần; chặn theo màu 3×3 điểm quanh nó, không thì vàng kim thành vàng chanh
    lo,hi=nd.minimum_filter(rgb,(3,3,1)),nd.maximum_filter(rgb,(3,3,1))
    d=rgb-nd.gaussian_filter(rgb,(.8,.8,0)); room=np.where(d>0,hi-rgb,rgb-lo)/np.maximum(np.abs(d),1e-3)
    rgb=rgb+d*np.minimum(SHARP,room.min(-1))[...,None]  # cùng một mức cho ba kênh: không lệch màu ở mép nét
    o=Image.fromarray(np.dstack([rgb,cov]).clip(0,255).astype(np.uint8),'RGBA')
    return o.crop((P,P,P+im.width,P+im.height))


def edge(im,peel=1):
    """bộ vẽ bằng tplgrid.py (22/12): Codex đã vẽ theo cách tô của đồ gốc, nên chỉ bỏ vòng viền posesheet thêm và làm mượt
    đường bao như soft() (x4, EDGE, CRISP); không đổi màu, không tô bóng (đổi màu làm sắt xám ngả tím, giáp trắng ngả hồng)."""
    P=8; im=im.convert('RGBA'); c=Image.new('RGBA',(im.width+2*P,im.height+2*P)); c.paste(im,(P,P))
    a=np.asarray(c).astype(np.float32); rgb=a[...,:3].copy(); al=a[...,3]
    solid=al>=128
    er=nd.binary_erosion(solid,nd.generate_binary_structure(2,1),iterations=peel) if peel else solid
    Sx=4; big=nd.zoom(er.astype(np.float32),Sx,order=1,grid_mode=True,mode='nearest')
    big=(nd.gaussian_filter(big,EDGE*Sx)>=.5).astype(np.float32)
    cov=big.reshape(al.shape[0],Sx,al.shape[1],Sx).mean((1,3))
    cov=((cov-.5)*CRISP+.5).clip(0,1)*255
    idx=nd.distance_transform_edt(~er,return_distances=False,return_indices=True)
    rgb=np.where(er[...,None],rgb,rgb[idx[0],idx[1]])
    o=Image.fromarray(np.dstack([rgb,cov]).clip(0,255).astype(np.uint8),'RGBA')
    return o.crop((P,P,P+im.width,P+im.height))


def warm(im):
    """Nét gần đen -> nâu ấm, mép mềm nhẹ: cửa sổ PC nhỏ thu tấm còn ~0,66 lần, nét đen trên nền sáng lộ bậc thang."""
    P=4; c=Image.new('RGBA',(im.width+2*P,im.height+2*P)); c.paste(im,(P,P)); a=np.asarray(c).astype(np.float32).copy()
    a[...,:3]*=a[...,3:]/255  # nhân sẵn alpha: nền trong suốt không lẫn vào màu mép
    a=np.stack([nd.gaussian_filter(a[...,i],WARM_BLUR) for i in range(4)],-1); al=a[...,3:]/255
    a[...,:3]+=np.clip(1-(a[...,:3]@LUM)/WARM_BELOW,0,1)[...,None]*al*np.array(WARM_LIFT)
    a[...,:3]=np.where(al>1/255,a[...,:3]/np.maximum(al,1/255),0)
    return Image.fromarray(a.clip(0,255).round().astype(np.uint8),'RGBA').crop((P,P,P+im.width,P+im.height))


def demag(im):
    """Thợ Săn Rồng (22/12): khe giữa áo choàng đỏ và chân còn ám nền hồng (đỏ mâm xôi, sắc 0,75–0,95); bộ không có tím/hồng nào nên kéo
    về sắc đỏ áo choàng, giữ độ rực và độ sáng."""
    hsv=np.asarray(im.convert('RGB').convert('HSV')).copy(); h,s=hsv[...,0],hsv[...,1]
    m=(h>=191)&(h<=242)&(s>=102); h[m]=251
    o=Image.fromarray(hsv,'HSV').convert('RGB').convert('RGBA'); o.putalpha(im.getchannel('A')); return o


def md5(p): return hashlib.md5(p.read_bytes()).hexdigest()


def main():
    from cmeta import meta
    here = Path(__file__).resolve().parent
    import sys
    LIGHT = {'robot_6c', 'dragon_3'}
    NOMAG = {'dragon_3'}
    sets = {'pirate_c_s': 140700, 'ninja_c_s': 140800, 'samurai_c_s': 140900, 'robot_6c': 141000, 'dragon_3': 141100}
    for key, n in sets.items():
        if sys.argv[1:] and key not in sys.argv[1:]: continue
        out = here / 'ai' / key / 'pose/out'; png = out / f'{n}.png'; stamp = out / 'soft.json'
        if stamp.exists() and json.loads(stamp.read_text()).get('md5') == md5(png):
            print(key, n, 'đã làm'); continue
        m = meta(n, out / f'{n + 99}.meta.bytes'); im = Image.open(png).convert('RGBA')
        for x, y, w, h in m['frames']:
            if not (w and h): continue
            f = im.crop((x, y, x + w, y + h))
            if key in NOMAG: f = demag(f)
            im.paste(warm((edge if key in LIGHT else soft)(f)), (x, y))
        im.save(png); stamp.write_text(json.dumps({'md5': md5(png)}) + '\n'); print(key, n, 'xong')


if __name__ == '__main__': main()
