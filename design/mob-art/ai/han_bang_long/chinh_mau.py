"""Hàn Băng Long, chạy trên lưới Codex trước khi dựng: viên ngọc ở chuôi đao ngả tím hồng -> nâu vàng như phần chuôi còn lại."""
from pathlib import Path

from PIL import Image, ImageFilter

D = Path(__file__).resolve().parent
for g in ('battle', 'walk'):
    f = D / f'codex_{g}.png'
    im = Image.open(f).convert('RGB')
    r, gr, b = im.split()
    px, n = im.load(), 0
    key = Image.new('L', im.size)
    key.putdata([255 if p[0] > 150 and p[1] < 110 and p[2] > 150 else 0 for p in im.getdata()])
    near = key.filter(ImageFilter.MaxFilter(9)).load()      # mép lẫn nền magenta để nguyên cho bước cắt
    for y in range(im.height):
        for x in range(im.width):
            p = px[x, y]
            if near[x, y] or max(p) < 70 or max(p) > 235 or p[0] < p[2] * .97 or p[0] - p[1] < 10 or p[2] - p[1] < 4:
                continue
            v = max(p) / 255
            px[x, y] = (round(255 * min(1, v * 1.1)), round(255 * v * .72), round(255 * v * .3))
            n += 1
    im.save(f)
    print(g, 'ngọc tím -> vàng', n, 'điểm')
