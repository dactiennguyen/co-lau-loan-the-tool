"""Ngọc Thố Thiên Tướng, chạy sau mob_job.py build: dải cuối vệt chùy (khung trận 3, dưới đầu chùy) ám hồng của nền -> về vàng của dải giữa.
Chạy lại không đổi gì thêm."""
import sys
from pathlib import Path

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

M.MOBS = D / 'out'
im, fx = M.load(102090, False)
im = im.convert('RGBA')
px, n = im.load(), 0
x0, y0, w, h = fx['frames'][3]
for y in range(y0 + round(h * .66), y0 + round(h * .92)):
    for x in range(x0, x0 + round(w * .36)):
        r, g, b, a = px[x, y]
        if a and r > 185 and r - g > 12 and (g < .72 * r or b > .6 * g):
            px[x, y] = (r, round(.77 * r), round(.4 * r), a)
            n += 1
im.save(D / 'out' / '102090.png')
print('ngoc_tho vệt chùy về vàng', n)
