# Làm dày viền vàng ngoài icon cánh trong túi cho bằng icon gốc 163/164 (vàng ~4 px: 1 px vàng nhạt ngoài cùng + ~3 px vàng đậm).
# Hình món = mọi điểm KHÔNG nối được với mép ô qua các điểm giống khung trống (loang), nên phần lông nhạt bên trong không bị coi là nền.
import sys
from collections import deque
from PIL import Image, ImageChops, ImageFilter
frame = Image.open(sys.argv[1]).convert('RGBA')
for path in sys.argv[2:]:
    im = Image.open(path).convert('RGBA')
    d = ImageChops.difference(im, frame).convert('L').load()
    W, H = im.size
    bg = [[False] * W for _ in range(H)]
    q = deque((x, y) for x in range(W) for y in (0, H - 1)) ; q.extend((x, y) for y in range(H) for x in (0, W - 1))
    while q:
        x, y = q.popleft()
        if not (0 <= x < W and 0 <= y < H) or bg[y][x] or d[x, y] > 12: continue
        bg[y][x] = True
        q.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    m = Image.new('L', im.size, 0); mp = m.load()
    for y in range(H):
        for x in range(W):
            if not bg[y][x]: mp[x, y] = 255
    core = m.filter(ImageFilter.MinFilter(3))                      # bỏ 1 px nhạt ngoài cùng cũ
    grow2 = m.filter(ImageFilter.MaxFilter(5))                     # nới 2 px
    grow1 = m.filter(ImageFilter.MaxFilter(3))
    light = Image.new('RGBA', im.size, (0xf7, 0xec, 0x9c, 255))   # như 163 fefac3 / 164 f1e37e
    deep = Image.new('RGBA', im.size, (0xf4, 0xd6, 0x26, 255))    # như 163 f0db35, 164 f2ce12
    out = Image.composite(light, frame.copy(), grow2.filter(ImageFilter.GaussianBlur(0.6)))
    out = Image.composite(deep, out, grow1)
    out = Image.composite(im, out, core)
    out.save(path)
    print(path, 'ok', m.getbbox())
