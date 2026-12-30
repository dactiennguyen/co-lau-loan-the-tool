"""M34 Bích Hải Đảo (chép từ M33 signs.py): viết tên lên biển trống Codex vẽ (Làng Chài, Bến Thuyền, LONG CUNG). Chạy trong
thư mục có objs/; ghi objs/<tên>_s.png. Biển sáng (ngọc băng của Băng Môn) chữ xanh than, biển tối chữ kem viền nâu."""
import sys; sys.path.insert(0, str(__import__('pathlib').Path(__file__).resolve().parents[3]))
from kitbash import FONT
from PIL import Image, ImageDraw, ImageFont
SIGNS = {'camp': ('LÀNG CHÀI', .63, .527), 'herb': ('BẾN THUYỀN', .47, .417), 'gate': ('LONG CUNG', .488, .486)}   # điểm giữa biển, đo trên objs/
SUPER = ('camp', 'herb', 'gate')     # như M30 08/12: vẽ chữ 4× rồi thu cho rõ dấu tiếng Việt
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
        if bb[2] - bb[0] <= bw - 16 and bb[3] - bb[1] <= bh - (2 if name in SUPER else 4): break
        size -= 1
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    light = sum(im.getpixel((int(cx), int(cy)))[:3]) > 450          # biển sáng (Lầu Nguyệt): chữ đỏ sẫm
    fill, sw = ((28, 48, 96), 0) if light else ((246, 222, 160), 1)
    if name in SUPER:
        # biển thấp (23–25 px): dấu Ê, À, Ơ của barmene_bold chỉ 1–2 px, viền nâu 1 px nuốt mất (bản đầu đọc thành
        # "TRAM BIEN", "HAN SON TU"). Chữ to thêm 2 px (vừa biển, chừa 2 px thay vì 4), vẽ ở 4× rồi thu, viền nâu 0,5 px.
        k = 4
        F = ImageFont.truetype(str(FONT), size * k)
        lay = Image.new('RGBA', (im.width * k, im.height * k))
        ImageDraw.Draw(lay).text((cx * k - (bb[2] + bb[0]) * k / 2, cy * k - (bb[3] + bb[1]) * k / 2), text, font=F,
                                 fill=fill, stroke_width=sw * k // 2, stroke_fill=(90, 30, 20))
        im.alpha_composite(lay.resize(im.size, Image.LANCZOS))
    else:
        d.text((cx - (bb[2] + bb[0]) / 2, cy - (bb[3] + bb[1]) / 2), text, font=f,
               fill=fill, stroke_width=sw, stroke_fill=(90, 30, 20))
    im.save(f'objs/{name}_s.png')
