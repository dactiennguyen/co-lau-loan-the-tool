"""post.py <codex_N.png> <tag> [whole]: tách bút ở nửa dưới ảnh Codex, đặt theo khung 0 của Tiên Kiếm (89100), xuất:
master_<tag>.png (hình gốc cỡ lớn), f0_<tag>.png (cỡ tấm), cmp_<tag>.png (3×: Tiên Kiếm | bút, nhân vật cầm)."""
import sys
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageDraw
import compose as C

src, tag = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGBA')
W, H = im.size

def key(img):
    """bỏ nền magenta: chỉ vùng gần magenta (khoảng cách màu < 160) NỐI VỚI MÉP ẢNH; cánh sen hồng nằm trong viền
    nên không bị ăn. < 70 trong suốt hẳn, 70–160 mép mềm (tách màu magenta ra)."""
    px = img.load(); W, H = img.size
    dist = lambda c: ((255 - c[0]) ** 2 + c[1] ** 2 + (255 - c[2]) ** 2) ** .5
    seen = bytearray(W * H); st = [(x, y) for x in range(W) for y in (0, H - 1)] + [(x, y) for y in range(H) for x in (0, W - 1)]
    st += [(x, y) for y in range(H) for x in range(W) if dist(px[x, y][:3]) < 45]   # túi magenta bị viền bao kín
    while st:
        x, y = st.pop()
        if not (0 <= x < W and 0 <= y < H) or seen[y * W + x]: continue
        r, g, b, _ = px[x, y]; d = dist((r, g, b))
        if d >= 160: continue
        seen[y * W + x] = 1
        if d <= 70.5: px[x, y] = (0, 0, 0, 0)
        else:
            a = (d - 70) / 90
            un = lambda c, m: max(0, min(255, round((c - (1 - a) * m) / a)))
            px[x, y] = (un(r, 255), un(g, 0), un(b, 255), round(255 * a))
        if d < 130: st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return img

im = key(im)
if len(sys.argv) > 3 and sys.argv[3] == 'whole':   # ảnh chỉ có món (lượt thêm chi tiết)
    im.crop(im.getbbox()).save(f'master_{tag}.png'); print(tag, 'whole', im.getbbox()); sys.exit()
SPLIT = int(sys.argv[4]) if len(sys.argv) > 4 else H // 2      # dòng chia: món mẫu ở trên, món mới ở dưới
top = im.crop((0, 0, W, SPLIT)); bot = im.crop((0, SPLIT, W, H))
tb, bb = top.getbbox(), bot.getbbox()
tien = Image.open('tien_f0.png')
s = tien.width / (tb[2] - tb[0])            # Codex px -> px tấm (theo kiếm ở nửa trên)
master = bot.crop(bb)
master.save(f'master_{tag}.png')
w, h = round(master.width * s), round(master.height * s)
f0 = master.resize((w, h), Image.LANCZOS)
ox = round((bb[0] - tb[0]) * s)             # lệch ngang so với kiếm
cy_t = (tb[1] + tb[3]) / 2; cy_b = (bb[1] + bb[3]) / 2
oy = round((tien.height - h) / 2)
f0.save(f'f0_{tag}.png')
print(tag, 'codex', im.size, 'top', tb, 'bot', bb, 'scale %.3f' % s, 'f0', (w, h), 'ox', ox, 'oy', oy)

# so sánh 3×
fr, acts, _, _ = C.meta(89100)
f, dx, dy = acts[0][0]
body = [99000, 60300, 94300, 74300]
old = C.compose(body + [89100], 0, 0, 1)
new = C.compose(body, 0, 0, 1)
new.alpha_composite(f0, (max(0, dx + C.M + ox), max(0, dy + C.M + oy)))
pad = 10
row1 = Image.new('RGBA', (tien.width + w + 3 * pad, max(tien.height, h) + 2 * pad), (214, 214, 214, 255))
row1.alpha_composite(tien, (pad, pad)); row1.alpha_composite(f0, (tien.width + 2 * pad, pad))
row2 = Image.new('RGBA', (old.width * 2, old.height), (214, 214, 214, 255))
row2.alpha_composite(old, (0, 0)); row2.alpha_composite(new, (old.width, 0))
B = Image.new('RGBA', (max(row1.width, row2.width), row1.height + row2.height), (214, 214, 214, 255))
B.alpha_composite(row1, (0, 0)); B.alpha_composite(row2, (0, row1.height))
B = B.resize((B.width * 3, B.height * 3), Image.NEAREST)
B.convert('RGB').save(f'cmp_{tag}.png')
