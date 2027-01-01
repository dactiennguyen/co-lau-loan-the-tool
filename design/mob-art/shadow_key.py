"""Xoá bóng Codex vẽ dưới chân, ngay trên ảnh nền magenta, trước khi cắt. Dùng cho con có mảng đậm ở nửa dưới thân:
`mob_build.strip_shadow` đoán bóng theo độ tối nên cắn cả đuôi, bàn chân nâu đậm (Rái Cá 31/12: mép đuôi răng cưa).

  python3 shadow_key.py <vào.png> <ra.png> [lay.json] [stand|battle|walk]

Bóng -> magenta, elip từng ô ghi ở <ra.png>.shadow.json; SPECS đặt `shadow_out=True` thì mob_build.cut đọc elip đó thay cho phép đoán;
`shadow_out='rim'` còn chừa viền chân, đuôi nằm trên bóng (nên dùng cho con mới); viền mảnh thì ghi số thay 'rim' (bề dày viền, 2.2).
Lưỡi đao đè lên bóng thì đo nhầm: ghi khoảng ngang của bóng ở `shadow_span.json` cạnh ảnh ra, {"battle": {"0": [x0, x1]}}, điểm ảnh của ảnh vào; ô là dải nhiều hình thì ghi một danh sách khoảng.
Thân đè gần kín bóng thì ghi thẳng elip bốn số [cx, cy, rx, ry]; màu bóng lấy ở mép trái elip, mép đó bị lưỡi đao che thì thêm số thứ năm: x chỗ lấy màu.
Bóng = mảng ngang phẳng, tối, thấp nhất ở 15 % đáy của từng ô; chỉ đổi điểm cùng màu trong đúng elip của nó."""
import json
import sys
from collections import Counter
from pathlib import Path

from PIL import Image, ImageFilter

MAGENTA = (255, 0, 255)


def is_key(p):
    return p[0] > 170 and p[1] < 110 and p[2] > 170


def far(p, q):
    return max(abs(p[i] - q[i]) for i in range(3))


def cell_shadow(px, box, zone=0.15):
    """(màu, elip (cx, cy, rx, ry)) của bóng trong một ô, None nếu không có"""
    x0, y0, x1, y1 = box
    rows = [y for y in range(y0, y1) if sum(not is_key(px[x, y]) for x in range(x0, x1, 5)) >= 2]
    if not rows:
        return None
    top, bot = rows[0], rows[-1]
    seg, rowsets = max(10, (x1 - x0) // 16), {}
    for y in range(max(y0, bot - int((bot - top) * zone)), min(y1, bot + 4)):
        x = x0
        while x < x1:
            p = px[x, y]
            a = x
            if max(p) < 100:
                while x < x1 and far(px[x, y], p) < 14:
                    x += 1
                if x - a >= seg:
                    rowsets.setdefault(y, []).append((a, x, p))
            x = max(x, a + 1)
    if not rowsets:
        return None
    # bóng là mảng tối thấp nhất: lấy màu ở các hàng cuối, không lấy đuôi hay chân đậm ở trên
    low, tally = max(rowsets), Counter()
    for y, runs in rowsets.items():
        if y >= low - max(4, (bot - top) * 0.05):
            for a, b, p in runs:
                tally[tuple(v // 12 for v in p)] += b - a
    col = tuple(v * 12 + 6 for v in tally.most_common(1)[0][0])
    # lưỡi đao, vệt chém chạm đất cùng hàng với bóng (Sa Ngư chém): chỉ giữ cụm cột dày nhất
    count = Counter()
    for y in range(max(y0, low - round((bot - top) * 0.07)), min(y1, low + 6)):
        for x in range(x0, x1):
            if far(px[x, y], col) < 34:
                count[x] += 1
    groups, gap = [], (x1 - x0) * 0.09
    for x in sorted(x for x, n in count.items() if n >= 5):
        if groups and x - groups[-1][1] <= gap:
            groups[-1][1] = x
            groups[-1][2] += count[x]
        else:
            groups.append([x, x, count[x]])
    if groups:
        a, b, _ = max(groups, key=lambda g: g[2])
        x0, x1 = max(x0, a - 12), min(x1, b + 13)
    # hàng rộng nhất = tâm elip. Đi từ đáy lên; bóng dẹt (cao / rộng ~0,1–0,2) nên dừng trước khi tới đuôi hay chân đậm cùng màu
    best, end, y, wide = None, None, min(low + 6, y1 - 1), {}
    while y > y0 and (best is None or y >= end - max((x1 - x0) * 0.035, 0.13 * (best[1] - best[0]))):
        xs = [x for x in range(x0, x1) if far(px[x, y], col) < 34]
        if len(xs) >= 6:
            end = y if end is None else end
            wide[y] = xs[-1] - xs[0]
            if best is None or xs[-1] - xs[0] > best[1] - best[0] + 1:
                best = (xs[0], xs[-1], y)
        elif best is None and y < low - 10:
            return None
        y -= 1
    if not best:
        return None
    a, b, cy = best
    full = [v for v, w in wide.items() if w >= 0.98 * (b - a)]
    cy = (min(full) + max(full)) / 2
    return col, ((a + b) / 2, cy, (b - a) / 2 * 1.02 + 4, max(end - cy, (b - a) * 0.05) * 1.06 + 4)


def crumbs(op, box, most):
    """vụn bóng rời (gạch mảnh ở mép elip) nằm trọn trong vùng bóng"""
    x0, y0, x1, y1 = box
    seen = set()
    for y in range(y0, y1):
        for x in range(x0, x1):
            if (x, y) in seen or op[x, y] == MAGENTA:
                continue
            comp, todo, inside = [], [(x, y)], True
            seen.add((x, y))
            while todo:
                a, b = todo.pop()
                comp.append((a, b))
                inside = inside and x0 < a < x1 - 1 and y0 < b < y1 - 1
                for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                    if x0 <= q[0] < x1 and y0 <= q[1] < y1 and q not in seen and op[q] != MAGENTA and not is_key(op[q]):
                        seen.add(q)
                        todo.append(q)
            if inside and len(comp) <= most and not any(is_key(op[q]) for q in comp):
                for q in comp:
                    op[q] = MAGENTA


def rim_clear(px, op, box, col, ell, T):
    """`shadow_out='rim'`: xoá bóng nhưng chừa T điểm sát mảng màu của thân (viền chân, đuôi, vải đậm nằm trên bóng), rồi loang ra
    phần bóng còn thò ngoài elip (Codex vẽ bóng nghiêng). Xoá cả viền thì giữa bàn chân và bóng khuôn hở ra một khe."""
    cx, cy, rx, ry = ell
    x0, x1 = max(box[0], int(cx - 1.2 * rx)), min(box[2], int(cx + 1.2 * rx) + 2)
    y0, y1 = max(box[1], int(cy - 2 * ry)), min(box[3], int(cy + 2 * ry) + 2)
    # mép lẫn nền; đỏ mâm xôi của thân (Đào Tiên: lam chưa bằng nửa đỏ) không phải nền
    pink = lambda p: min(p[0], p[2]) - p[1] > (22 if p[2] > .6 * p[0] else 60)
    body = Image.new('L', (x1 - x0 + 2 * T, y1 - y0 + 2 * T), 0)
    bp = body.load()
    for y in range(max(box[1], y0 - T), min(box[3], y1 + T)):
        for x in range(max(box[0], x0 - T), min(box[2], x1 + T)):
            p = px[x, y]
            if not is_key(p) and not pink(p) and max(p) >= 60 and far(p, col) >= 45:
                bp[x - x0 + T, y - y0 + T] = 255
    bp = body.filter(ImageFilter.MaxFilter(2 * T + 1)).load()
    free = lambda x, y: is_key(px[x, y]) or pink(px[x, y]) or not bp[x - x0 + T, y - y0 + T]
    seen, todo, n = set(), [], 0
    for y in range(y0, y1):
        for x in range(x0, x1):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0 and free(x, y):
                seen.add((x, y))
                todo.append((x, y))
    while todo:
        x, y = todo.pop()
        n += not is_key(px[x, y])
        op[x, y] = MAGENTA
        if is_key(px[x, y]) and ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 > 1.0:
            continue
        for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if x0 <= q[0] < x1 and y0 <= q[1] < y1 and q not in seen and free(*q):
                seen.add(q)
                todo.append(q)
    return n


def shadow_key(src, dst, lay=None, sheet='stand', rim=0):
    spans = Path(dst).parent / 'shadow_span.json'
    spans = json.load(open(spans)).get(sheet, {}) if spans.exists() else {}
    im = Image.open(src).convert('RGB')
    W, H = im.size
    px = im.load()
    out = im.copy()
    op = out.load()
    boxes = [(0, 0, W, H)]
    if lay:
        L = lay if isinstance(lay, dict) else json.load(open(lay))
        fx, fy = W / L['size'][0], H / L['size'][1]
        boxes = [(max(0, round(x * fx)), max(0, round(y * fy)), min(W, round((x + w) * fx)), min(H, round((y + h) * fy)))
                 for x, y, w, h in (c['cell'] for c in L['cells'])]
    done, ells, strips = [], [], {}
    todo = []                                               # (ô, khoảng) — một ô có thể là dải nhiều hình (Sứa Điện)
    for i, box in enumerate(boxes):
        sp = spans.get(str(i))
        for q in ([None] if sp is None else sp if isinstance(sp[0], list) else [sp]):
            todo.append((i, box if q is None else (q[0], box[1], q[1], box[3]) if len(q) == 2 else box + tuple(q)))
    for i, box in todo:
        found = cell_shadow(px, box) if len(box) == 4 else (px[round(box[8] if len(box) > 8 else box[4] - 0.9 * box[6]), round(box[5])], box[4:8])
        if found and isinstance(spans.get(str(i), [0])[0], list):
            strips.setdefault(i, []).append(list(found[1]))
        if i < len(ells):
            ells[i] = None                                  # dải nhiều hình: không có một elip chung, `strips` giữ từng elip
        else:
            ells.append(list(found[1]) if found else None)
        if not found:
            done.append(None)
            continue
        col, (cx, cy, rx, ry) = found
        if rim:
            f = W / L['size'][0] if lay else 2
            done.append(rim_clear(px, op, box, col, found[1], max(2, round(rim * f))))
            continue
        n = 0
        for y in range(max(box[1], int(cy - ry)), min(box[3], int(cy + ry) + 2)):
            for x in range(max(box[0], int(cx - rx)), min(box[2], int(cx + rx) + 2)):
                k = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
                if k > 1.25:
                    continue
                p = px[x, y]
                if is_key(p):
                    op[x, y] = MAGENTA              # mép bóng nhạt còn sót thành vòng chấm
                    continue
                # trong elip mọi điểm tối là bóng (viền bàn chân mất ở đây thì nằm trên bóng khuôn, không thấy);
                # mép bóng lẫn nền: ám hồng, hay đỏ thẫm không lục
                if far(p, col) < 30 or max(p) < 95 or k > 0.6 and p[1] < 14 or min(p[0], p[2]) - p[1] > 22:
                    op[x, y] = MAGENTA
                    n += 1
        crumbs(op, (max(box[0], int(cx - 1.2 * rx)), max(box[1], int(cy - 2 * ry)), min(box[2], int(cx + 1.2 * rx)), min(box[3], int(cy + 2 * ry))),
               max(12, 0.03 * rx * ry))
        done.append(n)
    # hốc kín (nách, sau vệt đao) ngả tím hồng, chưa đủ gần magenta nên lọt qua bước cắt
    for y in range(H):
        for x in range(W):
            p = op[x, y]
            if p != MAGENTA and min(p[0], p[2]) - p[1] > 75 and abs(p[0] - p[2]) < 90:
                op[x, y] = MAGENTA
    out.save(dst)
    # bề ngang bóng từng ô (theo ảnh ra) cho mob_build.cut: bóng khuôn rộng hơn hẳn thì thu lại
    json.dump(dict(size=[W, H], ells=ells, strips=strips), open(str(dst) + '.shadow.json', 'w'))
    print(str(src).split('/ai/')[-1], 'điểm bóng', done)


if __name__ == '__main__':
    shadow_key(*sys.argv[1:5])
