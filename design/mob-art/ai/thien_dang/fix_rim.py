"""Thiên Đăng Yêu, chạy sau mob_job.py build: viền má trái ở các khung đứng lẫn nền thành mảng xám -> về nâu đỏ của viền đèn. Chạy lại không
đổi gì thêm."""
import sys
from pathlib import Path

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

M.MOBS = D / 'out'
for walk in (False, True):
    im, fx = M.load(102130, walk)
    im = im.convert('RGBA')
    px, n = im.load(), 0
    for x0, y0, w, h in fx['frames']:
        for y in range(y0 + round(h * .3), y0 + round(h * .75)):
            line = [x for x in range(x0, x0 + w) if px[x, y][3]][:4]
            for x in line:
                r, g, b, a = px[x, y]
                if 120 < r < 172 and g > 74 and b > 50:
                    px[x, y] = (150, 62, 24, a)
                    n += 1
    im.save(D / 'out' / f'{102130 + 8 * walk}.png')
    print('thien_dang viền má', n)
