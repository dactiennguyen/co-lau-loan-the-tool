"""wfx_hang.py: chạy SAU wfx_elements.py. Khung roi rủ (sheet/hang.json: 7 = 3.1, 8 = 4.0, 9 = 4.1/4.2) được dựng cong,
nên hiệu ứng khung 0 xoay theo affine (thẳng) không khớp. Đổi các sub đó sang mode "smear" (WeaponFx.cs đọc ô riêng theo
sub) và tạo ô: hiệu ứng khung 0 (ô loop đầu của mỗi bậc, đã làm lại bởi wfx_elements) UỐN THEO XƯƠNG roi:
điểm ra = P(s) + d·n(s) trên đường cong khung i, điểm lấy = Q(s/k) + (σ·d/k)·n0 trên trục thẳng khung 0
(k = tỉ lệ affine khuôn, σ = dấu lật gương). Phần cán (s < 0) và quá mũi (s > L) kéo thẳng theo tiếp tuyến.
Ô mới xếp thêm dưới mỗi trang, sửa wfx_89799.json."""
import sys, json, math
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image
import gear_wfx as G

HERE = Path('/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhuyen_tien')
NEW = 89700; WF = HERE / 'wfx'
H = json.loads((HERE / 'sheet/hang.json').read_text())
off = {int(k): v for k, v in json.loads((HERE / 'sheet/frames.json').read_text()).items()}
d = json.loads((WF / f'wfx_{NEW + 99}.json').read_text())
D, STEP, BACK, AHEAD = 70, 0.4, 90, 40          # nửa bề rộng dải, bước, dài phần cán, dài quá mũi (px)

hx0, hy0 = H['hand0']; tx0, ty0 = H['tip0']
L0 = math.hypot(tx0 - hx0, ty0 - hy0); u0 = ((tx0 - hx0) / L0, (ty0 - hy0) / L0)   # hướng trục khung 0 (về mũi)
n0 = (-u0[1], u0[0])

def build_map(fr):
    """-> (x0, y0, W, H, tab) với tab[y][x] = (sx, sy) toạ độ khuôn khung 0, hoặc None."""
    A = fr['A']; k = math.sqrt(abs(A[0] * A[4] - A[1] * A[3]))
    cv = fr['curve']; L = fr['L']
    ni0 = (-math.sin(cv[0][2]), math.cos(cv[0][2]))
    An0 = (A[0] * n0[0] + A[1] * n0[1], A[3] * n0[0] + A[4] * n0[1])
    sg = 1 if An0[0] * ni0[0] + An0[1] * ni0[1] > 0 else -1
    # đường cong theo s (bước 1), nội suy tuyến tính; ngoài [0, L] kéo thẳng
    def P(s):
        if s <= 0: x, y, th, _ = cv[0]; return x + s * math.cos(th), y + s * math.sin(th), th
        j = min(len(cv) - 1, int(s))
        if s >= cv[-1][3]: x, y, th, s1 = cv[-1]; e = s - s1; return x + e * math.cos(th), y + e * math.sin(th), th
        a, b = cv[j], cv[min(j + 1, len(cv) - 1)]; f = (s - a[3]) / ((b[3] - a[3]) or 1)
        return a[0] + f * (b[0] - a[0]), a[1] + f * (b[1] - a[1]), a[2] + f * (b[2] - a[2])
    pts = {}
    s = -BACK
    while s <= L + AHEAD:
        x, y, th = P(s); nx, ny = -math.sin(th), math.cos(th)
        qx, qy = hx0 + u0[0] * s / k, hy0 + u0[1] * s / k
        dd = -D
        while dd <= D:
            ox, oy = round(x + dd * nx), round(y + dd * ny)
            old = pts.get((ox, oy))
            if old is None or abs(dd) < old[2]:
                pts[(ox, oy)] = (qx + sg * dd / k * n0[0], qy + sg * dd / k * n0[1], abs(dd))
            dd += STEP
        s += STEP
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
    x0, y0 = min(xs), min(ys); W, Hh = max(xs) - x0 + 1, max(ys) - y0 + 1
    tab = [[None] * W for _ in range(Hh)]
    for (x, y), v in pts.items(): tab[y - y0][x - x0] = (v[0], v[1])
    return x0, y0, W, Hh, tab

def sample(px, w, h, x, y):
    x0, y0 = math.floor(x), math.floor(y); fx, fy = x - x0, y - y0; acc = [0.0, 0.0, 0.0]
    for dx, dy, wt in ((0, 0, (1 - fx) * (1 - fy)), (1, 0, fx * (1 - fy)), (0, 1, (1 - fx) * fy), (1, 1, fx * fy)):
        X, Y = x0 + dx, y0 + dy
        if 0 <= X < w and 0 <= Y < h:
            c = px[X, Y]; acc[0] += c[0] * wt; acc[1] += c[1] * wt; acc[2] += c[2] * wt
    return tuple(round(v) for v in acc)

MAPS = {int(i): build_map(fr) for i, fr in H['frames'].items()}
for i in MAPS: print('map', i, MAPS[i][:4])
for el in G.ELEMENTS:
    page = Image.open(WF / f'wfx_{NEW + 99}_{el}.png').convert('RGB'); e = d['elements'][el]
    new = []                                        # (sub, tier, ảnh, origin)
    for i, (mx, my, W, Hh, tab) in MAPS.items():
        for tier, frs in e['loop'].items():
            fr = frs[0]; x, y, w, h = fr['rect']; src = page.crop((x, y, x + w, y + h)); sp = src.load()
            ox, oy = fr['origin'][0] + off[0][0], fr['origin'][1] + off[0][1]     # góc ô trong toạ độ khuôn khung 0
            out = Image.new('RGB', (W, Hh)); op = out.load()
            for yy in range(Hh):
                row = tab[yy]
                for xx in range(W):
                    q = row[xx]
                    if q: op[xx, yy] = sample(sp, w, h, q[0] - ox, q[1] - oy)
            bb = out.getbbox() or (0, 0, 1, 1); out = out.crop(bb)
            new.append((i, tier, out, [mx + bb[0] - off[i][0], my + bb[1] - off[i][1]]))
    # xếp các ô mới dưới trang cũ
    pos, h2 = G.pack([im.size for _, _, im, _ in new], page.width)
    P2 = Image.new('RGB', (page.width, page.height + h2)); P2.paste(page, (0, 0))
    for (i, tier, im, org), (x, y) in zip(new, pos):
        P2.paste(im, (x, page.height + y))
        e.setdefault('smear', {}).setdefault(str(i), {})[tier] = {'rect': [x, page.height + y, im.width, im.height], 'origin': org}
    P2.save(WF / f'wfx_{NEW + 99}_{el}.png'); print(el, P2.size, len(new))
for i in MAPS:
    d['subs'][i]['mode'] = 'smear'; d['subs'][i]['affine'] = None; d['subs'][i]['flash'] = None
(WF / f'wfx_{NEW + 99}.json').write_text(json.dumps(d, ensure_ascii=False))
