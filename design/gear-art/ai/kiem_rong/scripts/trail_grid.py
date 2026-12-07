"""trail_grid.py: trail/grid_in.png (khung 3, 4 ×K trên magenta: bóng vệt khuôn màu xám + kiếm mới) + trail/layout.json cho trail_cut.py."""
import json
from PIL import Image
K = 4
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
cells = []
for i in (3, 4):
    m = Image.open(f'sheet/trail_mask_{i}.png')
    c = Image.new('RGBA', (m.width + 20, m.height + 20), (255, 0, 255, 255))
    c.paste(Image.new('RGBA', m.size, (200, 200, 200, 255)), (10, 10), m)
    c.alpha_composite(Image.open(f'sheet/frame_{i}.png'), (10 + off[i][0], 10 + off[i][1]))
    cells.append(c.resize((c.width * K, c.height * K), Image.LANCZOS))
W = sum(c.width for c in cells) + 60; H = max(c.height for c in cells) + 40
G = Image.new('RGB', (W, H), (255, 0, 255)); x = 20; pos = []
for c in cells:
    G.paste(c.convert('RGB'), (x, 20)); pos.append([x, 20, c.width, c.height]); x += c.width + 20
G.save('trail/grid_in.png'); json.dump({'K': K, 'pos': pos}, open('trail/layout.json', 'w')); print(G.size, pos)
