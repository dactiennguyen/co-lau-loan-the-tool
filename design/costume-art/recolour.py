"""recolour.py: đổi màu xanh ngọc của cướp biển sang nhiều màu, mỗi phần một màu, giữ nguyên nét và bóng (chủ game 16/12:
"đừng để màu xanh", "mỗi cái 1 màu khác"). Mỗi điểm có sắc 155–220° được tô lại theo thang màu (tối, giữa, sáng) của phần đó:
độ sáng chọn bậc thang, độ rực chọn pha với trắng (mép khử răng cưa giữ mượt). Chia phần theo từng mảng liền trong khung, so
với chỗ đầu lâu trên mũ (khung quay lưng: so với đỉnh khung): lông mũ, khăn đầu, mắt, đầu lâu, đai + viền áo, ngọc, quần."""
import colorsys
RED = ((84, 8, 18), (206, 32, 44), (240, 74, 66))
WHITE = ((112, 98, 110), (222, 212, 208), (255, 250, 240))
ORANGE = ((118, 34, 6), (238, 96, 24), (255, 152, 58))
GREEN = ((10, 60, 28), (36, 142, 62), (104, 204, 92))
AMBER = ((110, 44, 0), (238, 140, 8), (255, 208, 64))
PANTS = ((20, 16, 18), (74, 52, 44), (110, 80, 64))  # quần (vốn xanh chàm): nâu đen
# chủ game chọn 16/12 ("Số 2" trong 5 cách phối): lông mũ trắng, khăn đỏ, đai + viền áo cam, ngọc lá, mắt hổ phách, đầu lâu trắng
PAL = dict(feather=WHITE, band=RED, body=ORANGE, gem=GREEN, eye=AMBER, skull=WHITE, pants=PANTS)


def is_cyan(p):
    if p[3] < 8: return False
    h, s, v = colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255); h *= 360; return 155 < h < 220 and s > 0.12 and v > 0.12 or 205 < h < 245 and s > 0.3 and 0.12 < v < 0.62


def ramp(r, t):
    a, b, k = (r[0], r[1], t / 0.6) if t < 0.6 else (r[1], r[2], (t - 0.6) / 0.4)
    return [a[i] + (b[i] - a[i]) * k for i in range(3)]


def skin(p): return p[3] > 200 and p[0] > 225 and 165 < p[1] < 235 and 130 < p[2] < 215 and p[0] - p[2] > 30


def parts(im):
    """[(tên phần, [điểm])] của một khung đã cắt bbox"""
    px = im.load(); W, H = im.size
    C = {(x, y) for y in range(H) for x in range(W) if is_cyan(px[x, y])}; left = set(C); out = []
    dark = lambda p: p[3] > 200 and max(p[:3]) < 70
    pants = lambda p: (lambda h, s, v: h * 360 > 196 and v < 0.6)(*colorsys.rgb_to_hsv(px[p][0] / 255, px[p][1] / 255, px[p][2] / 255))
    navy = {p for p in C if pants(p)}
    for p0 in C:
        if p0 not in left: continue
        left.discard(p0); st = [p0]; c = [p0]; kind = p0 in navy
        while st:
            x, y = st.pop()
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1), (x + 1, y + 1), (x - 1, y - 1), (x + 1, y - 1), (x - 1, y + 1)):
                if n in left and (n in navy) == kind: left.discard(n); st.append(n); c.append(n)
        xs = [p[0] for p in c]; ys = [p[1] for p in c]; x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys); w, h = x1 - x0 + 1, y1 - y0 + 1
        name = None
        if kind: name = 'pants'
        elif w < 34 and h < 34 and len(c) > 12:
            ring = [px[x, y] for y in range(max(0, y0 - 3), min(H, y1 + 4)) for x in range(max(0, x0 - 3), min(W, x1 + 4)) if (x, y) not in C]
            n = max(1, len(ring)); sk = sum(skin(q) or (q[3] > 200 and min(q[:3]) > 225) for q in ring) / n; dk = sum(map(dark, ring)) / n
            gold = sum(q[3] > 200 and q[0] > 200 and q[1] > 150 and q[2] < 90 for q in ring) / n
            if gold >= 0.3 and w < 16 and h < 16: name = 'gem'
            elif gold < 0.12 and sk > 0.15: name = 'eye'
            elif gold < 0.12 and dk > 0.6: name = 'skull' if w >= 18 and h >= 16 and len(c) > 0.35 * w * h else 'eye'
        out.append([name, c, sum(xs) / len(c), sum(ys) / len(c), y0, y1])
    cand = [o for o in out if o[0] == 'skull' and o[3] < 70]; sk = max(cand, key=lambda o: len(o[1])) if cand else None
    ky = sk[3] if sk else 42  # quay lưng: mũ cùng cỡ, đầu lâu ở hàng 42 nếu nhìn từ trước
    gems = [o for o in out if o[0] == 'gem']; big = max(gems, key=lambda o: len(o[1])) if gems else None
    for o in out:
        rel = o[3] - ky
        if o[0] == 'gem' and o is not big: o[0] = None  # mảnh đai nhỏ kẹp giữa hai viền vàng ở bước chạy: là đai, không phải ngọc
        if o[0] == 'skull' and o is not sk: o[0] = None
        if o[0] == 'eye' and not (sk and 30 < rel < 84 and abs(o[2] - sk[2]) < 52): o[0] = None  # mép vụn của lông, khăn
        if o[0] is None: o[0] = 'feather' if rel < 14 else 'band' if rel < 74 else 'body'
    return [(o[0], o[1]) for o in out]


def recolour(im):
    """im: RGBA một khung (posesheet.py gọi cho pirate_c_s trước khi xếp tấm)"""
    im = im.copy(); px = im.load()
    for name, c in parts(im):
        for p in c:
            R, G, B, A = px[p]; h, s, v = colorsys.rgb_to_hsv(R / 255, G / 255, B / 255); k = min(1, s / 0.8)
            col = ramp(PAL[name], v); px[p] = tuple(round(col[i] * k + 255 * v * (1 - k)) for i in range(3)) + (A,)
    return im
