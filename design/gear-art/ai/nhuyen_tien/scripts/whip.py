"""whip.py: cắt master.png thành các mảnh roi ở hạt ngọc nối, rồi dựng roi quất (khung smear) dọc đường cong.
- JOINTS: cột hạt nối trên master (đo cột alpha thấp nhất); chỉ cắt các hàng của hạt (run quanh trục roi), nên sừng
  của đốt bên phải vươn qua cột cắt vẫn liền với đốt của nó.
- mảnh 0 = mũi móc + đốt lam (liền nhau), 1..4 = đốt bạc, vàng đất, đỏ, lục, mảnh cuối = chắn tay + cán + đuôi cán (cứng).
- lash(F, theta_fn): F = phép master -> khung i cho phần cán (đồng dạng); các đốt xếp từ khớp chắn tay ra mũi, mỗi đốt
  là phép đồng dạng khớp phải -> P(s), khớp trái -> P(s + L) trên đường cong góc theta_fn(u), u = s / tổng dài."""
import math
from PIL import Image
import haft

M = Image.open('master.png').convert('RGBA')
WHOLE, _ = haft.joined(M, haft.HAFT['nhuyen_tien'])         # cán liền mẩu đuôi; M giữ khe để đo neo
JOINTS = [129, 189, 247, 307, 367]           # mũi+đốt lam|bạc|vàng đất|đỏ|lục|chắn tay

def _runs(a, x, H):
    r, s = [], None
    for y in range(H + 1):
        v = y < H and a[x, y] > 128
        if v and s is None: s = y
        if not v and s is not None: r.append((s, y - 1)); s = None
    return r

def pieces():
    """-> list (ảnh mảnh cỡ master, khớp trái (x, y), khớp phải (x, y)); mảnh cuối là cán, khớp phải None."""
    W, H = WHOLE.size; a = WHOLE.getchannel('A').load()
    cut = set(); jy = {}
    for x in JOINTS:
        rs = _runs(a, x, H)
        r = max(rs, key=lambda r: r[0])                 # run hạt nối (dưới cùng; run trên là ngọn sừng)
        jy[x] = (r[0] + r[1]) / 2
        for y in range(r[0] - 2, r[1] + 3):
            for dx in (0, 1): cut.add((x + dx, y))
    lab = [[-1] * W for _ in range(H)]; n = 0
    for y in range(H):
        for x in range(W):
            if lab[y][x] >= 0 or a[x, y] == 0 or (x, y) in cut: continue
            st = [(x, y)]; lab[y][x] = n
            while st:
                cx, cy = st.pop()
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if 0 <= nx < W and 0 <= ny < H and lab[ny][nx] < 0 and a[nx, ny] > 0 and (nx, ny) not in cut:
                        lab[ny][nx] = n; st.append((nx, ny))
            n += 1
    # gán mỗi nhãn vào đoạn theo tâm x (đoạn giữa hai khớp); cán = mọi thứ bên phải khớp cuối (cả đuôi cán rời)
    bounds = [0] + JOINTS + [W]
    sx = [0] * n; cn = [0] * n
    for y in range(H):
        for x in range(W):
            if lab[y][x] >= 0: sx[lab[y][x]] += x; cn[lab[y][x]] += 1
    seg = [next(k for k in range(len(bounds) - 1) if sx[i] / cn[i] < bounds[k + 1]) for i in range(n)]
    out = [Image.new('RGBA', WHOLE.size) for _ in range(len(bounds) - 1)]
    src = WHOLE.load(); px = [o.load() for o in out]
    for y in range(H):
        for x in range(W):
            if lab[y][x] >= 0: px[seg[lab[y][x]]][x, y] = src[x, y]
            elif (x, y) in cut:                       # cột cắt: về mảnh bên phải
                k = next(k for k in range(len(bounds) - 1) if x < bounds[k + 1])
                px[k][x, y] = src[x, y]
    res = []
    for k in range(len(out)):
        jl = (bounds[k], jy[bounds[k]]) if k > 0 else None
        jr = (bounds[k + 1], jy[bounds[k + 1]]) if k < len(out) - 1 else None
        res.append((out[k], jl, jr))
    return res

def sim2(p, q, P, Q):
    """đồng dạng p -> P, q -> Q (affine 6 hệ số: X = a x + b y + c, Y = d x + e y + f)."""
    vx, vy = q[0] - p[0], q[1] - p[1]; wx, wy = Q[0] - P[0], Q[1] - P[1]
    k = math.hypot(wx, wy) / math.hypot(vx, vy); t = math.atan2(wy, wx) - math.atan2(vy, vx)
    a, b, d, e = k * math.cos(t), -k * math.sin(t), k * math.sin(t), k * math.cos(t)
    return (a, b, P[0] - a * p[0] - b * p[1], d, e, P[1] - d * p[0] - e * p[1])

def compose(A, B):
    """A ∘ B (B trước)."""
    a, b, c, d, e, f = A; a2, b2, c2, d2, e2, f2 = B
    return (a * a2 + b * d2, a * b2 + b * e2, a * c2 + b * f2 + c, d * a2 + e * d2, d * b2 + e * e2, d * c2 + e * f2 + f)

def ap(A, p): return (A[0] * p[0] + A[1] * p[1] + A[2], A[3] * p[0] + A[4] * p[1] + A[5])

def lash(F, theta_fn, put, stretch=1.0, ext=0.0):
    """F: master -> khung i (cán). theta_fn(u) -> góc (độ) cộng thêm vào hướng roi thẳng (u > 1 khi ext > 0: đường
    ngọn roi vừa quét qua, cho vệt). -> ([(ảnh, lệch)] mũi trước, [(x, y, góc rad, s)] đường cong, tổng dài roi)."""
    P = pieces(); handle, jl_h, _ = P[-1]
    sc = math.hypot(F[0], F[3]) * stretch
    start = ap(F, jl_h)
    d0 = ap(F, (jl_h[0] - 100, jl_h[1])); th0 = math.atan2(d0[1] - start[1], d0[0] - start[0])
    lens = [math.hypot(p[2][0] - p[1][0], p[2][1] - p[1][1]) if p[1] else p[2][0] for p in P[:-1]]
    Ltot = sum(lens) * sc
    # đường cong: tích phân hướng theo độ dài
    pts = [start]; s_list = [0.0]; ds = 0.5; s = 0.0; x, y = start
    curve = []
    while s < Ltot * (1 + ext) + 2:
        th = th0 + math.radians(theta_fn(s / Ltot if ext else min(1, s / Ltot)))
        curve.append((x, y, th, s))
        x += ds * math.cos(th); y += ds * math.sin(th); s += ds; pts.append((x, y)); s_list.append(s)
    def at(s): return pts[min(len(pts) - 1, round(s / ds))]
    res = [put(handle, F)]
    s = 0.0
    for k in range(len(P) - 2, -1, -1):
        im, jl, jr = P[k]; L = lens[k] * sc
        Pr, Pl = at(s), at(s + L)
        if jl is None: jl = (jr[0] - lens[k], jr[1])  # mũi: lấy điểm trái trên cùng hàng khớp
        if F[0] * F[4] - F[1] * F[3] < 0:             # F lật gương (khung 3.1, 4.x): lật đốt qua trục khớp cho khớp với cán
            Rf = (1, 0, 0, 0, -1, 2 * jr[1])
            res.append(put(im, compose(sim2(ap(Rf, jr), ap(Rf, jl), Pr, Pl), Rf)))
        else:
            res.append(put(im, sim2(jr, jl, Pr, Pl)))
        s += L
    return res[::-1], curve, Ltot
