"""mask_board.py: động tác chém 2.0–2.3 với mặt nạ vệt (xám) dưới roi -> mask_board.png (kiểm hình vệt trước khi đưa Codex)."""
import sys, json
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image
import compose as C
C.M = 200
body = [99000, 60300, 94300, 74300]
fr, acts, _, _ = C.meta(89100)
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
T = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}
cells = []
for s in range(4):
    f, dx, dy = acts[2][s]; im = C.compose(body, 2, s, 1)
    if f in T:
        m = Image.open(f'sheet/trail_mask_{f}.png'); g = Image.new('RGBA', m.size, (150, 150, 150, 255)); g.putalpha(m)
        im.alpha_composite(g, (dx + C.M + T[f][0], dy + C.M + T[f][1]))
    im.alpha_composite(Image.open(f'sheet/frame_{f}.png'), (dx + C.M + off[f][0], dy + C.M + off[f][1]))
    cells.append(im)
cw, ch = cells[0].size
B = Image.new('RGB', (cw * 4, ch), (214, 214, 214))
for k, c in enumerate(cells): B.paste(c, (k * cw, 0), c)
B.crop((0, 120, B.width, ch - 120)).save('mask_board.png'); print('mask_board.png')
