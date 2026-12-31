"""Ngạc Đầm Lầy: quanh quả nước độc và tia vỡ (khung 5–8 của tấm trận 102460) còn vài trăm điểm tím hồng gần trong suốt (alpha ≤ 37)
do nền magenta khi tách. Không nhìn thấy trên màn, nhưng xoá cho sạch: điểm sắc 290–345° có S > 0,35, V > 0,35 và alpha ≤ 40 -> trong suốt; bóng
của quả nước tô đều một màu.
Chạy sau `roam_fx.py apply` (lệnh đó ghi lại các khung hiệu ứng). Dùng: fix_pink.py [thư mục out]"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102460.png'

im = Image.open(SHEET).convert('RGBA')
px = im.load()
gone = 0
for fx, fy, w, h in M.parse(OUT / '102469.fx.bytes')['frames'][5:9]:
    for y in range(fy, fy + h):
        for x in range(fx, fx + w):
            r, g, b, a = px[x, y]
            if not a or a > 40:
                continue
            hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 290 <= hh * 360 <= 345 and s > 0.35 and v > 0.35:   # bóng (35, 18, 28) cũng sắc 333°, tối
                px[x, y] = (0, 0, 0, 0)
                gone += 1
for fx, fy, w, h in M.parse(OUT / '102469.fx.bytes')['frames'][5:7]:     # bóng dưới quả nước: mép ghép còn gạch tím mảnh
    for y in range(fy + h - 24, fy + h):
        for x in range(fx, fx + w):
            r, g, b, a = px[x, y]
            if a > 200 and max(r, g, b) < 130 and g < min(r, b):
                px[x, y] = (35, 18, 28, a)
im.save(SHEET)
print(SHEET.name, 'xoá', gone, 'điểm hồng mờ')
