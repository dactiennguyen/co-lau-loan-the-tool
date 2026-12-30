"""compose.py <lần> [rộng]: ghép điểm Vạn Độc Trạch (M33, codex_<lần>.png) lên Bản đồ thế giới mm_base.png (bản đang dùng, đã có
Tuyết Lĩnh và Hỏa Diệm Sơn của worldmap_m30_m31): xoá đụn cát và cây xương rồng dưới Hỏa Diệm Sơn (lấp bằng cát trống gần đó,
mép mờ), dán hình đã tách nền. Ra mm_<lần>.png (1080×720) + vd_<lần>.png (hình đã tách) + vị trí in ra."""
import sys
from PIL import Image, ImageFilter, ImageDraw
src = open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/kiem_rong/scripts/post.py').read()
exec(src[src.index('def key'):src.index('im = key(im)')])          # key(): tách magenta nối với mép
n = sys.argv[1]; WIDTH = int(sys.argv[2]) if len(sys.argv) > 2 else 112
# đụn cát + xương rồng (x0, y0, x1, y1 trên mm); ba hộp sau là cỏ và hai đụn dưới chữ tên + cấp của ô mới
DUNES = [(906, 336, 966, 372), (988, 320, 1024, 368), (882, 392, 914, 418), (836, 400, 914, 439), (858, 436, 914, 451),
         (930, 424, 996, 478), (996, 446, 1008, 476)]
SAND = (845, 284, 985, 328)                             # dải cát trống (không đụn, không cây) lấy để lấp
# tâm đáy (giữa đế cát) của hình trên mm; thấp hơn chữ "Hỏa Diệm Sơn (Lv.210)" (cấp ở y 299) để ngọn tre không chạm chữ
FOOT = (955, 422)

mm = Image.open('mm_base.png').convert('RGB'); out = mm.copy()
strip = mm.crop(SAND); sw, sh = strip.size
for i, (x0, y0, x1, y1) in enumerate(DUNES):
    x0, y0, x1, y1 = x0 - 5, y0 - 4, x1 + 5, y1 + 5
    w, h = x1 - x0 + 12, y1 - y0 + 12
    patch = Image.new('RGB', (w, h))                    # lát dải cát trống cho đủ cỡ hộp, lệch mỗi hộp một chút
    for ty in range(0, h, sh):
        for tx in range(-((i * 23) % sw), w, sw):
            patch.paste(strip, (tx, ty))
    m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).rectangle((5, 5, w - 6, h - 6), fill=255)
    out.paste(patch, (x0 - 6, y0 - 6), m.filter(ImageFilter.GaussianBlur(3)))
im = key(Image.open(f'codex_{n}.png').convert('RGBA')); W, H = im.size
c = im.crop((0, int(H * 0.30), W, H)); c = c.crop(c.getbbox())
c = c.resize((WIDTH, round(c.height * WIDTH / c.width)), Image.LANCZOS)
c.save(f'vd_{n}.png')
res = out.convert('RGBA')
x, y = FOOT[0] - c.width // 2, FOOT[1] - c.height
res.alpha_composite(c, (x, y)); print('vd rect', (x, y, c.width, c.height))
res.convert('RGB').save(f'mm_{n}.png')
