"""Mỗi lượt Codex tô lưới lệch màu một chút so với dáng đứng đã duyệt (Cá Nóc 31/12: khung đánh vàng hơn, khung đi đỏ hơn). Ô 1 của lưới
chính là dáng đứng đó, nên so từng điểm ô 1 với ảnh gốc, tính một phép đổi màu tuyến tính, áp cho mọi ô rồi dán lại ô 1 gốc.

  python3 match_stand.py <lưới.png> <lay.json> <dáng đứng Codex.png> <ra.png>"""
import json
import sys

from PIL import Image

from shadow_key import MAGENTA, is_key


def figure_box(im, box):
    px = im.load()
    xs, ys = [], []
    for y in range(box[1], box[3]):
        row = [x for x in range(box[0], box[2]) if not is_key(px[x, y])]
        if len(row) > 2:
            ys.append(y)
            xs += [row[0], row[-1]]
    return min(xs), min(ys), max(xs) + 1, max(ys) + 1


def solve(a, b):
    n = len(a)
    m = [r[:] + [v] for r, v in zip(a, b)]
    for i in range(n):
        p = max(range(i, n), key=lambda r: abs(m[r][i]))
        m[i], m[p] = m[p], m[i]
        for r in range(n):
            if r != i:
                k = m[r][i] / m[i][i]
                m[r] = [u - k * v for u, v in zip(m[r], m[i])]
    return [m[i][n] / m[i][i] for i in range(n)]


def fit(src, dst):
    """hệ số 3×4: màu đích = A·màu nguồn + b, hai lượt, lượt sau bỏ điểm lệch xa (nét lệch chỗ)"""
    pairs = [(p, q) for p, q in zip(src.getdata(), dst.getdata())
             if not is_key(p) and not is_key(q) and min(p[0], p[2]) - p[1] < 40 and min(q[0], q[2]) - q[1] < 40][::7]
    keep, coef = pairs, None
    for _ in range(3):
        a = [[0.0] * 4 for _ in range(4)]
        b = [[0.0] * 4 for _ in range(3)]
        for p, q in keep:
            v = (*p, 255)
            for i in range(4):
                for j in range(4):
                    a[i][j] += v[i] * v[j]
                for c in range(3):
                    b[c][i] += v[i] * q[c]
        for i in range(4):
            a[i][i] += len(keep) * 30                       # kéo nhẹ về giữ nguyên màu
            if i < 3:
                b[i][i] += len(keep) * 30
        coef = [solve(a, b[c]) for c in range(3)]
        def err(pq):
            v = (*pq[0], 255)
            return max(abs(sum(k * u for k, u in zip(coef[c], v)) - pq[1][c]) for c in range(3))
        es = sorted(map(err, pairs))
        cut = max(18, es[int(len(es) * 0.7)])
        keep = [pq for pq in pairs if err(pq) <= cut]
    return coef


def match(im, box, stand, paste=True):
    """im: lưới RGB; box: ô 1; stand: ảnh dáng đứng Codex (RGB). Trả lưới đã đổi màu."""
    fb = figure_box(im, box)
    st = stand.crop(figure_box(stand, (0, 0, *stand.size))).resize((fb[2] - fb[0], fb[3] - fb[1]), Image.LANCZOS)
    coef = fit(im.crop(fb), st)
    print('  bù màu', [[round(v, 2) for v in r] for r in coef])
    out, seen = im.copy(), {}
    data = []
    for p in im.getdata():
        if is_key(p) or min(p[0], p[2]) - p[1] > 40:        # nền, mép lẫn nền
            data.append(p)
            continue
        if p not in seen:
            v = (*p, 255)
            seen[p] = tuple(max(0, min(255, round(sum(k * u for k, u in zip(r, v))))) for r in coef)
        data.append(seen[p])
    out.putdata(data)
    if paste:
        out.paste(MAGENTA, fb)
        out.paste(st, fb[:2])
    return out


if __name__ == '__main__':
    grid, lay, stand, dst = sys.argv[1:5]
    im = Image.open(grid).convert('RGB')
    L = json.load(open(lay))
    fx, fy = im.width / L['size'][0], im.height / L['size'][1]
    x, y, w, h = L['cells'][0]['cell']
    b = (max(0, round(x * fx)), max(0, round(y * fy)), min(im.width, round((x + w) * fx)), min(im.height, round((y + h) * fy)))
    match(im, b, Image.open(stand).convert('RGB')).save(dst)
