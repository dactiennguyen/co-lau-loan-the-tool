"""Hỏa Hồ: khung lao tới (khung 4 của tấm trận 102270) còn hai mẩu vệt gió hồng tím cạnh đuôi, do nền magenta lẫn vào khi tách. Con này
không có màu hồng: đổi các điểm đó sang cam nhạt của vệt gió. Viền lưng sát gốc đuôi bị đứt chấm ở chỗ đó: vẽ nối lại. Chạy lại sau mỗi lần `mob_job.py build m31 hoa_ho`."""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102270.png'

im = Image.open(SHEET).convert('RGBA')
px = im.load()
fixed = 0
x0, y0, w, h = M.parse(OUT / '102279.fx.bytes')['frames'][4]
for y in range(y0, y0 + h):
    for x in range(x0, x0 + w):
        r, g, b, a = px[x, y]
        hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        d = hh * 360
        if a and (285 <= d <= 352 and s > 0.2 and v > 0.3 or (d > 352 or d < 14) and 0.2 < s < 0.68 and v > 0.7):
            px[x, y] = (250, 170, 84, a)                 # cam nhạt của vệt gió
            fixed += 1
# viền lưng nối vào đuôi: cột -> các hàng của nét, toạ độ trong khung (đúng cho lưới Codex đang dùng)
if (w, h) == (292, 158):
    for x, top, bottom in ((122, 82, 82), (123, 82, 83), (124, 82, 83), (125, 82, 83), (126, 82, 83), (127, 81, 83), (128, 81, 82), (129, 81, 82),
                           (130, 80, 82), (131, 80, 81), (132, 79, 81), (133, 79, 80), (134, 78, 80), (135, 78, 79)):
        for y in range(top, bottom + 1):
            px[x0 + x, y0 + y] = (190, 26, 16, 255)
im.save(SHEET)
print(SHEET.name, 'đổi', fixed, 'điểm hồng')
