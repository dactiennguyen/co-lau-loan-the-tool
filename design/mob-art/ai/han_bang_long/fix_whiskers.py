"""Hàn Băng Long (102260): ở dáng đứng (lưới dáng đứng duyệt) râu rồng màu vàng, nhưng lưới trận Codex (một lượt, 08/12: Codex
hết hạn mức nên chưa chạy lượt 2) tô râu ở các khung đánh / lao / đau thành đỏ hồng -> màu nhảy giữa các khung. Chạy SAU
`mob_job.py build m30 han_bang_long`: trong mỗi khung (trừ khung đứng và khung thở) điểm đỏ hồng sáng (sắc 345°–25°, S > 0,3,
V > 0,45) nằm ở 30 % bên trái hộp hình và 60 % trên (chỗ râu thò ra trước mõm) đổi sang sắc vàng của râu dáng đứng (38°),
giữ V. Miệng đỏ (khung đau) nằm giữa mặt nên không bị đụng.
  /usr/bin/python3 ai/han_bang_long/fix_whiskers.py"""
import colorsys
import sys
from pathlib import Path
from PIL import Image
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M  # noqa: E402

N = 102260
out = HERE / 'out'
im = Image.open(out / f'{N}.png').convert('RGBA')
fx = M.parse(out / f'{N + 9}.fx.bytes')
stand = {fi for fi, _, _ in sum(fx['acts'][0]['steps'], [])}
px = im.load()
done = 0
for fi, (x0, y0, w, h) in enumerate(fx['frames']):
    if fi in stand:
        continue
    bb = im.crop((x0, y0, x0 + w, y0 + h)).getbbox()
    if not bb:
        continue
    xl = x0 + bb[0] + 0.30 * (bb[2] - bb[0])
    yl = y0 + bb[1] + 0.60 * (bb[3] - bb[1])
    for y in range(y0 + bb[1], int(yl)):
        for x in range(x0 + bb[0], int(xl)):
            r, g, b, a = px[x, y]
            if a < 40:
                continue
            hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if (hh > 345 / 360 or hh < 25 / 360) and s > 0.3 and v > 0.45:
                nr, ng, nb = colorsys.hsv_to_rgb(38 / 360, min(1, s * 0.85), v)
                px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
                done += 1
im.save(out / f'{N}.png')
print('đổi', done, 'điểm râu đỏ -> vàng')
