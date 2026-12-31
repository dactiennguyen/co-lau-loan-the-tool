"""Độc Phong: vệt gió ở bước lao tới (khung 3 của tấm trận 102480) mép ngả tím do nền magenta lẫn vào khi tách. Con này không có màu tím:
điểm sắc 205–330° có S > 0,12, V > 0,45 ở nửa phải khung đổi sang sắc lam nhạt 188° của lòng vệt.
Chạy lại sau mỗi lần `mob_job.py build m33 doc_phong`. Dùng: fix_streak.py [thư mục out]"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102480.png'

im = Image.open(SHEET).convert('RGBA')
px = im.load()
fixed = 0
x0, y0, w, h = M.parse(OUT / '102489.fx.bytes')['frames'][3]
for y in range(y0, y0 + h):
    for x in range(x0 + int(w * 0.38), x0 + w):
        r, g, b, a = px[x, y]
        hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        if a and 205 <= hh * 360 <= 330 and s > 0.12 and v > 0.45:
            rr, gg, bb = colorsys.hsv_to_rgb(188 / 360, min(s, 0.45), max(v, 0.85))
            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
            fixed += 1
im.save(SHEET)
print(SHEET.name, 'đổi', fixed, 'điểm tím')
