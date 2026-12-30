"""Nấm Độc Yêu: mũi vệt chém ở bước lao tới chạm đất nên `build` đặt thêm một elip bóng nhỏ dưới nó (x 26–45, y 333–348 của
tấm 102470.png). Xoá elip đó (điểm màu bóng và mép mờ của nó), giữ vệt. Chạy lại sau mỗi lần `mob_job.py build m33 nam_doc_yeu`."""
from pathlib import Path
from PIL import Image

P = Path(__file__).parent / 'out' / '102470.png'
im = Image.open(P).convert('RGBA')
px = im.load()
n = 0
for y in range(328, min(354, im.height)):
    for x in range(18, 54):
        r, g, b, a = px[x, y]
        if a and max(r, g, b) < 90 and r - b < 40:      # bóng (35, 18, 28) và mép; vệt hồng/trắng sáng hơn nhiều
            px[x, y] = (0, 0, 0, 0)
            n += 1
im.save(P)
print('xoá', n, 'điểm bóng dưới mũi vệt')
