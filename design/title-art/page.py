"""page.py: out/xem.html, the new titles playing next to originals: over a phone screenshot at real size, big, slow, and their parts."""
import base64, io
from pathlib import Path
from PIL import Image
from refs import frames
H = Path(__file__).resolve().parent
NEW = [(9400, 'Chúa Tể Luyện Ngục'), (9401, 'Chiến Thần Bất Bại')]
OLD = [(9264, 'Bá Chủ Hồng Giang (gốc)'), (9288, 'Vô địch Đấu trường (gốc)')]


def uri(pic, kind='WEBP', **kw):
    b = io.BytesIO()
    pic.save(b, kind, **kw)
    return f'data:image/{kind.lower()};base64,' + base64.b64encode(b.getvalue()).decode()


def strip(n, folder=None):
    """All ticks side by side in rows of 12."""
    f, ms = frames(n, *([folder] if folder else []))
    w, h = f[0].size
    o = Image.new('RGBA', (w * 12, h * -(-len(f) // 12)))
    for i, p in enumerate(f):
        o.paste(p, (i % 12 * w, i // 12 * h))
    return dict(src=uri(o, lossless=True), n=len(f), ms=ms, w=w, h=h)


def scene():
    """The phone screenshot without its title, left by still.py."""
    return uri(Image.open(H / 'out/_scene.png'), quality=92)


def parts(n):
    return uri(Image.open(H / f'out/sheet/{n}.png'), lossless=True)


if __name__ == '__main__':
    import json
    data = {n: strip(n, H / 'out/sheet') | dict(name=t) for n, t in NEW} | {n: strip(n) | dict(name=t) for n, t in OLD}
    html = '''<!doctype html><html lang="vi"><meta charset="utf-8"><title>Danh hiệu mới: xem chạy thật</title>
<style>
body{margin:0;background:#20262c;color:#eef2f5;font:16px/1.5 -apple-system,"Segoe UI",sans-serif}
main{max-width:1360px;margin:auto;padding:24px}h1{font-size:24px;margin:0 0 4px}h2{font-size:18px;margin:32px 0 10px}
.bar{position:sticky;top:0;background:#20262c;padding:10px 0;display:flex;gap:8px;flex-wrap:wrap;align-items:center;z-index:2}
button{font:inherit;color:inherit;background:#343d46;border:1px solid #55616c;border-radius:8px;padding:6px 14px;cursor:pointer}
button[aria-pressed=true]{background:#2f6fd6;border-color:#2f6fd6}
.row{display:flex;gap:16px;flex-wrap:wrap}.card{border-radius:10px;overflow:hidden;background:#2b333b}.card p{margin:0;padding:8px 12px}
.card canvas{display:block}.parts{max-width:100%;background:#54685a;border-radius:10px}small{color:#a9b6c1}
</style><main><h1>Danh hiệu mới, xem chạy thật</h1><small>Trong game mỗi nhịp 40 ms. Bản gốc 80 ms.</small>
<div class="bar"><button data-s="1" aria-pressed="true">Đúng tốc độ</button><button data-s="4" aria-pressed="false">Chậm 4 lần</button>
<button data-s="0" aria-pressed="false">Dừng</button><button id="step">Từng nhịp ›</button>
<button data-b="#54685a" aria-pressed="true">Nền vừa</button><button data-b="#241a2a" aria-pressed="false">Nền tối</button><button data-b="#dfe9ee" aria-pressed="false">Nền sáng</button></div>
<h2>Trên đầu nhân vật, đúng cỡ điện thoại</h2><div class="row" id="scene"></div>
<h2>Phóng to 2 lần</h2><div class="row" id="big"></div>
<h2>Các mảnh đã tách riêng</h2><small>Code ghép các mảnh này thành chuyển động.</small>
PARTS
</main><script>
const D=DATA,BG=new Image();BG.src="SCENE";
let t=0,speed=1,back='#54685a',last=performance.now();
const im={};for(const k in D){im[k]=new Image();im[k].src=D[k].src}
const list=[];
function card(host,name,w,h,draw){const c=document.createElement('div');c.className='card';const v=document.createElement('canvas');
 v.width=w;v.height=h;v.style.width=w/2+'px';c.append(v);const p=document.createElement('p');p.textContent=name;c.append(p);document.getElementById(host).append(c);list.push(()=>draw(v.getContext('2d')))}
function put(g,k,x,y,z){const d=D[k],i=Math.floor(t/d.ms)%d.n;g.imageSmoothingQuality='high';g.drawImage(im[k],i%12*d.w,Math.floor(i/12)*d.h,d.w,d.h,x-d.w*z/2,y-d.h*z,d.w*z,d.h*z)}
for(const k of [9400,9401,9264,9288])card('scene',D[k].name,620,990,g=>{g.drawImage(BG,30,0,310,495,0,0,620,990);put(g,k,304,364,1.82)});
for(const k of [9400,9401,9264,9288])card('big',D[k].name,1240,840,g=>{g.fillStyle=back;g.fillRect(0,0,1240,840);put(g,k,620,836,4)});
const all=()=>list.forEach(f=>f());
function loop(n){t+=speed?(n-last)/speed:0;last=n;all();requestAnimationFrame(loop)}requestAnimationFrame(loop);
const mark=(q,b)=>document.querySelectorAll(q).forEach(x=>x.setAttribute('aria-pressed',x===b));
document.querySelectorAll('[data-s]').forEach(b=>b.onclick=()=>{speed=+b.dataset.s;mark('[data-s]',b)});
document.querySelectorAll('[data-b]').forEach(b=>b.onclick=()=>{back=b.dataset.b;mark('[data-b]',b)});
document.getElementById('step').onclick=()=>{speed=0;mark('[data-s]',document.querySelector('[data-s="0"]'));t=(Math.floor(t/40)+1)*40};
</script></html>'''
    html = html.replace('DATA', json.dumps({str(k): v for k, v in data.items()})).replace('SCENE', scene())
    html = html.replace('PARTS', ''.join(f'<p>{t}</p><img class="parts" alt="{t}: các mảnh" src="{parts(n)}">' for n, t in NEW))
    (H / 'out/xem.html').write_text(html)
    print((H / 'out/xem.html').stat().st_size // 1024, 'KB')
