"""M30 Tuyết Lĩnh (chép từ M17 ground_cells.py; tham số tone riêng ở cuối): cảnh đất Codex vẽ (ground_scene.py) -> ô game theo dáng bộ 3 (layout_ts3).
python3 ground_cells.py <thư mục cảnh> <ra terrain.png> tx ty gx [độ sâu cỏ]
Không trộn mờ ở mép ô (trộn làm khối đất bị cắt đôi, có bóng ma); thay vào đó:
1. THÂN: một mẫu T 96×96 lặp liền bốn phía, cắt từ vùng thân trong cảnh rộng (96+O)² và khâu chỗ nối bằng đường cắt
   ít lệch nhất (min-cut như image quilting). Ô 19–22, 27, 28, 29 = T cắt theo bóng ô bộ 3 + viền.
2. MẶT: dải G 96×96 lặp ngang (cỏ + đất), phần đất dưới khâu sang T bằng đường cắt có hai đầu khớp nhau,
   nên đáy G = đỉnh T. Ô 6 = G; ô 2 (phiến mỏng) = G cắt theo bóng ô 2.
3. ĐẦU PHIẾN 1, 3, 4, 9 và DỐC 10–13 giữ nét Codex ở chỗ trong cảnh (PICK), mép giáp ô khác khâu sang G/T cùng toạ độ
   bằng đường cắt, nên ô nào giáp ô nào theo luật bộ 3 cũng liền.
4. Vệt rễ vàng Codex vẽ trong đất (trông như vết nứt) bị xoá; viền tối theo mép bóng trong ô + một dải tối nhẹ phía trong.
Ra sheet 768 px: mã bộ 3 giữ nguyên chỗ (1–32), thang 33–37 (ladder_cells.py dán sau); ô không dùng để trống."""
import colorsys
import json
import os
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
import ground_scene as GS
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/map-art')
from postfix import stats

CELL, O = 96, 24
# dốc: 10|11 và 12|13 lấy đúng cặp liền nhau trong cảnh (dải cỏ chéo liền); đáy 10/13 khâu sang đáy ô dốc ngay trên
# ô 11/12 đã chọn (cặp trên-dưới trong luật). Mép dốc giáp mặt phẳng 6 lệch nhẹ (cùng là cỏ trên, đất dưới).
PICK = {1: (7, 4), 3: (7, 8), 4: (4, 0), 9: (3, 13), 10: (2, 3), 11: (2, 4), 13: (2, 11), 12: (2, 10)}
# khâu mép: (mép, nguồn): 'G'/'T' hoặc (hàng, cột) một ô trong cảnh
JOIN = {1: (('r', 'G'),), 3: (('l', 'G'),), 4: (('r', 'G'), ('b', 'T')), 9: (('l', 'G'), ('b', 'T')),
        10: (('b', (1, 4)),), 13: (('b', (1, 10)),), 11: (), 12: ()}
BODY = (19, 20, 21, 22, 27, 28, 29)
# độ sâu (px từ mặt) chỗ dải đường + cỏ Codex vẽ kết thúc; dưới đó là đất (tham số thứ 6, mặc định dải khuôn)
DEEP = GS.BAND


def mag(c):
    return min(c[0], c[2]) - c[1] > 60


def scene_image(d):
    g = json.load(open(d / 'grid.json'))
    grid, px, (ox, oy), size = g['grid'], g['px'], g['origin'], g['size']
    rows, cols = len(grid), len(grid[0])
    im = Image.open(d / 'out.png').convert('RGB').resize(size, Image.LANCZOS)
    im = im.crop((ox, oy, ox + cols * px, oy + rows * px)).resize((cols * CELL, rows * CELL), Image.LANCZOS)
    return grid, im


def nearest_fill(im, bad, ok):
    """Pixel bad(x,y) lấy màu pixel ok gần nhất (vòng vuông nở dần)."""
    p = im.load()
    src = im.copy().load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            if not bad(x, y):
                continue
            best = None
            for d in range(1, 16):
                for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d), (d, d), (-d, -d), (d, -d), (-d, d)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and ok(xx, yy):
                        best = src[xx, yy]
                        break
                if best:
                    break
            if best:
                p[x, y] = best
    return im


# 08/12 bản đất thứ hai (không cỏ, không đá cuội): thân có vệt dung nham vàng cam (M31) / vệt sáng trắng trên băng (M30)
# là chủ ý, không xoá: CLEAN_YELLOW=0 / CLEAN_SNOW=0
CLEAN_YELLOW = os.environ.get('CLEAN_YELLOW', '1') == '1'
CLEAN_SNOW = os.environ.get('CLEAN_SNOW', '1') == '1'


def clean(sc, sa):
    """Magenta lọt trong bóng và vệt vàng (rễ, sỏi) trong đất dưới dải cỏ -> màu đất gần nhất."""
    p, pa = sc.load(), sa.load()
    W, H = sc.size
    depth = [[0] * W for _ in range(H)]             # px tính từ chỗ trống -> đặc gần nhất phía trên
    for x in range(W):
        run = 0
        for y in range(H):
            run = run + 1 if pa[x, y] else 0
            depth[y][x] = run

    def yellow(x, y):
        r, g, b = p[x, y]
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        return 0.07 <= h <= 0.17 and s > 0.3 and v > 0.55

    def snow(x, y):         # M30: mảng tuyết đọng trên đá trong thân lặp lại theo từng ô thành hàng đều (nhìn máy móc)
        r, g, b = p[x, y]
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        return v > 0.78 and s < 0.3

    marks = set()
    for y in range(H):
        for x in range(W):
            if pa[x, y] and depth[y][x] > DEEP + 8 and ((CLEAN_YELLOW and yellow(x, y)) or (CLEAN_SNOW and snow(x, y))):
                marks.add((x, y))
    grown = {(x + dx, y + dy) for x, y in marks for dx in range(-3, 4) for dy in range(-3, 4)}
    bad = lambda x, y: pa[x, y] and (mag(p[x, y]) or (x, y) in grown)
    snap = {(x, y) for y in range(H) for x in range(W) if bad(x, y)}
    nearest_fill(sc, lambda x, y: (x, y) in snap, lambda x, y: pa[x, y] and (x, y) not in snap)
    return sc


def rim_colour(im, a):
    p, pa = im.load(), a.load()
    W, H = im.size
    near = []
    for y in range(1, H - 1, 2):
        for x in range(1, W - 1, 2):
            if pa[x, y] and any(not pa[x + dx, y + dy] for dx in (-3, 0, 3) for dy in (-3, 0, 3)
                                if 0 <= x + dx < W and 0 <= y + dy < H):
                near.append(p[x, y])
    near.sort(key=sum)
    dark = near[:max(1, len(near) // 10)]
    return tuple(sorted(c[i] for c in dark)[len(dark) // 2] for i in range(3))


def diff(a, b):
    return sum((a[i] - b[i]) ** 2 for i in range(3))


def path(cost, lo, hi, wrap=False):
    """Đường cắt ít tốn nhất qua ma trận cost[i][j] (i = bước dọc đường, j = vị trí cắt trong [lo,hi)), mỗi bước lệch
    tối đa 1. wrap: hai đầu lệch nhau tối đa 1 (đường nối vòng của mẫu lặp)."""
    n = len(cost)
    starts = range(lo, hi) if wrap else [None]
    best = None
    for s in starts:
        INF = float('inf')
        acc = [[INF] * (hi) for _ in range(n)]
        prev = [[0] * (hi) for _ in range(n)]
        for j in range(lo, hi):
            if s is None or j == s:
                acc[0][j] = cost[0][j]
        for i in range(1, n):
            for j in range(lo, hi):
                k = min((acc[i - 1][jj], jj) for jj in (j - 1, j, j + 1) if lo <= jj < hi)
                acc[i][j] = k[0] + cost[i][j]
                prev[i][j] = k[1]
        ends = [j for j in range(lo, hi) if s is None or abs(j - s) <= 1]
        e = min(ends, key=lambda j: acc[n - 1][j])
        if best is None or acc[n - 1][e] < best[0]:
            cut = [0] * n
            cut[n - 1] = e
            for i in range(n - 1, 0, -1):
                cut[i - 1] = prev[i][cut[i]]
            best = (acc[n - 1][e], cut)
    return best[1]


def make_T(sc, x0, y0):
    """Mẫu thân lặp bốn phía từ vùng (96+O)² ở (x0,y0)."""
    S = sc.crop((x0, y0, x0 + CELL + O, y0 + CELL + O)).load()
    n = CELL + O
    cut1 = path([[diff(S[CELL + j, r], S[j, r]) for j in range(O)] for r in range(n)], 1, O - 1)
    X = Image.new('RGB', (CELL, n))
    px = X.load()
    for r in range(n):
        for c in range(CELL):
            px[c, r] = S[CELL + c, r] if c < cut1[r] else S[c, r]
    cut2 = path([[diff(px[c, CELL + j], px[c, j]) for j in range(O)] for c in range(CELL)], 1, O - 1, wrap=True)
    T = Image.new('RGB', (CELL, CELL))
    pt = T.load()
    for c in range(CELL):
        for r in range(CELL):
            pt[c, r] = px[c, CELL + r] if r < cut2[c] else px[c, r]
    return T


def make_G(sc, T, x0, y0, lo=46, hi=84):
    """Dải mặt lặp ngang từ vùng (96+O)×96 ở (x0,y0) (y0 = mép trên ô mặt), đất dưới khâu sang T."""
    S = sc.crop((x0, y0, x0 + CELL + O, y0 + CELL)).load()
    cut = path([[diff(S[CELL + j, r], S[j, r]) for j in range(O)] for r in range(CELL)], 1, O - 1)
    G = Image.new('RGB', (CELL, CELL))
    pg, pt = G.load(), T.load()
    for r in range(CELL):
        for c in range(CELL):
            pg[c, r] = S[CELL + c, r] if c < cut[r] else S[c, r]
    cut3 = path([[diff(pg[c, j], pt[c, j]) if lo <= j else 0 for j in range(hi)] for c in range(CELL)], lo, hi,
                wrap=True)
    for c in range(CELL):
        for r in range(cut3[c], CELL):
            pg[c, r] = pt[c, r]
    return G


def join(cell, src, side):
    """Khâu cột/hàng sát mép của ô sang ảnh src cùng toạ độ (ô đích dùng cùng src ở mép đó nên liền)."""
    p, q = cell.load(), src.load()
    if side in 'rl':
        band = range(CELL - O, CELL - 2) if side == 'r' else range(2, O)
        cost = [[diff(p[x, y], q[x, y]) if x in band else 0 for x in range(CELL)] for y in range(CELL)]
        cut = path(cost, band.start, band.stop)
        for y in range(CELL):
            xs = range(cut[y], CELL) if side == 'r' else range(0, cut[y])
            for x in xs:
                p[x, y] = q[x, y]
    else:
        band = range(CELL - O, CELL - 2) if side == 'b' else range(2, O)
        cost = [[diff(p[x, y], q[x, y]) if y in band else 0 for y in range(CELL)] for x in range(CELL)]
        cut = path(cost, band.start, band.stop)
        for x in range(CELL):
            for y in (range(cut[x], CELL) if side == 'b' else range(0, cut[x])):
                p[x, y] = q[x, y]


def body_squares(painted, sa, avoid, n, step=8):
    """n ô vuông 96 px toàn thân đất Codex vẽ thật (trong bóng, không magenta, dưới dải cỏ), không chồng nhau và không
    chồng vùng mẫu avoid; ưu tiên chỗ sâu (xa mặt cỏ)."""
    W, H = sa.size
    pa = sa.load()
    depth = [[0] * W for _ in range(H)]
    for x in range(W):
        run = 0
        for y in range(H):
            run = run + 1 if pa[x, y] else 0
            depth[y][x] = run
    ok = lambda x, y: painted[y][x] and depth[y][x] > DEEP + 10
    taken = [avoid]
    out = []
    for y in range(0, H - CELL, step):
        for x in range(0, W - CELL, step):
            if len(out) == n:
                return out
            box = (x, y, x + CELL, y + CELL)
            if any(not (box[2] <= t[0] or t[2] <= box[0] or box[3] <= t[1] or t[3] <= box[1]) for t in taken):
                continue
            if all(ok(xx, yy) for yy in range(y, y + CELL, 3) for xx in range(x, x + CELL, 3)):
                out.append(box)
                taken.append(box)
    return out


def variant(sc, box, T):
    """Ô thân khác: giữa lấy ở box, bốn mép khâu về T (mọi ô thân chung dải mép nên vẫn ghép tự do)."""
    cell = sc.crop(box)
    for side in 'rltb':
        join(cell, T, side)
    return cell


def body_source(path, sc, sa, painted):
    """08/12 đất chi tiết: Codex vẽ riêng một tấm thân đất kín khung (BODY_SRC). Chỉnh màu tấm về đúng trung bình/độ lệch
    của thân trong cảnh, rồi lấy T ở vùng ÊM nhất (mép ô T lặp ở mọi ô thân nên không được có vệt nổi) và 3 ô biến thể ở
    vùng NHIỀU chi tiết nhất (giữa ô khác nhau, mép khâu về T)."""
    import numpy as np
    from scipy import ndimage
    a = np.asarray(sc.convert('RGB')).astype(float)
    m = np.asarray(sa.convert('L')) > 0
    pm = np.array(painted)
    depth = ndimage.distance_transform_edt(m)
    sel = m & pm & (depth > DEEP + 10)
    ref = a[sel]
    b = np.asarray(Image.open(path).convert('RGB')).astype(float)
    src = b.reshape(-1, 3)
    b = (b - src.mean(0)) / (src.std(0) + 1e-6) * ref.std(0) + ref.mean(0)
    bs = Image.fromarray(b.clip(0, 255).astype('uint8'), 'RGB')
    L = b @ [0.3, 0.59, 0.11]
    e = np.hypot(*np.gradient(L))
    hot = ((b[..., 0] > 200) & (b[..., 1] > 150) & (b[..., 2] < 120)).astype(float)    # vệt dung nham vàng
    odd = (np.abs(L - np.median(L)) > 0.3 * np.median(L)).astype(float)               # khối tối/sáng lạ (đá xám trong băng)
    ener = ndimage.uniform_filter(e, 24) + 60 * ndimage.uniform_filter(hot, 24) + 60 * ndimage.uniform_filter(odd, 24)
    H, W = L.shape
    n = CELL + O
    best, tx, ty = None, 0, 0
    for y in range(8, H - n - 8, 16):
        for x in range(8, W - n - 8, 16):
            # T: mép (dải O ở bốn phía của ô 96) phải êm, giữa cũng không quá nổi
            win = ener[y:y + n, x:x + n]
            s = win.max() + win.mean()
            if best is None or s < best:
                best, tx, ty = s, x, y
    T = make_T(bs, tx, ty)
    boxes, taken = [], [(tx, ty, tx + n, ty + n)]
    cand = sorted(((ener[y + 24:y + 72, x + 24:x + 72].mean(), x, y) for y in range(8, H - CELL - 8, 16)
                   for x in range(8, W - CELL - 8, 16)), reverse=True)
    for _, x, y in cand:
        bx = (x, y, x + CELL, y + CELL)
        if all(bx[2] <= t[0] or t[2] <= bx[0] or bx[3] <= t[1] or t[3] <= bx[1] for t in taken):
            boxes.append(bx)
            taken.append(bx)
        if len(boxes) == 3:
            break
    print('BODY_SRC: T ở', (tx, ty), 'biến thể', boxes)
    return bs, T, boxes


def rim(cell, a, colour, width=2.0, shade=7):
    """Viền theo mép bóng trong ô (mép ô bỏ qua: ô bên cạnh nối tiếp) và dải tối nhẹ phía trong như Codex vẽ."""
    p, pa = cell.load(), a.load()
    out = cell.copy()
    po = out.load()
    R = shade + 1
    for y in range(CELL):
        for x in range(CELL):
            if not pa[x, y]:
                continue
            best = 99.0
            for dy in range(-R, R + 1):
                yy = y + dy
                if not 0 <= yy < CELL:
                    continue
                for dx in range(-R, R + 1):
                    xx = x + dx
                    if 0 <= xx < CELL and not pa[xx, yy]:
                        best = min(best, (dx * dx + dy * dy) ** .5)
            o = p[x, y]
            if best <= width + 1:
                w = 1.0 if best <= width else width + 1 - best
                if sum(o) > sum(colour):
                    po[x, y] = tuple(int(o[i] * (1 - w) + colour[i] * w + .5) for i in range(3))
            elif best <= shade:
                k = 0.86 + 0.14 * (best - width - 1) / (shade - width - 1)
                po[x, y] = tuple(int(o[i] * k + .5) for i in range(3))
    return out


def soft_alpha(a):
    """Alpha khử răng cưa; đệm bằng hàng/cột mép để không ăn vào mép ô."""
    big = Image.new('L', (CELL + 4, CELL + 4))
    pb, pa = big.load(), a.load()
    for y in range(CELL + 4):
        for x in range(CELL + 4):
            pb[x, y] = pa[min(CELL - 1, max(0, x - 2)), min(CELL - 1, max(0, y - 2))]
    return big.filter(ImageFilter.GaussianBlur(0.6)).crop((2, 2, CELL + 2, CELL + 2))


S_TARGET, V_TARGET = None, None      # M30: tuyết + đá băng Codex vẽ đã đúng tông; None = không chỉnh (đo in ra để so)
# 08/12 bản băng thứ hai Codex vẽ quá chói (S 0.84, V 0.98): TONE=0.6,0.88 hạ về gần nền
if os.environ.get('TONE'):
    S_TARGET, V_TARGET = (float(v) for v in os.environ['TONE'].split(','))


def tone_to(im, s_t, v_t):
    """Một đường cong cho cả sheet: nhân S, gamma V để trung vị về (s_t, v_t); mảng phẳng vẫn phẳng."""
    import math
    st = stats(im)
    ks, g = s_t / st['S_med'], math.log(v_t) / math.log(st['V_med'])
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, gg, b, a = px[x, y]
            if not a:
                continue
            h, sv, v = colorsys.rgb_to_hsv(r / 255, gg / 255, b / 255)
            rr, g2, b2 = colorsys.hsv_to_rgb(h, min(1, sv * ks), v ** g)
            px[x, y] = (int(rr * 255 + .5), int(g2 * 255 + .5), int(b2 * 255 + .5), a)
    return im


# Nét tối giữa các khối (khe, viền khối) nhạt bớt: SOFT_LINES=k (0..1) kéo pixel tối hơn vùng quanh nó về màu trung bình
# quanh đó một phần k; chỉ trong ô, trước khi vẽ viền ngoài (rim), nên viền mép đất giữ nguyên.
SOFT_LINES = float(os.environ.get('SOFT_LINES', '0'))


def soften_lines(cell, k):
    import numpy as np
    from scipy.ndimage import uniform_filter
    a = np.asarray(cell.convert('RGB')).astype(float)
    m = np.stack([uniform_filter(a[..., c], 9, mode='wrap') for c in range(3)], -1)
    lum = a @ [0.3, 0.59, 0.11]
    dark = np.clip((m @ [0.3, 0.59, 0.11] - lum) / 40, 0, 1)[..., None]
    return Image.fromarray((a + k * dark * (m - a)).round().clip(0, 255).astype(np.uint8), 'RGB')


def build(d, tx, ty, gx):
    d = Path(d)
    get = GS.cells()
    grid, sc = scene_image(d)
    sa = GS.compose(grid, get)
    ps = sc.load()
    painted = [[not mag(ps[x, y]) for x in range(sc.width)] for y in range(sc.height)]
    before = sc.copy().load()
    sc = clean(sc, sa)
    pc = sc.load()                                  # chỗ đã lấp (sỏi/rễ xoá) nhoè: ô biến thể tránh
    painted = [[painted[y][x] and pc[x, y] == before[x, y] for x in range(sc.width)] for y in range(sc.height)]
    colour = rim_colour(sc, sa)
    k = 0.34 * 255 / max(colour)                    # nét gốc không tối hơn V≈0.26–0.30: nâng viền lên V 0.34 (sau tone ~0.31)
    colour = tuple(min(255, int(c * k)) for c in colour) if k > 1 else colour
    T = make_T(sc, tx, ty)
    body = os.environ.get('BODY_SRC')
    if body:
        bs, T, boxes = body_source(body, sc, sa, painted)
    lo = max(46, DEEP + 4)
    G = make_G(sc, T, gx, CELL, lo, min(CELL - 2, lo + 38))
    cells = {6: G, 2: G, **{k: T for k in BODY}}
    if body:
        srcs = [(bs, box) for box in boxes]
    else:
        boxes = body_squares(painted, sa, (tx, ty, tx + CELL + O, ty + CELL + O), 3)
        print('ô thân khác lấy ở', boxes)
        srcs = [(sc, box) for box in boxes]
    for dx, dy in ((48, 48), (48, 0)):              # cảnh thiếu thân đặc: T dời pha + lật ngang, mép khâu về T
        if len(srcs) < 3:
            r = ImageChops.offset(T, dx, dy).transpose(Image.FLIP_LEFT_RIGHT)
            srcs.append((r, (0, 0, CELL, CELL)))
    for k, (im, box) in zip((20, 21, 22), srcs):
        cells[k] = variant(im, box, T)
    for code, (r, c) in PICK.items():
        cell = sc.crop((c * CELL, r * CELL, (c + 1) * CELL, (r + 1) * CELL))
        for side, src in JOIN[code]:
            if isinstance(src, tuple):
                src = sc.crop((src[1] * CELL, src[0] * CELL, (src[1] + 1) * CELL, (src[0] + 1) * CELL))
            join(cell, G if src == 'G' else T if src == 'T' else src, side)
        cells[code] = cell
    sheet = Image.new('RGBA', (8 * CELL, 5 * CELL), (0, 0, 0, 0))
    for code, cell in cells.items():
        a = GS.alpha(19 if code == 22 else code, get(19 if code == 22 else code))   # 22 gốc có hang: dùng bóng 19
        if SOFT_LINES:
            cell = soften_lines(cell, SOFT_LINES)
        out = rim(cell, a, colour).convert('RGBA')
        out.putalpha(soft_alpha(a))
        i = code - 1
        sheet.paste(out, ((i % 8) * CELL, (i // 8) * CELL))
    return sheet, colour, T, G


if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]
    tx, ty, gx = (int(v) for v in sys.argv[3:6])
    if len(sys.argv) > 6:
        DEEP = int(sys.argv[6])
    sheet, colour, T, G = build(src, tx, ty, gx)
    before = stats(sheet)
    if S_TARGET is not None:
        sheet = tone_to(sheet, S_TARGET, V_TARGET)
    only = os.environ.get('BODY_ONLY')
    if only:
        # cả thân đất dùng đúng một ô (mép ô biến thể khâu về T nên tự lặp liền), giữ bóng (alpha) từng mã. Thay sau TONE:
        # TONE đo trên cả sheet, sheet toàn ô sáng sẽ bị kéo tối hơn bản chủ game đã duyệt
        def box(code):
            i = code - 1
            return ((i % 8) * CELL, (i // 8) * CELL, (i % 8 + 1) * CELL, (i // 8 + 1) * CELL)
        src = sheet.crop(box(int(only)))
        for k in BODY:
            c = src.copy()
            c.putalpha(sheet.crop(box(k)).getchannel('A'))
            sheet.paste(c, box(k)[:2])
    sheet.save(dst)
    print('màu viền', colour, '| trước', before, '| sau', stats(sheet), '->', dst, sheet.size)
