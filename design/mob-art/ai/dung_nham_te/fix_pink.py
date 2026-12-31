"""Dung Nham Tê: vệt gió sau lưng ở khung lao tới (khung 4 của tấm trận 102320) ngả hồng vì nền magenta lẫn vào khi tách.
Kéo các điểm đó về cam, giữ sáng tối. Chạy lại sau mỗi lần `mob_job.py build m31 dung_nham_te`."""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102320.png'

im = Image.open(SHEET).convert('RGBA')
px = im.load()
fixed = 0
x0, y0, w, h = M.parse(OUT / '102329.fx.bytes')['frames'][4]
for y in range(y0, y0 + h):
    for x in range(x0 + round(w * .645), x0 + w):       # bên trái là lưng đá đỏ, không đụng
        r, g, b, a = px[x, y]
        hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        d = hh * 360
        if a and (d > 285 or d < 16) and s > .2 and v > .5:
            px[x, y] = (*[round(c * 255) for c in colorsys.hsv_to_rgb(22 / 360, max(s, .7), v)], a)
            fixed += 1
im.save(SHEET)
print(SHEET.name, 'đổi', fixed, 'điểm hồng')
