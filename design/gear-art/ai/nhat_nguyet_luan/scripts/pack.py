"""pack.py: sheet/frame_<i>.png (+ vệt sheet/trail_<i>.png cho khung 3, 4) -> sheet/out/89600.png + 89699.meta.bytes.
Động tác, bước như khuôn Vũ Phiến 400300; dx, dy của mỗi bước = dx, dy khuôn + độ dời của khung mới (frames.json)."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image
import compose as C
from gear_sheet import pack, write_meta
TPL, NEW = 400300, 89600
frames, acts, _, kind = C.meta(TPL)
TOFF = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}   # vệt ném: góc mặt nạ trong toạ độ khung khuôn
def merge(tr, toff, w, woff):
    """vệt (góc toff) + vũ khí (góc woff) -> ảnh gộp + góc (toạ độ khung khuôn)."""
    x0, y0 = min(toff[0], woff[0]), min(toff[1], woff[1])
    W = max(toff[0] + tr.width, woff[0] + w.width) - x0; H = max(toff[1] + tr.height, woff[1] + w.height) - y0
    c = Image.new('RGBA', (W, H)); c.alpha_composite(tr, (toff[0] - x0, toff[1] - y0)); c.alpha_composite(w, (woff[0] - x0, woff[1] - y0))
    bb = c.getbbox(); return c.crop(bb), [x0 + bb[0], y0 + bb[1]]
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
ims, sh = [], {}
for i in range(len(frames)):
    w = Image.open(f'sheet/frame_{i}.png').convert('RGBA'); ox, oy = off[i]
    t = Path(f'sheet/trail_{i}.png')
    if t.exists():
        w, (ox, oy) = merge(Image.open(t).convert('RGBA'), TOFF[i], w, (ox, oy))
    ims.append(w); sh[i] = (ox, oy)
pos, h = pack([im.size for im in ims])
sheet = Image.new('RGBA', (1024, h)); nf = []
for im, (x, y) in zip(ims, pos):
    sheet.alpha_composite(im, (x, y)); nf.append((x, y, im.width, im.height))
nacts = [[(f, dx + sh[f][0], dy + sh[f][1]) for f, dx, dy in steps] for steps in acts]
out = Path('sheet/out'); out.mkdir(exist_ok=True)
sheet.save(out / f'{NEW}.png'); write_meta(out / f'{NEW + 99}.meta.bytes', NEW, sheet.size, kind, nf, nacts)
print(sheet.size, 'kind', kind, len(nf), 'khung')
