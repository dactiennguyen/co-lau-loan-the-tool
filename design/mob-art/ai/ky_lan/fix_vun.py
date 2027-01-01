"""Kỳ Lân Lửa, chạy sau mob_job.py build: khung trận 3 còn hai gạch đỏ rời giữa vệt lửa và bóng -> xoá, phần nằm trên bóng về màu bóng.
Chạy lại không đổi gì thêm."""
import sys
from pathlib import Path

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402
from mob_build import SHADOW  # noqa: E402

M.MOBS = D / 'out'
im, fx = M.load(102110, False)
im = im.convert('RGBA')
px, n = im.load(), 0
x0, y0, w, h = fx['frames'][3]
half = y0 + h // 2
for y in range(half + 60, half + 72):
    for x in range(x0 + 86, x0 + 150):
        r, g, b, a = px[x, y]
        if a and (y >= half + 65 or x >= x0 + 120) and r > g + 18 and r > 50:
            px[x, y] = SHADOW if y >= half + 69 else (0, 0, 0, 0)
            n += 1
im.save(D / 'out' / '102110.png')
print('ky_lan gạch đỏ', n)
