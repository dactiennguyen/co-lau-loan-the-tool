"""fit.py <tag>...: đặt master_<tag>.png (đã tách nền bởi post.py) vào khung 0 của Tiên Kiếm 89100 bằng phép đồng dạng
mũi → mũi, khe tay → khe tay (khe = mép trái mảnh đuôi cán rời). Xuất f0_<tag>.png (cỡ tấm, cùng gốc toạ độ khung 0 của
khuôn, có thể rộng hơn) + off_<tag>.txt (lệch so với khung khuôn) + board.png (3×: kiếm | các bản bút, nhân vật cầm)."""
import sys, math, os
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image
import compose as C

def comps(im, thr=128):
    a = im.getchannel('A'); w, h = a.size; px = a.load()
    seen = [[False] * w for _ in range(h)]; out = []
    for y in range(h):
        for x in range(w):
            if px[x, y] < thr or seen[y][x]: continue
            st = [(x, y)]; seen[y][x] = True; pts = []
            while st:
                cx, cy = st.pop(); pts.append((cx, cy))
                for nx, ny in ((cx+1, cy), (cx-1, cy), (cx, cy+1), (cx, cy-1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny] >= thr:
                        seen[ny][nx] = True; st.append((nx, ny))
            out.append(pts)
    return sorted(out, key=len, reverse=True)

def anchors(im):
    cs = [c for c in comps(im) if len(c) > 20]
    main = cs[0]
    stub = max(cs[1:], key=lambda c: sum(p[0] for p in c) / len(c))   # mảnh rời xa nhất bên phải
    def left_pt(c):
        mx = min(p[0] for p in c); ys = [p[1] for p in c if p[0] <= mx + 1]
        return (mx, sum(ys) / len(ys))
    rest = [q for c in cs if c is not stub for q in c]          # roi nhiều đốt rời: mũi = điểm trái nhất của mọi mảnh trừ đuôi cán
    return left_pt(rest), left_pt(stub)

EXTRA = float(os.environ.get('EXTRA', '1.0'))
tien = Image.open('tien_f0.png')
Ts, Gs = anchors(tien); Ts0 = Ts
print('kiếm: mũi', Ts, 'khe', Gs)
fr, acts, _, _ = C.meta(89100); f, dx, dy = acts[0][0]
body = [99000, 60300, 94300, 74300]
cells = [(tien, (0, 0), C.compose(body + [89100], 0, 0, 1))]
for tag in sys.argv[1:]:
    m = Image.open(f'master_{tag}.png'); Ts = Ts0
    Tb, Gb = anchors(Image.open(os.environ['ANCHOR']) if 'ANCHOR' in os.environ else m)   # ANCHOR: đo mũi, khe trên hình khác
    vs = (Gs[0] - Ts[0], Gs[1] - Ts[1]); vb = (Gb[0] - Tb[0], Gb[1] - Tb[1])
    k = math.hypot(*vs) / math.hypot(*vb)
    ang = math.atan2(vs[1], vs[0]) - math.atan2(vb[1], vb[0])
    k *= EXTRA; Tb, Ts = Gb, Gs        # neo ở khe tay, roi dài / dày hơn ra phía trước
    # phép biến đổi ngược cho Image.transform: điểm đích -> điểm nguồn
    big = 4                                                   # dựng ở 4× rồi thu nhỏ cho mép mịn
    ca, sa = math.cos(-ang) / (k * big), math.sin(-ang) / (k * big)
    # khung đích: bao các góc của hình nguồn sau biến đổi
    def fwd(x, y):
        x -= Tb[0]; y -= Tb[1]
        return (Ts[0] + k * (x * math.cos(ang) - y * math.sin(ang)), Ts[1] + k * (x * math.sin(ang) + y * math.cos(ang)))
    cs_ = [fwd(x, y) for x in (0, m.width) for y in (0, m.height)]
    x0, y0 = math.floor(min(c[0] for c in cs_)), math.floor(min(c[1] for c in cs_))
    x1, y1 = math.ceil(max(c[0] for c in cs_)), math.ceil(max(c[1] for c in cs_))
    W, H = (x1 - x0) * big, (y1 - y0) * big
    # nguồn = Tb + R(-ang)/k * (đích/big + (x0,y0) - Ts)
    ox, oy = x0 - Ts[0], y0 - Ts[1]
    a, b = ca, -sa; d, e = sa, ca
    c_ = Tb[0] + (math.cos(-ang) * ox - math.sin(-ang) * oy) / k
    f_ = Tb[1] + (math.sin(-ang) * ox + math.cos(-ang) * oy) / k
    out = m.transform((W, H), Image.AFFINE, (a, b, c_, d, e, f_), Image.BICUBIC)
    out = out.resize((x1 - x0, y1 - y0), Image.LANCZOS)
    bb = out.getbbox(); out = out.crop(bb); x0 += bb[0]; y0 += bb[1]
    out.save(f'f0_{tag}.png'); open(f'off_{tag}.txt', 'w').write(f'{x0} {y0}\n')
    print(tag, 'tỉ lệ %.3f' % k, 'xoay %.1f°' % math.degrees(ang), 'khung', out.size, 'lệch', (x0, y0))
    st = C.compose(body, 0, 0, 1); st.alpha_composite(out, (dx + C.M + x0, dy + C.M + y0))
    cells.append((out, (x0, y0), st))
# bảng: hàng 1 vũ khí, hàng 2 nhân vật
minx = min(o[0] for _, o, _ in cells); miny = min(o[1] for _, o, _ in cells)
cw = max(o[0] + im.width for im, o, _ in cells) - minx + 12
ch = max(o[1] + im.height for im, o, _ in cells) - miny + 12
sw, sh = cells[0][2].size
B = Image.new('RGBA', (max(cw, sw) * len(cells), ch + sh), (214, 214, 214, 255))
for i, (im, o, st) in enumerate(cells):
    B.alpha_composite(im, (i * max(cw, sw) + o[0] - minx + 6, o[1] - miny + 6))
    B.alpha_composite(st, (i * max(cw, sw), ch))
B = B.resize((B.width * 3, B.height * 3), Image.NEAREST)
B.convert('RGB').save('board.png'); print('board.png', B.size)
