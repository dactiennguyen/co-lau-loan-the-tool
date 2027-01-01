"""Hồ Tiên Kiếm, chạy sau mob_job.py build: nền magenta ám vào đuôi vệt chém (khung trận 3, dưới lưỡi kiếm) và vệt gió khung lao tới
(khung 4) -> về vàng kem của vệt. Cánh đào, tua kiếm giữ nguyên. Chạy lại không đổi gì thêm."""
import sys
from pathlib import Path

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

M.MOBS = D / 'out'
im, fx = M.load(102080, False)
im = im.convert('RGBA')
px, n = im.load(), 0
x0, y0, w, h = fx['frames'][3]
for y in range(y0 + round(h * .83), y0 + h):
    for x in range(x0, x0 + 93):
        r, g, b, a = px[x, y]
        if a and r > 190 and r - g > 12 and (g < .74 * r or b > .72 * g):
            px[x, y] = (r, round(.8 * r), round(.47 * r), a)
            n += 1
x0, y0, w, h = fx['frames'][4]
for y in range(y0, y0 + h):
    for x in range(x0 + 94, x0 + w):
        r, g, b, a = px[x, y]
        if a and r > 205 and r - g > 12 and g > 150 and b > .84 * g:
            g = max(g, round(.87 * r))
            px[x, y] = (r, g, round(.8 * g), a)
            n += 1
im.save(D / 'out' / '102080.png')
print('ho_tien về vàng kem', n)
