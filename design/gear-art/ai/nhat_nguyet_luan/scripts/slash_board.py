"""slash_board.py: bảng động tác chém 2.0–2.3, lề rộng (không cắt vệt), hàng Vũ Phiến + một hàng cho mỗi bản vệt trail/cut_N."""
import sys, json
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw
import compose as C
C.M = 220
body = [99000, 60300, 94300, 74300]
fr, acts, _, _ = C.meta(400300)
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
W = {i: Image.open(f'sheet/frame_{i}.png').convert('RGBA') for i in off}
TOFF = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}   # vệt ném: góc mặt nạ trong toạ độ khung khuôn
cuts = sorted(Path('trail').glob('cut_*'))
def new(s, cut):
    f, dx, dy = acts[2][s]
    im = C.compose(body, 2, s, 1)
    if f in (3, 4) and cut:
        im.alpha_composite(Image.open(cut / f'trail_{f}.png').convert('RGBA'), (dx + C.M + TOFF[f][0], dy + C.M + TOFF[f][1]))
    im.alpha_composite(W[f], (dx + C.M + off[f][0], dy + C.M + off[f][1]))
    return im
rows = [[C.compose(body + [400300], 2, s, 1) for s in range(4)]] + [[new(s, c) for s in range(4)] for c in cuts]
cw, ch = rows[0][0].size
B = Image.new('RGB', (cw * 4, ch * len(rows)), (214, 214, 214)); d = ImageDraw.Draw(B)
for r, row in enumerate(rows):
    for c, im in enumerate(row): B.paste(im, (c * cw, r * ch), im)
    d.text((6, r * ch + 4), 'Vu Phien' if r == 0 else cuts[r - 1].name, fill=0)
B = B.crop((0, 0, B.width, B.height)).resize((B.width * 2, B.height * 2), Image.LANCZOS); B.save('slash_board.png'); print(B.size)
