"""preview.py: bảng 10 động tác (hàng trên Tiên Kiếm, hàng dưới Đại Đao Yển Nguyệt) + GIF đứng/chạy/chém, nhân vật nam 101.
Khung smear có sheet/trail_<i>.png (vệt đã vẽ) thì dán vệt dưới bút."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw
import compose as C
body = [99000, 60300, 95100, 75200]
fr, acts, _, _ = C.meta(89100)
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
W = {i: Image.open(f'sheet/frame_{i}.png') for i in off}
for i in (3, 4):
    t = Path(f'sheet/trail_{i}.png')
    if t.exists():
        tr = Image.open(t).convert('RGBA'); base = Image.new('RGBA', tr.size); base.alpha_composite(tr)
        bx, by = off[i]; base.alpha_composite(W[i], (bx, by)) if bx >= 0 and by >= 0 else None
        W[i] = base; off[i] = [0, 0]
def new(a, s):
    f, dx, dy = acts[a][min(s, len(acts[a]) - 1)]
    im = C.compose(body, a, s, 1)
    im.alpha_composite(W[f], (dx + C.M + off[f][0], dy + C.M + off[f][1]))
    return im
def old(a, s): return C.compose(body + [89100], a, s, 1)
poses = [(a, s) for a in range(10) for s in range(len(acts[a]))]
cw, ch = old(0, 0).size
for part, ps in enumerate((poses[:15], poses[15:])):
    B = Image.new('RGB', (cw * len(ps), ch * 2 + 16), (214, 214, 214)); d = ImageDraw.Draw(B)
    for c, (a, s) in enumerate(ps):
        o, n = old(a, s), new(a, s)
        B.paste(o, (c * cw, 16), o); B.paste(n, (c * cw, 16 + ch), n); d.text((c * cw + 6, 2), f'{a}.{s}', fill=0)
    B = B.resize((B.width * 2, B.height * 2), Image.LANCZOS); B.save(f'all_{part + 1}.png')
ticks = {0: [10, 8], 1: [3] * 6, 2: [2, 2, 2, 3]}
frames, durs = [], []
for a, tk in ticks.items():
    for rep in range(3 if a else 2):
        for s, t in enumerate(tk):
            F = Image.new('RGB', (cw * 2, ch), (214, 214, 214))
            o, n = old(a, s), new(a, s); F.paste(o, (0, 0), o); F.paste(n, (cw, 0), n)
            frames.append(F.resize((cw * 4, ch * 2), Image.LANCZOS)); durs.append(t * 40)
frames[0].save('anim.gif', save_all=True, append_images=frames[1:], duration=durs, loop=0)
print('all_1.png all_2.png anim.gif')
