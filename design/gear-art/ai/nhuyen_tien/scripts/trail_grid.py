"""trail_grid.py: trail/grid_in.png cho Codex: 2 ô (khung 3, 4) trên nền magenta, ×K: mặt nạ vệt xám nhạt + roi.
Ô = (bao vệt + roi, lề 10 px) × K; trail/layout.json {K, pos, mpos = góc mặt nạ trong ô (px tấm)} cho trail_cut.py."""
import json
from PIL import Image
K = 4
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
TOFF = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}
cells, mpos = [], []
for i in (3, 4):
    m = Image.open(f'sheet/trail_mask_{i}.png'); w = Image.open(f'sheet/frame_{i}.png').convert('RGBA')
    x0, y0 = min(TOFF[i][0], off[i][0]), min(TOFF[i][1], off[i][1])          # ô bao cả vệt và roi
    x1, y1 = max(TOFF[i][0] + m.width, off[i][0] + w.width), max(TOFF[i][1] + m.height, off[i][1] + w.height)
    c = Image.new('RGBA', (x1 - x0 + 20, y1 - y0 + 20), (255, 0, 255, 255))
    mp = (10 + TOFF[i][0] - x0, 10 + TOFF[i][1] - y0); mpos.append(mp)
    c.paste((200, 200, 200, 255), mp, m)
    c.alpha_composite(w, (10 + off[i][0] - x0, 10 + off[i][1] - y0))
    cells.append(c.resize((c.width * K, c.height * K), Image.LANCZOS))
W = 20 + sum(c.width + 20 for c in cells); H = 40 + max(c.height for c in cells)
G = Image.new('RGB', (W, H), (255, 0, 255)); pos = []; x = 20
for c in cells: G.paste(c, (x, 20), c); pos.append([x, 20, c.width, c.height]); x += c.width + 20
G.save('trail/grid_in.png'); json.dump({'K': K, 'pos': pos, 'mpos': mpos}, open('trail/layout.json', 'w')); print(G.size, pos)
