"""M30 Tuyết Lĩnh, rà "nhìn AI" 08/12: thân đá Codex (khâu min-cut) có mảnh chữ X / mũi tên, đá cụt nửa ở mép ô, nét viền
đứt đoạn -> vẽ lại thân đá bằng code: đá cuội tròn, mỗi viên một nét viền tối đều + một đốm sáng, lặp liền bốn phía.
Giữ nguyên: bóng ô (GS.alpha, như ground_cells), mũ tuyết + nhũ băng của terrain.png cũ (chỉ thay phần đá dưới tuyết).
/opt/homebrew/bin/python3.13 ground_clean.py <terrain cũ> <ra terrain.png>   (sau đó chạy lại ladder_cells.py cho 33–37)

Cách làm:
1. Hạt Poisson trên xuyến 96 px (khoảng cách x nhân AX -> viên đá dẹt ngang). Hạt ngoài vùng giữa CENTER dùng chung cho
   4 biến thể thân 19–22, hạt trong vùng giữa riêng từng biến thể -> dải mép giống hệt nhau, ô nào cạnh ô nào cũng liền.
2. Vẽ ở 4×: khoảng cách tới mép Voronoi lấy min mềm (bo tròn góc), khe < GAP = nét tối; trong viên: dải màu dọc
   sáng trên tối dưới, viền bóng nhẹ nửa dưới, một đốm sáng elip trên-trái theo cỡ viên. Thu về 1× (khử răng cưa).
3. Mỗi ô: thân mới theo toạ độ ô, rim() như cũ theo bóng, rồi dán mũ tuyết cũ (mảng sáng liền khối, lấp lỗ) + nét tối
   1.5 px dưới mép tuyết."""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).parent))
import ground_cells as GC
import ground_scene as GS

CELL, S = 96, 4
AX = 0.8                      # thước ngang: đá rộng hơn cao ~1/0.8
RMIN = 26.0                   # khoảng cách hạt tối thiểu (thước AX)
GAP = 1.15                    # nửa bề rộng khe tối (px 1×)
SOFT = 2.6                    # độ bo góc (min mềm)
BAND = 8                      # dải mép (px) phải giống nhau giữa các biến thể
C_GAP = np.array((22, 38, 70))
C_TOP = np.array((118, 150, 186))
C_BOT = np.array((74, 103, 142))
C_SHADE = np.array((58, 84, 122))
C_HI = np.array((160, 190, 220))
BODY = (19, 20, 21, 22)
SEED = 30


def wrap(d):
    return (d + CELL / 2) % CELL - CELL / 2


def tdist(x, y, sx, sy):
    return np.hypot(wrap(x - sx) * AX, wrap(y - sy))


def center(x, y):
    return 22 <= x < 74 and 22 <= y < 74


def poisson(rng, fixed, region, tries=6000):
    pts = list(fixed)
    for _ in range(tries):
        x, y = rng.uniform(0, CELL, 2)
        if region(x, y) and all(tdist(x, y, a, b) >= RMIN for a, b in pts):
            pts.append((x, y))
    return pts


def fields(seeds, n):
    """Lưới n×n: hạt gần nhất, khoảng cách tới mép Voronoi (đường trung trực đúng, thước AX), vector tới hạt."""
    sx = np.array([p[0] for p in seeds])[:, None, None]
    sy = np.array([p[1] for p in seeds])[:, None, None]
    yy, xx = np.mgrid[0:n, 0:n]
    px, py = (xx + 0.5) * CELL / n, (yy + 0.5) * CELL / n
    vx, vy = wrap(px - sx) * AX, wrap(py - sy)
    D2 = vx * vx + vy * vy
    order = np.argsort(D2, 0)
    idx = order[0]
    take = lambda A, k: np.take_along_axis(A, order[k:k + 1], 0)[0]
    e = []
    for k in range(1, 5):
        L = np.hypot(take(vx, k) - take(vx, 0), take(vy, k) - take(vy, 0))
        e.append((take(D2, k) - take(D2, 0)) / (2 * np.maximum(L, 1e-6)))
    return idx, np.array(e), px, py


def lloyd(seeds, movable, it=6):
    """Dời hạt movable về trọng tâm ô Voronoi của nó (trên xuyến) -> viên đều, tròn hơn."""
    seeds = [list(p) for p in seeds]
    for _ in range(it):
        idx, _, px, py = fields(seeds, CELL)
        for i in movable:
            m = idx == i
            if m.any():
                seeds[i][0] = (seeds[i][0] + wrap(px[m] - seeds[i][0]).mean()) % CELL
                seeds[i][1] = (seeds[i][1] + wrap(py[m] - seeds[i][1]).mean()) % CELL
    return [tuple(p) for p in seeds]


def render(seeds, rng):
    idx, e, px, py = fields(seeds, CELL * S)
    sm = -SOFT * np.log(np.exp(-e / SOFT).sum(0))     # min mềm: góc Voronoi bo tròn
    sx = np.array([p[0] for p in seeds]); sy = np.array([p[1] for p in seeds])
    wgt = np.array([((a * 12.9898 + b * 78.233) * 43758.5453) % 1 for a, b in seeds])   # theo hạt: dải chung giống nhau
    # cỡ viên: nửa khoảng cách tới hạt gần nhất (thước AX)
    nn = np.array([min(tdist(a, b, c, d) for j, (c, d) in enumerate(seeds) if j != i)
                   for i, (a, b) in enumerate(seeds)]) / 2
    r = nn[idx]
    dx, dy = wrap(px - sx[idx]), wrap(py - sy[idx])
    t = np.clip(dy / (r * 0.95), -1, 1)[..., None]
    col = C_TOP * (1 - t) / 2 + C_BOT * (1 + t) / 2
    col = col * (0.95 + 0.10 * wgt[idx])[..., None]                      # mỗi viên một sắc nhẹ
    # viền bóng phía dưới trong viên
    low = np.clip(dy / r, 0, 1) * np.clip(1 - (sm - GAP) / 3.0, 0, 1)
    col = col * (1 - 0.7 * low[..., None]) + C_SHADE * 0.7 * low[..., None]
    top = np.clip(-dy / r, 0, 1) * np.clip(1 - (sm - GAP) / 2.2, 0, 1)            # mép trên viên sáng nhẹ (khối tròn)
    col = col * (1 - 0.45 * top[..., None]) + C_HI * 0.45 * top[..., None]
    # một đốm sáng elip trên-trái
    hx, hy = (dx + 0.30 * r / AX) / (0.26 * r / AX), (dy + 0.45 * r) / (0.13 * r)
    hi = ((hx * hx + hy * hy) < 1) & (sm > GAP + 2.0)
    col[hi] = C_HI
    col[sm < GAP] = C_GAP
    im = Image.fromarray(col.clip(0, 255).astype(np.uint8), 'RGB')
    return im.resize((CELL, CELL), Image.LANCZOS)


def textures():
    """4 biến thể; biến thể 2–4 thử lại bộ hạt riêng tới khi dải mép BAND lệch biến thể 1 không quá 12 (mắt không thấy),
    rồi chép đúng dải mép của biến thể 1 vào."""
    rng = np.random.default_rng(SEED)
    base = poisson(rng, [], lambda x, y: True)
    base = lloyd(base, range(len(base)), 10)
    shared = [p for p in base if not center(*p)]
    band = np.zeros((CELL, CELL), bool)
    band[:BAND] = band[-BAND:] = True
    band[:, :BAND] = band[:, -BAND:] = True
    out, sets = [], []
    for _ in BODY:
        for k in range(400):
            own = base if not out else poisson(rng, shared, center, tries=400)
            if own in sets or len(own) == len(shared):
                continue
            own = lloyd(own, range(len(shared), len(own)), 4)
            im = render(own, rng)
            if not out:
                break
            arr = np.asarray(im).astype(int)
            d = np.abs(arr - np.asarray(out[0]).astype(int))[band].max()
            if d <= 12:
                arr[band] = np.asarray(out[0]).astype(int)[band]
                im = Image.fromarray(arr.astype(np.uint8), 'RGB')
                break
        else:
            raise SystemExit('không tìm được biến thể liền mép')
        sets.append(own)
        out.append(im)
        print('biến thể', len(out), ':', len(shared), 'hạt chung +', len(own) - len(shared), 'hạt riêng, lần thử', k + 1)
    return out


def snow_mask(old):
    """Mũ tuyết + nhũ băng: mảng sáng ít bão hoà, liền khối đủ lớn (đốm sáng trên đá cũ bị bỏ), lấp lỗ, nở 1 px."""
    a = np.asarray(old)
    rgb = a[..., :3].astype(float) / 255
    v = rgb.max(-1)
    s = np.where(v > 0, (v - rgb.min(-1)) / np.maximum(v, 1e-6), 0)
    light = (v > 0.82) & (s < 0.36) & (a[..., 3] > 100)
    lab, n = ndimage.label(light)
    keep = np.zeros_like(light)
    for i in range(1, n + 1):
        m = lab == i
        if m.sum() >= 120:
            keep |= m
    keep = ndimage.binary_fill_holes(keep)
    return ndimage.binary_dilation(keep, iterations=1)


def build(old_path):
    old = Image.open(old_path).convert('RGBA')
    get = GS.cells()
    T = textures()
    colour = tuple(int(v) for v in C_GAP)        # một màu nét cho cả mép bóng, khe đá và mép tuyết
    print('màu viền:', colour)
    sheet = old.copy()
    codes = [c for c in (1, 2, 3, 4, 6, 9, 10, 11, 12, 13, 19, 20, 21, 22, 27, 28, 29)]
    for code in codes:
        i = code - 1
        box = ((i % 8) * CELL, (i // 8) * CELL, (i % 8 + 1) * CELL, (i // 8 + 1) * CELL)
        oc = old.crop(box)
        src = 19 if code == 22 else code
        a = GS.alpha(src, get(src))
        tex = T[BODY.index(code)] if code in BODY else T[code % 4]
        cell = np.asarray(GC.rim(tex, a, colour)).astype(float)
        sn = snow_mask(oc)
        if sn.any():
            ring = ndimage.distance_transform_edt(~sn)
            w = np.clip(2.0 - ring, 0, 1)[..., None] * (ring > 0)[..., None]      # nét 1.5 px dưới mép tuyết
            cell = cell * (1 - w) + np.array(colour) * w
            ocv = np.asarray(oc)[..., :3].astype(float)
            cell[sn] = ocv[sn]
        out = Image.fromarray(cell.clip(0, 255).astype(np.uint8), 'RGB').convert('RGBA')
        out.putalpha(GC.soft_alpha(a))
        sheet.paste(out, box[:2])
        print('ô', code, 'tuyết', int(sn.sum()), 'px')
    return sheet, T


if __name__ == '__main__':
    sheet, T = build(sys.argv[1])
    sheet.save(sys.argv[2])
    if len(sys.argv) > 3:
        strip = Image.new('RGB', (CELL * 4, CELL))
        for i, t in enumerate(T):
            strip.paste(t, (i * CELL, 0))
        strip.save(sys.argv[3])
    print('->', sys.argv[2])
