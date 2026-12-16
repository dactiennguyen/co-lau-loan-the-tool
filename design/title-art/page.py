"""page.py [arena]: out/xem.html (arena: only its four, out/xem-dau-truong.html), the new titles playing next to originals: over a phone screenshot at real size, big, slow, and their parts."""
import base64, io, sys
from pathlib import Path
from PIL import Image
from cut import art
from refs import GA, fx
H = Path(__file__).resolve().parent
NEW = [(9400, 'Chúa Tể Luyện Ngục'), (9401, 'Chiến Thần Bất Bại'), (9402, 'Diệt Quỷ Sư'), (9403, 'Độc Cô Cầu Bại'), (9404, 'Đại Gia Anh Hùng'),
       (9405, 'Phú Khả Địch Quốc'), (9406, 'Phục Hổ Anh Hùng'), (9407, 'Thợ Săn Ma Thú'), (9408, 'Nhất Thống Giang Sơn'), (9409, 'Minh Chủ Võ Lâm'),
       (9410, 'Thần Rèn'), (9411, 'Thiên Công Bảo Khí')]
SPARE = [('diet_quy_b', 'Diệt Quỷ Sư'), ('doc_co_a', 'Độc Cô Cầu Bại'), ('dai_gia_a', 'Đại Gia Anh Hùng'), ('phu_kha_a', 'Phú Khả Địch Quốc'),
         ('phuc_ho_b', 'Phục Hổ Anh Hùng'), ('tho_san_b', 'Thợ Săn Ma Thú'), ('nhat_thong_a', 'Nhất Thống Giang Sơn'), ('minh_chu_b', 'Minh Chủ Võ Lâm'),
         ('than_ren_b', 'Thần Rèn'), ('thien_cong_b', 'Thiên Công Bảo Khí')]
OLD = [(9264, 'Bá Chủ Hồng Giang (gốc)'), (9288, 'Vô địch Đấu trường (gốc)')]

ARENA = [(9412, 'Đấu Trường Vô Song (hạng 1)'), (9413, 'Đấu Trường Á Quân (hạng 2)'), (9414, 'Đấu Trường Quý Quân (hạng 3)'), (9415, 'Dũng Sĩ Lôi Đài (hạng 4–10)')]
PAGE = 'xem.html'
if sys.argv[1:] == ['arena']:
    NEW, SPARE, PAGE = ARENA, [], 'xem-dau-truong.html'
    OLD = [(9288, 'Vô địch Đấu trường (gốc)'), (9291, 'Võ sĩ Lôi Đài (gốc)')]
else:
    NEW += ARENA


def uri(pic, kind='WEBP', **kw):
    b = io.BytesIO()
    pic.save(b, kind, **kw)
    return f'data:image/{kind.lower()};base64,' + base64.b64encode(b.getvalue()).decode()


def sheet(n, folder=GA):
    """The packed sheet and its ticks: the page places the pieces itself, as the game does."""
    cells, (w, h), steps, ticks, hold = fx(Path(folder) / f'{n}.fx.bytes')
    return dict(src=uri(Image.open(Path(folder) / f'{n}.png').convert('RGBA'), lossless=True), cells=cells, steps=steps, ticks=ticks,
                n=len(ticks), ms=max(1, hold) * 40, w=w, h=h)


def scene():
    """The phone screenshot without its title, left by still.py."""
    return uri(Image.open(H / 'out/_scene.png'), quality=92)


def spare(job):
    """The second design of an emblem, its objects on a plain ground."""
    from cut import objects
    full = Image.open(art(job))
    o = Image.new('RGB', full.size, (84, 104, 88))
    for x, y, p in objects(art(job), 600, places=True):
        o.paste(p, (x, y), p)
    return uri(o.resize((480, 320), Image.LANCZOS), quality=88)


def parts(n):
    return uri(Image.open(H / f'out/sheet/{n}.png'), lossless=True)


if __name__ == '__main__':
    import json
    data = {n: sheet(n, H / 'out/sheet') | dict(name=t) for n, t in NEW} | {n: sheet(n) | dict(name=t) for n, t in OLD}
    html = '''<!doctype html><html lang="vi"><meta charset="utf-8"><title>Danh hiệu mới: xem chạy thật</title>
<style>
body{margin:0;background:#20262c;color:#eef2f5;font:16px/1.5 -apple-system,"Segoe UI",sans-serif}
main{max-width:1360px;margin:auto;padding:24px}h1{font-size:24px;margin:0 0 4px}h2{font-size:18px;margin:32px 0 10px}
.bar{position:sticky;top:0;background:#20262c;padding:10px 0;display:flex;gap:8px;flex-wrap:wrap;align-items:center;z-index:2}
button{font:inherit;color:inherit;background:#343d46;border:1px solid #55616c;border-radius:8px;padding:6px 14px;cursor:pointer}
button[aria-pressed=true]{background:#2f6fd6;border-color:#2f6fd6}
.row{display:flex;gap:16px;flex-wrap:wrap}.card{border-radius:10px;overflow:hidden;background:#2b333b}.card p{margin:0;padding:8px 12px}
.card canvas,.card img{display:block}summary{cursor:pointer;padding:6px 0}.parts{max-width:100%;background:#54685a;border-radius:10px}small{color:#a9b6c1}
</style><main><h1>Danh hiệu mới, xem chạy thật</h1><small>Trong game mỗi nhịp 40 ms. Bản gốc 80 ms.</small>
<div class="bar"><button data-s="1" aria-pressed="true">Đúng tốc độ</button><button data-s="4" aria-pressed="false">Chậm 4 lần</button>
<button data-s="0" aria-pressed="false">Dừng</button><button id="step">Từng nhịp ›</button>
<button data-b="#54685a" aria-pressed="true">Nền vừa</button><button data-b="#241a2a" aria-pressed="false">Nền tối</button><button data-b="#dfe9ee" aria-pressed="false">Nền sáng</button></div>
<h2>Trên đầu nhân vật</h2><div class="row" id="scene"></div>
<h2>Phóng to</h2><div class="row" id="big"></div>
@SPARE@
<h2>Các mảnh đã tách riêng</h2><small>Code ghép các mảnh này thành chuyển động.</small>
@PARTS@
</main><script>
const D=@DATA@,BG=new Image();BG.src="@SCENE@";
const still=new URLSearchParams(location.search).get('t');let t=(still||0)*40,speed=still?0:1,back='#54685a',last=performance.now();
const im={};for(const k in D){const p=im[k]=new Image();p.onload=()=>p.ready=1;p.onerror=()=>document.title='lỗi ảnh '+k;p.src=D[k].src}
const list=[],eye=new IntersectionObserver(e=>e.forEach(x=>x.target.seen=x.isIntersecting),{rootMargin:'100px'});
function card(host,name,w,h,draw){const c=document.createElement('div');c.className='card';const v=document.createElement('canvas');
 v.width=w;v.height=h;v.style.width=w/2+'px';c.append(v);const p=document.createElement('p');p.textContent=name;c.append(p);document.getElementById(host).append(c);v.seen=false;eye.observe(v);list.push(()=>v.seen&&draw(v.getContext('2d')))}
const now={};
function pic(k){const d=D[k],i=Math.floor(t/d.ms)%d.n;let c=now[k];if(!c){c=now[k]=document.createElement('canvas');c.width=d.w;c.height=d.h;c.tick=-1}
 if(c.tick!==i&&im[k].ready){c.tick=i;const g=c.getContext('2d');g.clearRect(0,0,d.w,d.h);
  for(const [f,x,y] of d.steps[d.ticks[i]]){const [sx,sy,w,h]=d.cells[f];g.drawImage(im[k],sx,sy,w,h,x,y,w,h)}}return c}
function put(g,k,x,y,z){const d=D[k];g.imageSmoothingQuality='high';g.drawImage(pic(k),x-d.w*z/2,y-d.h*z,d.w*z,d.h*z)}
const ids=@IDS@;for(const k of ids)card('scene',D[k].name,496,792,g=>{g.save();g.scale(.8,.8);g.save();g.translate(0,111);g.scale(1,-1);g.drawImage(BG,30,0,310,111,0,0,620,222);g.restore();g.drawImage(BG,30,0,310,440,0,110,620,880);put(g,k,304,474,1.82);g.restore()});
for(const k of ids)card('big',D[k].name,840,700,g=>{g.fillStyle=back;g.fillRect(0,0,840,700);put(g,k,420,690,2.7)});
const all=()=>list.forEach(f=>f());
function loop(n){t+=speed?(n-last)/speed:0;last=n;all();requestAnimationFrame(loop)}requestAnimationFrame(loop);
const mark=(q,b)=>document.querySelectorAll(q).forEach(x=>x.setAttribute('aria-pressed',x===b));
document.querySelectorAll('[data-s]').forEach(b=>b.onclick=()=>{speed=+b.dataset.s;mark('[data-s]',b)});
document.querySelectorAll('[data-b]').forEach(b=>b.onclick=()=>{back=b.dataset.b;mark('[data-b]',b)});
document.getElementById('step').onclick=()=>{speed=0;mark('[data-s]',document.querySelector('[data-s="0"]'));t=(Math.floor(t/40)+1)*40};
</script></html>'''
    html = html.replace('@DATA@', json.dumps({str(k): v for k, v in data.items()})).replace('@SCENE@', scene())
    html = html.replace('@PARTS@', ''.join(f'<details><summary>{t}</summary><img class="parts" alt="{t}: các mảnh" src="{parts(n)}"></details>' for n, t in NEW))
    html = html.replace('@IDS@', json.dumps([n for n, _ in NEW + OLD]))
    spare_ = ''.join(f'<div class="card"><img width="320" alt="{t}, hình thứ hai" src="{spare(j)}"><p>{t}</p></div>' for j, t in SPARE if art(j).exists())
    html = html.replace('@SPARE@', spare_ and f'<h2>Hình thứ hai của mỗi danh hiệu, chưa dùng</h2><small>Thích hình nào hơn thì đổi sang được.</small><div class="row">{spare_}</div>')
    (H / 'out' / PAGE).write_text(html)
    print((H / 'out' / PAGE).stat().st_size // 1024, 'KB')
