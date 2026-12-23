"""Viết tên lên biển trống Codex vẽ: loang từ điểm giữa biển lấy khung biển, chữ font game cỡ vừa khung."""
import sys; sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/map-art')
from kitbash import FONT
from PIL import Image, ImageDraw, ImageFont
SIGNS = {'gate': ('THIÊN MÔN', .5, .48), 'hall': ('CHÍNH ĐIỆN', .5, .56), 'library': ('TÀNG KINH CÁC', .5, .30),
         'moon': ('LẦU NGUYỆT', .5, .60), 'tower': ('CỔNG VÂN', .5, .25, 30)}   # biển nâu sẫm gần màu nét: tol nhỏ
def board(im, fx, fy, tol=38):
    W, H = im.size; px = im.load(); sx, sy = int(W * fx), int(H * fy); s = px[sx, sy]
    seen = {(sx, sy)}; st = [(sx, sy)]; x0 = x1 = sx; y0 = y1 = sy
    while st:
        x, y = st.pop()
        x0, x1, y0, y1 = min(x0, x), max(x1, x), min(y0, y), max(y1, y)
        for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if q not in seen and 0 <= q[0] < W and 0 <= q[1] < H:
                c = px[q]
                if c[3] > 200 and sum(abs(c[i] - s[i]) for i in range(3)) < tol * 3 // 2:
                    seen.add(q); st.append(q)
    return x0, y0, x1, y1, len(seen)
for name, (text, fx, fy, *tol) in SIGNS.items():
    im = Image.open(f'objs/{name}.png').convert('RGBA')
    x0, y0, x1, y1, n = board(im, fx, fy, *tol)
    bw, bh = x1 - x0, y1 - y0
    print(name, 'biển', (x0, y0, x1, y1), bw, 'x', bh, 'px', n)
    d = ImageDraw.Draw(im)
    size = bh
    while size > 8:
        f = ImageFont.truetype(str(FONT), size)
        bb = d.textbbox((0, 0), text, font=f, stroke_width=1)
        if bb[2] - bb[0] <= bw - 16 and bb[3] - bb[1] <= bh - 4: break
        size -= 1
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    light = sum(im.getpixel((int(cx), int(cy)))[:3]) > 450          # biển sáng (Lầu Nguyệt): chữ đỏ sẫm
    d.text((cx - (bb[2] + bb[0]) / 2, cy - (bb[3] + bb[1]) / 2), text, font=f,
           fill=(120, 30, 25) if light else (246, 222, 160), stroke_width=0 if light else 1, stroke_fill=(90, 30, 20))
    im.save(f'objs/{name}_s.png')
