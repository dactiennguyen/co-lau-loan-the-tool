"""compose.py <lần> [rộng]: ghép điểm Bích Hải Đảo (M34, codex_<lần>.png) lên Bản đồ thế giới mm_base.png (bản đang dùng, đã có
Tuyết Lĩnh, Hỏa Diệm Sơn, Vạn Độc Trạch): xoá đảo cây xanh ở góc dưới phải (lấp bằng cát trống gần đó, mép mờ), dán hình đã tách
nền vào đúng chỗ đảo cũ. Ra mm_<lần>.png (1080×720) + bh_<lần>.png (hình đã tách) + vị trí in ra."""
import sys
from PIL import Image, ImageFilter, ImageDraw
src = open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/kiem_rong/scripts/post.py').read()
exec(src[src.index('def key'):src.index('im = key(im)')])          # key(): tách magenta nối với mép
n = sys.argv[1]; WIDTH = int(sys.argv[2]) if len(sys.argv) > 2 else 124
ISLAND = [(905, 508, 1040, 612)]                        # đảo cây xanh cũ (x0, y0, x1, y1 trên mm)
SAND = (870, 425, 990, 460)                             # dải cát trống (không đụn, không cây) lấy để lấp
FOOT = (972, 606)                                       # tâm đáy hình trên mm (đáy đảo cũ)

mm = Image.open('mm_base.png').convert('RGB'); out = mm.copy()
strip = mm.crop(SAND); sw, sh = strip.size
for i, (x0, y0, x1, y1) in enumerate(ISLAND):
    x0, y0, x1, y1 = x0 - 5, y0 - 4, x1 + 5, y1 + 5
    w, h = x1 - x0 + 12, y1 - y0 + 12
    patch = Image.new('RGB', (w, h))
    for ty in range(0, h, sh):
        for tx in range(-((i * 23) % sw), w, sw):
            patch.paste(strip, (tx, ty))
    m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).rectangle((5, 5, w - 6, h - 6), fill=255)
    out.paste(patch, (x0 - 6, y0 - 6), m.filter(ImageFilter.GaussianBlur(3)))
im = key(Image.open(f'codex_{n}.png').convert('RGBA')); W, H = im.size
c = im.crop((0, int(H * 0.30), W, H)); c = c.crop(c.getbbox())
c = c.resize((WIDTH, round(c.height * WIDTH / c.width)), Image.LANCZOS)
import colorsys
cp = c.load()                                           # nước Codex rực hơn nước sẵn có trên mm (S 0,8 V 0,88 so với 0,73 0,78)
for yy in range(c.height):
    for xx in range(c.width):
        r, g, b, a = cp[xx, yy]
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        if a and 0.45 < h < 0.7 and s > 0.3:
            rr, gg, bb = colorsys.hsv_to_rgb(h, s * 0.91, v * 0.89)
            cp[xx, yy] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
todo = [(xx, yy) for yy in range(c.height) for xx in range(c.width)      # vành trắng quanh nước (như hình dán) -> vành cát như hình khác
        if cp[xx, yy][3] < 40 or xx in (0, c.width - 1) or yy in (0, c.height - 1)]
seen = set(todo)
while todo:
    xx, yy = todo.pop()
    for q in ((xx + 1, yy), (xx - 1, yy), (xx, yy + 1), (xx, yy - 1)):
        if q in seen or not (0 <= q[0] < c.width and c.height * 0.55 < q[1] < c.height):
            continue
        r, g, b, a = cp[q]
        if min(r, g, b) > 150 and max(r, g, b) - min(r, g, b) < 95 and b + 25 > r:
            seen.add(q); todo.append(q)
for q in seen:
    a = cp[q][3]
    if a and q[1] > c.height * 0.55 and min(cp[q][:3]) > 150:
        cp[q] = (207, 176, 116, a)
c.save(f'bh_{n}.png')
res = out.convert('RGBA')
x, y = FOOT[0] - c.width // 2, FOOT[1] - c.height
res.alpha_composite(c, (x, y)); print('bh rect', (x, y, c.width, c.height))
res.convert('RGB').save(f'mm_{n}.png')
