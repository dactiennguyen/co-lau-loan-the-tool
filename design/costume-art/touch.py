"""touch.py: sửa màu và chép mảnh nhỏ trên khung cải trang đã dựng (soát lại 16/12), posesheet.py tự gọi sau NUDGE và recolour.
Codex vẽ mỗi khung một lượt nên vài phần đổi màu giữa các khung (viền vạt áo ninja trắng / vàng, dải đai samurai cam / vàng,
quần cướp biển nâu / xám) hoặc mất mảnh (dây đeo ngực cướp biển 3.1, nút thắt đai samurai 4.1). Màu chuẩn = khung đứng 0.0.
Toạ độ: điểm tấm, gốc của động tác (dx, dy trong .meta) SAU NUDGE: đổi NUDGE của khung nào thì dời toạ độ khung đó.
  ('to', đa giác, loại điểm, thang màu)        tô lại điểm đúng loại trong đa giác, độ sáng giữ nguyên
  ('lift', đa giác, loại điểm, màu)            mảng tối lạc màu: tô thành màu này, 1/3 điểm sáng nhất = đúng màu
  ('mean', đa giác, loại điểm, G)              từng mảng liền: chỉnh kênh G về trung bình G (vàng -> cam), giữ bóng
  ('copy', (act, step) nguồn, đa giác, dx, dy) chép mảnh của khung nguồn (đã sửa xong) sang, dời (dx, dy)"""
import colorsys
from PIL import Image, ImageDraw
OFF = 150
WHITE = ((96, 88, 100), (206, 198, 208), (244, 240, 244))
YELLOW = ((96, 70, 0), (232, 190, 0), (255, 244, 0))
PURPLE = ((48, 8, 58), (128, 26, 142), (168, 44, 190))
NAVY = ((20, 16, 34), (46, 42, 84), (70, 64, 120))
PINK = ((90, 6, 44), (226, 20, 104), (255, 64, 150))
ORANGE = ((118, 34, 6), (238, 96, 24), (255, 152, 58))  # cùng thang với recolour.py
RED = ((84, 8, 18), (190, 22, 36), (214, 30, 42))
BLACK = ((4, 2, 4), (24, 20, 26), (30, 26, 32))
hsv = lambda p: (lambda h, s, v: (h * 360, s, v))(*colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255))
KIND = {
    'yellow': lambda h, s, v: 18 < h < 75 and s > 0.3 and v > 0.3,
    'warm': lambda h, s, v: 10 < h < 75 and s > 0.05 and v > 0.3,
    'pale': lambda h, s, v: s < 0.3 and v > 0.45,
    'bright': lambda h, s, v: v > 0.35,
    'skin': lambda h, s, v: (h < 34 or h > 330) and 0.03 < s < 0.75 and v > 0.35,
    'magenta': lambda h, s, v: 285 < h < 324 and s > 0.6 and v > 0.25,
    'green': lambda h, s, v: 60 < h < 170 and s > 0.08 and v > 0.1,
    'dim': lambda h, s, v: 0.11 < v < 0.5,
    'grey': lambda h, s, v: s < 0.36 and 0.115 < v < 0.42}
box = lambda a, b, c, d: ((a, b), (c, b), (c, d), (a, d))


def ramp(r, t):
    a, b, k = (r[0], r[1], t / 0.75) if t < 0.75 else (r[1], r[2], (t - 0.75) / 0.25)
    return tuple(round(a[i] + (b[i] - a[i]) * k) for i in range(3))


# viền vạt trước (bên trái) của ninja: trắng như khung đứng; khoá đai bước chạy: trắng; cẳng tay bạc không ngả màu da
TRIM = {(1, 0): box(48, 117, 70.5, 124), (1, 1): box(47, 119, 68.5, 129), (1, 2): box(49, 118.5, 71.5, 128.5),
        (1, 3): box(49, 117.5, 71, 125), (1, 4): box(46.5, 119.5, 69.8, 127), (1, 5): box(51, 117.3, 72.2, 127),
        (2, 2): ((60, 126), (79, 123.5), (80.5, 120.5), (86.2, 120.5), (85, 136), (60, 136)), (4, 0): box(79, 116.6, 97, 122),
        (4, 1): box(67, 105.5, 89.8, 119.5), (4, 2): box(91, 130.4, 101, 140.5), (6, 0): box(75, 118.5, 99.8, 133),
        (6, 1): box(55, 122.5, 80.5, 136), (8, 0): box(80, 129, 89.2, 139), (9, 0): box(88, 109, 108.8, 119.5)}
BUCKLE = {(1, 0): (61, 107, 73, 119), (1, 1): (58, 107.5, 70.4, 119), (1, 2): (62, 107.3, 73.4, 118.6), (1, 3): (62, 108, 73.4, 119),
          (1, 4): (58.4, 107.5, 69.4, 118), (1, 5): (61.5, 107.8, 72.4, 119)}


def diamond(a, b, c, d):
    w, h = c - a, d - b; return ((a + 0.22 * w, b), (c, b + 0.28 * h), (a + 0.78 * w, d), (a, b + 0.62 * h))


ninja = {k: [('to', p, 'warm', WHITE)] for k, p in TRIM.items()}
for k, b in BUCKLE.items():
    ninja[k] += [('to', diamond(*b), 'warm', WHITE), ('to', box(b[0] + 18, 89, b[0] + (40.5 if k == (1, 2) else 39.2), 104.5), 'skin', WHITE),
                 ('to', box(b[0] - 5, 89, b[0] + 20.5, 112), 'magenta', PURPLE)]
ninja[(6, 0)] += [('to', box(74, 98.5, 79.8, 110), 'skin', PURPLE), ('to', box(74, 98.5, 78.4, 110), 'pale', PURPLE), ('to', box(73.5, 94.5, 84, 98.8), 'pale', PURPLE)]
ninja[(6, 1)] += [('to', box(98, 123, 106, 130), 'bright', YELLOW)]
ninja[(2, 2)] += [('to', box(77, 100.5, 86.8, 110), 'yellow', PURPLE)]
ninja[(4, 0)] += [('to', box(126, 86, 138, 92.5), 'yellow', PINK)]
ninja[(2, 1)] = [('to', box(108, 125, 116, 131), 'bright', NAVY), ('to', box(108, 125, 116, 131), 'warm', NAVY)]
ninja[(7, 0)] = [('to', box(54.5, 32, 60.6, 40), 'green', WHITE), ('to', box(60.6, 33, 67, 39), 'yellow', BLACK),
                 ('to', box(60.6, 33, 67, 39), 'green', BLACK), ('to', box(83, 45, 88, 51), 'warm', PURPLE)]

# quần cướp biển: mọi khung nâu đen như khung đứng (tô dưới hàng vạt áo)
PANTS = ((10, 8, 8), (182, 146, 138), (220, 178, 168))
HIP = {(2, 1): (60, 120, 125, 157), (2, 2): (60, 122, 120, 157), (3, 1): (60, 108, 125, 148), (4, 0): (60, 114, 115, 146), (4, 1): (60, 104, 115, 146),
       (4, 2): (25, 125, 110, 160), (6, 0): (55, 118, 125, 150), (6, 1): (25, 119, 125, 150), (9, 0): (45, 108, 125, 146),
       (5, 0): (60, 119, 125, 152), (5, 1): (60, 115, 125, 152), (5, 2): (60, 115, 125, 152), (5, 3): (60, 115, 125, 152)}
pirate = {k: [('to', box(*b), 'grey', PANTS)] for k, b in HIP.items()}
pirate[(4, 0)] += [('to', box(97.2, 104.5, 105.8, 111.5), 'pale', ORANGE), ('to', box(81.5, 104.5, 85.8, 114), 'bright', ORANGE)]
pirate[(6, 1)] += [('to', box(57, 115.5, 67.9, 122.5), 'bright', ORANGE), ('to', box(49.5, 98.5, 58, 103), 'pale', RED)]
pirate[(2, 2)] += [('lift', box(77, 103, 84.5, 113), 'dim', (206, 28, 40)), ('lift', box(83.5, 113, 92, 120), 'dim', (255, 152, 58))]

# dây đeo ngực: chép từ khung đứng (bản vẽ 3.1 chỉ có áo trắng)
pirate[(3, 1)] += [('copy', (0, 0), ((88, 108.6), (97, 103.5), (103.4, 103.5), (107.6, 117), (88, 117)), 3, -17)]

SASH = box(45, 102, 80, 133)
samurai = {(1, s): [('mean', SASH, 'yellow', 138)] for s in range(6)}
samurai[(2, 1)] = [('to', box(79, 101, 84.6, 110), 'yellow', WHITE)]
samurai[(2, 3)] = [('lift', box(86.4, 105, 90.4, 111), 'skin', (255, 128, 0))]
samurai[(9, 0)] = [('lift', box(113.5, 98, 120, 105), 'dim', (255, 128, 0))]
# rơi 4.1: đai không có nút thắt: chép nút của khung nhảy 4.0
samurai[(4, 1)] = [('copy', (4, 0), ((85, 96.5), (103.6, 96.5), (103.6, 107), (95, 107.4), (92, 108.4), (85, 107)), -2, -5)]
TOUCH = {'pirate_c_s': pirate, 'ninja_c_s': ninja, 'samurai_c_s': samurai}


def mask(poly):
    """mặt nạ đa giác trên khung 500×500 (gốc dời OFF), lấy mẫu ×4 cho mép theo nửa điểm"""
    m = Image.new('L', (2000, 2000)); ImageDraw.Draw(m).polygon([((x + OFF) * 4, (y + OFF) * 4) for x, y in poly], fill=255)
    return m.resize((500, 500), Image.BOX).point(lambda v: 255 if v > 127 else 0)


def comps(S):
    S = set(S)
    while S:
        st = [S.pop()]; c = list(st)
        while st:
            x, y = st.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if n in S: S.discard(n); st.append(n); c.append(n)
        yield c


def touch(key, get, put):
    """get(act, step) -> khung 500×500 (gốc dời OFF); put(act, step, khung)"""
    for (a, s), ops in TOUCH.get(key, {}).items():
        t = get(a, s)
        for op in ops:
            if op[0] == 'copy':
                _, src, poly, dx, dy = op; f = get(*src); c = Image.new('RGBA', f.size); c.paste(f, (0, 0), mask(poly))
                t.alpha_composite(c.transform(c.size, Image.AFFINE, (1, 0, -dx, 0, 1, -dy))); continue
            px = t.load(); mk = mask(op[1]); mp = mk.load(); bb = mk.getbbox()
            P = [(x, y) for y in range(bb[1], bb[3]) for x in range(bb[0], bb[2]) if mp[x, y] and px[x, y][3] > 200 and KIND[op[2]](*hsv(px[x, y]))]
            if op[0] == 'to':
                for p in P: px[p] = ramp(op[3], hsv(px[p])[2]) + (px[p][3],)
            elif op[0] == 'lift':
                V = sorted(hsv(px[p])[2] for p in P); top = V[len(V) * 2 // 3] if V else 1
                for p in P: px[p] = tuple(round(c * min(1, hsv(px[p])[2] / top)) for c in op[3]) + (px[p][3],)
            else:
                for c in comps(P):
                    g = sorted(px[p][1] for p in c)[len(c) // 2]
                    if len(c) < 12 or g <= op[3]: continue
                    for p in c: r, g_, b, al = px[p]; px[p] = (r, round(g_ * op[3] / g), b, al)
        put(a, s, t)
