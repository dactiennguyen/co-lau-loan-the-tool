"""Nê Thủy Quái: tia bùn của khung hiệu ứng (6, 7 của tấm trận 102500) còn vòng, mép tím hồng do nền magenta lẫn vào khi tách.
Con này không có màu tím hồng: điểm sắc 290–345° có S > 0,35 đổi sang sắc nâu bùn 22°, giữ S, V và độ trong.
Chạy sau `roam_fx.py apply` (lệnh đó ghi lại các khung hiệu ứng). Dùng: fix_pink.py [thư mục out]"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102500.png'

im = Image.open(SHEET).convert('RGBA')
px = im.load()
fixed = 0
pts = [(x, y) for fx, fy, w, h in M.parse(OUT / '102509.fx.bytes')['frames'][6:8]   # mép bóng ở khung khác cũng tím
       for y in range(fy, fy + h) for x in range(fx, fx + w)]                     # hồng, không đụng
for x, y in pts:
    r, g, b, a = px[x, y]
    if not a:
        continue
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if 290 <= h * 360 <= 345 and s > 0.35 and v > 0.2:
        rr, gg, bb = colorsys.hsv_to_rgb(22 / 360, s, v)
        px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
        fixed += 1
for x, y in pts:                                       # bùn bay cùng màu cam đất với bùn trên tay (lượt tô 31/12)
    r, g, b, a = px[x, y]
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if a and 5 <= h * 360 <= 40 and s > 0.2:
        rr, gg, bb = colorsys.hsv_to_rgb(min(h, 26 / 360), min(1, s * 1.35), min(1, v * 1.08))
        px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
im.save(SHEET)
print(SHEET.name, 'đổi', fixed, 'điểm hồng')
