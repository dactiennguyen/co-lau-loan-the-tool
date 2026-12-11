"""compose.py <lần> [rộng]: ghép 2 điểm mới (codex_<lần>.png: Tuyết Lĩnh bên trái, Hỏa Diệm Sơn bên phải) lên Bản đồ thế giới
mm_orig.png (bản gốc của games/Assets/GameAssets/unclassified/mm.png): xoá các đụn cát chỗ đặt (lấp bằng cát của vùng trống gần đó, mép mờ), dán
2 hình đã tách nền. Ra mm_<lần>.png (1080×720) + tl_<lần>.png, hd_<lần>.png (hình đã tách) + vị trí in ra."""
import sys
from PIL import Image, ImageFilter, ImageDraw
MM = 'mm_orig.png'   # ảnh gốc: git show df30d6a3:games/Assets/GameAssets/unclassified/mm.png > mm_orig.png (không đọc bản trong games/ đã ghép)
src = open('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/kiem_rong/scripts/post.py').read()
exec(src[src.index('def key'):src.index('im = key(im)')])          # key(): tách magenta nối với mép
n = sys.argv[1]; WIDTH = int(sys.argv[2]) if len(sys.argv) > 2 else 112
# đụn cát phải xoá (x0, y0, x1, y1 trên mm) và vùng cát trống làm nguồn lấp
DUNES = [(874, 52, 920, 78), (978, 22, 1028, 52), (934, 34, 978, 57), (924, 74, 955, 92), (982, 74, 1050, 117), (930, 124, 1008, 164),
         (872, 122, 928, 160), (982, 179, 1033, 214), (906, 209, 978, 248)]
SAND = (862, 256, 1058, 322)
# tâm đáy (giữa đế cát) mỗi hình trên mm
FOOT = {'tl': (946, 116), 'hd': (990, 278)}

mm = Image.open(MM).convert('RGB'); out = mm.copy()
sx0, sy0, sx1, sy1 = SAND
for i, (x0, y0, x1, y1) in enumerate(DUNES):
    x0, y0, x1, y1 = x0 - 5, y0 - 4, x1 + 5, y1 + 5      # bóng đụn loang ra ngoài hộp
    w, h = x1 - x0 + 12, y1 - y0 + 12
    ox = sx0 + (i * 37) % max(1, (sx1 - sx0 - w)); oy = sy0 + (i * 19) % max(1, (sy1 - sy0 - h))
    patch = mm.crop((ox, oy, ox + w, oy + h))
    m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).rectangle((5, 5, w - 6, h - 6), fill=255)
    out.paste(patch, (x0 - 6, y0 - 6), m.filter(ImageFilter.GaussianBlur(3)))
im = key(Image.open(f'codex_{n}.png').convert('RGBA')); W, H = im.size
low = im.crop((0, int(H * 0.30), W, H))     # hàng mẫu ở trên kết thúc ~0.27H
spr = {}
for k, (a, b) in (('tl', (0, W // 2)), ('hd', (W // 2, W))):
    c = low.crop((a, 0, b, low.height)); c = c.crop(c.getbbox())
    s = WIDTH / c.width; c = c.resize((WIDTH, round(c.height * s)), Image.LANCZOS)
    c.save(f'{k}_{n}.png'); spr[k] = c
res = out.convert('RGBA')
for k, c in spr.items():
    fx, fy = FOOT[k]; x, y = fx - c.width // 2, fy - c.height
    res.alpha_composite(c, (x, y)); print(k, 'rect', (x, y, c.width, c.height))
res.convert('RGB').save(f'mm_{n}.png')
