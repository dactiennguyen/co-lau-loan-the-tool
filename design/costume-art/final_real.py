"""final_real.py: ảnh tĩnh cỡ thật (dpi 144) trên ảnh điện thoại p79: 2 cải trang gốc + 3 bộ mới, mỗi bộ đứng/chạy/chém/thế đánh.
Ảnh có tên nhân vật thật trên p79: không commit."""
from PIL import Image, ImageDraw
from cmeta import *
S=[('goc',140200,None),('goc',140300,None),('pirate',140700,'ai/pirate_c_s/pose/out/'),('ninja',140800,'ai/ninja_c_s/pose/out/'),('samurai',140900,'ai/samurai_c_s/pose/out/')]
AS=[(0,0),(1,1),(2,1),(2,2),(6,1)]
bg=Image.open('/Volumes/D/TEST/co-lau-loan-the/captures/arena-2026-12-05/p79.png').convert('RGBA')
W=60+len(S)*len(AS)*150; out=Image.new('RGBA',(W,360))
x0=0
while x0<W: out.alpha_composite(bg.crop((40,420,2360,780)),(x0,0)); x0+=2320
d=ImageDraw.Draw(out); x=30
for lab,n,dd in S:
    m=meta(n,dd and f'{dd}{n+99}.meta.bytes'); im=Image.open(f'{dd}{n}.png' if dd else SRC/f'{n}.dat.png').convert('RGBA')
    for a,s in AS:
        fi,dx,dy=m['acts'][a][s]; c=Image.new('RGBA',(300,330)); c.alpha_composite(frame_img(im,m['frames'][fi]),(dx+60,dy+120))
        c=c.resize((324,356),Image.LANCZOS); out.alpha_composite(c,(x-60,255-round(272*1.08)))
        x+=150
    d.text((x-330,330),lab,fill='yellow')
out.convert('RGB').save('final_real.png',dpi=(144,144)); print(out.size)
