"""Bố cục map vẽ mới (M16, M17, ...) theo nhịp các map bộ ô 4 gốc (M8, M13): đất chính nhiều gò cao thấp, đảo dài ngắn
khác nhau rải lệch ở mọi độ cao, khoảng một phần ba đảo có bậc dốc lên/xuống 2 hàng giữa trời, đi lên chủ yếu bằng nhảy
(≤ 3 hàng), chỉ chỗ nào nhảy không tới mới có thang; một đỉnh cao có cổng của map.
Mỗi map một `Spec` (layout_m16.py, layout_m17.py). Ghép ô đúng cách họa sĩ ghép trong M13 (bộ ô 4 và các bộ vẽ lại từ nó):
  mặt cỏ 1/2/3 (loại 27), đáy đảo 22/16/17, thân đất 11, dốc lên 7 trên 8 (89), dốc xuống 10 trên 9 (90),
  bậc dốc trên đảo: lên = 7/8/18 + 17, xuống = 10/9/21 + 22; đầu thang 4 (51) trên mặt cỏ, thân thang 5/6 (35).
Kiểm tra tới được: check_reach.py."""
import random
import struct
from dataclasses import dataclass
from pathlib import Path

import check_reach as CR

EMPTY_TYPE = 11
SURF = (1, 2, 3)            # mặt đứng phẳng (map_ai rải vật lên đây)
MID = (2,)                  # mặt giữa đảo: chân vật phải đứng trên đây
TYPE = {1: 27, 2: 27, 3: 27, 4: 51, 5: 35, 6: 35, 7: 89, 10: 90}


@dataclass
class Spec:
    ground: list            # [(cột đầu, cột cuối, hàng mặt cỏ)]; giữa hai đoạn là dốc, mỗi cột lên/xuống đúng một hàng
    buildings: dict         # tên -> (hàng đáy, cột trái, rộng, cao) trên mặt đất phẳng
    summit: tuple           # đỉnh có cổng: (hàng mặt cỏ, cột đầu, cột cuối)
    summit_keep: tuple      # (cột đầu, cột cuối) trên mặt đỉnh dành cho cổng, đèn, cây: thang xuống đi chỗ khác
    seed: int
    rows: int = 30
    cols: int = 150
    island_target: int = 40
    ladder_chance: float = 0.25     # đảo nhảy không tới thì có 25% được nối bằng thang 4–8 hàng


def heights(s):
    h = [None] * s.cols
    for c0, c1, top in s.ground:
        for c in range(c0, c1 + 1):
            h[c] = top
    for c in range(s.cols):
        if h[c] is None:
            l = h[c - 1]
            r = next(h[k] for k in range(c + 1, s.cols) if h[k] is not None)
            h[c] = l + (r > l) - (r < l)
    for c in range(s.cols - 1):
        assert abs(h[c + 1] - h[c]) <= 1, f'dốc quá gắt ở cột {c}'
    return h


def ground(s, code, h):
    for c in range(s.cols):
        t = h[c]
        for r in range(t, s.rows):
            code[r][c] = 11
        code[t][c] = 2
        if c > 0 and h[c - 1] == t + 1:
            code[t][c], code[t + 1][c] = 7, 8
        elif c + 1 < s.cols and h[c + 1] == t + 1:
            code[t][c], code[t + 1][c] = 10, 9


def island_cells(segs):
    """segs = [(hàng mặt cỏ, cột đầu, cột cuối), ...] nối nhau bằng bậc dốc 2 cột, lệch đúng 2 hàng.
    Trả {(r, c): mã} theo đúng cách ghép của M13."""
    cells = {}
    for i, (t, c0, c1) in enumerate(segs):
        for c in range(c0, c1 + 1):
            cells[(t, c)] = 2
            cells[(t + 1, c)] = 16
        if i == 0:
            cells[(t, c0)], cells[(t + 1, c0)] = 1, 22
        if i == len(segs) - 1:
            cells[(t, c1)], cells[(t + 1, c1)] = 3, 17
    for (t, c0, c1), (u, d0, d1) in zip(segs, segs[1:]):
        a = c1 + 1
        assert d0 == a + 2 and abs(u - t) == 2
        if u == t + 2:                          # bậc xuống (M13 hàng 11–14, cột 38–52)
            cells[(t, a)], cells[(t + 1, a)], cells[(t + 2, a)] = 10, 9, 21
            cells[(t + 1, a + 1)], cells[(t + 2, a + 1)], cells[(t + 3, a + 1)] = 10, 9, 22
        else:                                   # bậc lên (M13 hàng 4–7, cột 72–81)
            cells[(t - 1, a)], cells[(t, a)], cells[(t + 1, a)] = 7, 8, 16
            cells[(t - 2, a + 1)], cells[(t - 1, a + 1)], cells[(t, a + 1)], cells[(t + 1, a + 1)] = 7, 8, 18, 17
    return cells


def free(s, code, cells, reserved, h):
    """Ô đảo và vùng quanh nó (2 hàng trên, 2 cột hai bên) phải trống; đáy đảo nằm trên mặt đất (đảo thấp được sát đất
    như M13 hàng 24, vì mặt cỏ đi xuyên được từ dưới)."""
    rs = [r for r, _ in cells]
    cs = [c for _, c in cells]
    r0, r1, c0, c1 = min(rs) - 2, max(rs), min(cs) - 2, max(cs) + 2
    if r0 < 1 or min(cs) < 0 or max(cs) >= s.cols:
        return False
    cols = range(max(0, c0), min(s.cols - 1, c1) + 1)
    if any(h[c] <= r1 for c in cols):
        return False
    if any(code[r][c] or (r, c) in reserved for r in range(r0, r1 + 1) for c in cols):
        return False
    return not any(code[r][c] and r < h[c] for r in range(r1 + 1, r1 + 3) for c in cols if r < s.rows)   # 2 hàng dưới đáy


def jump_ok(cells, seen):
    """Có mặt cỏ của đảo nhảy tới được (lên 1–3 hàng) từ chỗ đã tới."""
    for (t, c), v in cells.items():
        if v not in (1, 2, 3):
            continue
        for k in range(1, CR.JUMP_ROWS + 1):
            for dc in range(-CR.JUMP_DX[k], CR.JUMP_DX[k] + 1):
                if (t + k, c + dc) in seen:
                    return True
    return False


def ladder_for(s, cells, code, seen, reserved, lo=4, hi=8):
    """Thang ngắn nhất từ giữa mặt cỏ phẳng của đảo xuống mặt cỏ phẳng đã tới được bên dưới."""
    best = None
    for (t, c), v in cells.items():
        if v != 2 or cells.get((t, c - 1)) not in (1, 2) or cells.get((t, c + 1)) not in (2, 3):
            continue
        rr = t + 2
        while rr < s.rows and code[rr][c] == 0:
            rr += 1
        if rr < s.rows and code[rr][c] == 2 and code[rr][c - 1] in (1, 2) and code[rr][c + 1] in (2, 3) \
                and (rr, c) in seen and lo <= rr - t <= hi and (best is None or rr - t < best[2] - best[1]) \
                and not any((k, c) in reserved for k in range(t, rr)):
            best = (c, t, rr)
    return best


def put_ladder(code, lad):
    c, top, land = lad
    code[top][c], code[top + 1][c] = 4, 5
    for k in range(top + 2, land):
        code[k][c] = 6


def random_island(s, rng):
    t = rng.randint(4, 24)
    c = rng.randint(0, s.cols - 6)
    n = 1 if rng.random() < 0.6 else rng.choice((2, 2, 3))
    segs = []
    for _ in range(n):
        w = rng.randint(3, 9) if n == 1 else rng.randint(3, 6)
        segs.append((t, c, c + w - 1))
        c += w + 2
        t += rng.choice((-2, 2))
    return segs


def types_of(s, code):
    return [[TYPE.get(code[r][c], EMPTY_TYPE) for c in range(s.cols)] for r in range(s.rows)]


def add_ladders(s, code, islands, reserved):
    """Đảo nào nhảy không tới: thêm thang ngắn nhất từ giữa mặt cỏ phẳng của nó xuống mặt cỏ phẳng bên dưới;
    không thêm được thì bỏ đảo. Lặp tới khi mọi mặt đứng đều tới được."""
    ladders = []
    while True:
        tops, seen = CR.reach(code, types_of(s, code), s.rows, s.cols)
        bad = sorted(CR.islands(tops - seen), key=lambda g: -max(r for r, _ in g))
        if not bad:
            return ladders
        g = bad[0]
        best = None
        for r, c in g:
            if not (0 < c < s.cols - 1) or code[r][c] != 2 or code[r][c - 1] not in (1, 2) \
                    or code[r][c + 1] not in (2, 3):
                continue
            rr = r + 2
            while rr < s.rows and code[rr][c] == 0:
                rr += 1
            if rr < s.rows and code[rr][c] == 2 and code[rr][c - 1] in (1, 2) and code[rr][c + 1] in (2, 3) \
                    and 4 <= rr - r <= 12 and (best is None or rr - r < best[2] - best[1]) \
                    and not any((k, c) in reserved for k in range(r, rr)):
                best = (c, r, rr)
        if best:
            put_ladder(code, best)
            ladders.append(best)
            continue
        for cells in islands:                   # bỏ đảo không lên được
            if any(p in cells for p in g):
                for p in cells:
                    code[p[0]][p[1]] = 0
                islands.remove(cells)
                break
        else:
            raise AssertionError(f'mặt đứng không tới được ở {sorted(g)[:3]} và không phải đảo ngẫu nhiên')


def build(s, seed=None):
    rng = random.Random(s.seed if seed is None else seed)
    code = [[0] * s.cols for _ in range(s.rows)]
    h = heights(s)
    ground(s, code, h)
    reserved = set()
    for name, (bottom, c0, w, hh) in s.buildings.items():
        assert all(h[c] == bottom + 1 for c in range(c0 - 1, c0 + w + 1)), f'{name}: mặt đất dưới nhà phải phẳng'
        reserved |= {(r, c) for r in range(bottom - hh, bottom + 1) for c in range(c0 - 1, c0 + w + 1)}
    t, a, b = s.summit
    reserved |= {(r, c) for r in range(0, t) for c in range(a - 2, b + 3) if c < s.cols}
    reserved |= {(t, c) for c in range(s.summit_keep[0], s.summit_keep[1] + 1)}
    islands = []
    for (r, c), v in island_cells([s.summit]).items():
        code[r][c] = v
    ladders = []
    seen = CR.reach(code, types_of(s, code), s.rows, s.cols)[1]
    tries = 0
    while len(islands) < s.island_target and tries < 40000:
        tries += 1
        segs = random_island(s, rng)
        if any(not (3 <= t <= 24) or c0 < 0 or c1 >= s.cols for t, c0, c1 in segs):
            continue
        cells = island_cells(segs)
        if not free(s, code, cells, reserved, h):
            continue
        lad = None
        if not jump_ok(cells, seen):            # nhảy không tới: thỉnh thoảng cho một thang ngắn, còn lại bỏ
            if rng.random() > s.ladder_chance:
                continue
            for (r, c), v in cells.items():
                code[r][c] = v
            lad = ladder_for(s, cells, code, seen, reserved)
            if not lad:
                for (r, c) in cells:
                    code[r][c] = 0
                continue
        for (r, c), v in cells.items():
            code[r][c] = v
        if lad:
            put_ladder(code, lad)
            ladders.append(lad)
        islands.append(set(cells))
        seen = CR.reach(code, types_of(s, code), s.rows, s.cols)[1]
    ladders += add_ladders(s, code, islands, reserved)
    return code, types_of(s, code), dict(h=h, islands=islands, ladders=ladders)


def save(s, path, ts, far, near, code, types):
    out = b'CLMP\x01' + struct.pack('>HHHHH', ts, far, near, s.rows, s.cols)
    out += bytes(code[r][c] for r in range(s.rows) for c in range(s.cols))
    out += bytes(types[r][c] for r in range(s.rows) for c in range(s.cols))
    out += bytes([1] * (s.rows * s.cols))       # lớp 3: 1 như phần lớn ô của map gốc
    Path(path).write_bytes(out)


def ascii(code):
    return '\n'.join('%2d ' % r + ''.join(
        '.' if not v else '#' if v == 11 else 'H' if v in (4, 5, 6) else '/' if v in (7, 8, 18) else
        '\\' if v in (9, 10, 21) else '=' if v in (1, 2, 3) else '_' if v in (16, 17, 22) else '*'
        for v in code[r]) for r in range(len(code)))


def cli(s):
    import sys
    code, _, info = build(s, int(sys.argv[1]) if len(sys.argv) > 1 else None)
    print(ascii(code))
    print(len(info['islands']), 'đảo,', len(info['ladders']), 'thang')
