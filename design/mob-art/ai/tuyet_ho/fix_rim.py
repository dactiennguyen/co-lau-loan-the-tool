"""Tuyết Hồ, chạy sau khi dựng: bóng trong lưới đi màu xám nên viền chân còn vành xám sáng hơn bóng khuôn -> trong bóng thì thành màu
bóng, ngoài bóng thì xoá."""
import sys
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

SHADOW, N = (35, 18, 28), 102190
M.MOBS = D / 'out'
im, fx = M.load(N, True)
im = im.convert('RGBA')
px, inside, outside = im.load(), 0, 0
for x0, y0, w, h in fx['frames']:
    dark = [(x, y) for y in range(y0 + h // 2, y0 + h) for x in range(x0, x0 + w) if px[x, y][3] > 200 and px[x, y][:3] == SHADOW]
    xs, ys = [q[0] for q in dark], [q[1] for q in dark]
    cx, cy, rx, ry = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (max(xs) - min(xs)) / 2 + .5, (max(ys) - min(ys)) / 2 + .5
    for y in range(y0 + h // 2, y0 + h):
        for x in range(x0, x0 + w):
            r, g, b, a = px[x, y]
            if not a or (r, g, b) == SHADOW:
                continue
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d < 2.2 and max(r, g, b) < 112 and max(r, g, b) - min(r, g, b) < 46 and b < r + 46:
                if d <= 1:
                    px[x, y] = (*SHADOW, a)
                    inside += 1
                else:
                    px[x, y] = (0, 0, 0, 0)
                    outside += 1
im.save(D / 'out' / f'{N + 8}.png')
print('viền xám trong bóng', inside, 'ngoài bóng', outside)
