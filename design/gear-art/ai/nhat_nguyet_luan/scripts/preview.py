"""preview.py: bảng 10 động tác (hàng trên Vũ Phiến, hàng dưới Phán Quan Bút) + GIF đứng/chạy/chém, nhân vật nam 101.
Khung smear có sheet/trail_<i>.png (vệt đã vẽ) thì dán vệt dưới bút."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw
import compose as C
C.M = 120
body = [99000, 60300, 94300, 74300]
fr, acts, _, _ = C.meta(400300)
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
TOFF = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}   # vệt ném: góc mặt nạ trong toạ độ khung khuôn
def merge(tr, toff, w, woff):
    """vệt (góc toff) + vũ khí (góc woff) -> ảnh gộp + góc (toạ độ khung khuôn)."""
    x0, y0 = min(toff[0], woff[0]), min(toff[1], woff[1])
    W = max(toff[0] + tr.width, woff[0] + w.width) - x0; H = max(toff[1] + tr.height, woff[1] + w.height) - y0
    c = Image.new('RGBA', (W, H)); c.alpha_composite(tr, (toff[0] - x0, toff[1] - y0)); c.alpha_composite(w, (woff[0] - x0, woff[1] - y0))
    bb = c.getbbox(); return c.crop(bb), [x0 + bb[0], y0 + bb[1]]
W = {i: Image.open(f'sheet/frame_{i}.png') for i in off}
for i in (3, 4):
    t = Path(f'sheet/trail_{i}.png')
    if t.exists():
        W[i], off[i] = merge(Image.open(t).convert('RGBA'), TOFF[i], W[i], off[i])
def new(a, s):
    f, dx, dy = acts[a][min(s, len(acts[a]) - 1)]
    im = C.compose(body, a, s, 1)
    im.alpha_composite(W[f], (dx + C.M + off[f][0], dy + C.M + off[f][1]))
    return im
def old(a, s): return C.compose(body + [400300], a, s, 1)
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
