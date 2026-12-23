"""Bố cục map vẽ mới trên dáng ô bộ 3 gốc (M9, M12: phiến đất nổi có mép nhỏ giọt, dốc chéo 45°, thang dây leo), cho
những map muốn loại đất khác bộ 4 (M17). Cùng `Spec` với layout_ai.py; map_ai.py dùng module này qua `Art.kit`.
Cách ghép học từ M9/M12 (mã ô bộ 3; thang ở sheet mới dời từ 49–53 về 33–37):
  phiến dày: mặt 4 6..6 9 (loại 31), thân 19/20/21/22, hàng đáy 27 28..28 29; mỗi hàng thân có mép 27 trái, 29 phải,
    hàng dưới hẹp dần (ô thân có ô thân bên dưới là 19..22, không có là 28); phiến mỏng 1 2..2 3 (ô có mép nhỏ giọt sẵn),
    mặt phiến không có thân bên dưới dùng 2; thân mặt đất loại 80 (như M9), thân đảo loại 72 (như M12);
  dốc lên (cao dần sang phải) mỗi cột một ô 10 (loại 65) và ô 11 (80) ngay dưới; dốc xuống 13 (66) và 12 (80) dưới;
    dốc nối hai mặt cách nhau d hàng chiếm đúng d cột, ô dốc ở các hàng từ mặt cao tới mặt thấp - 1;
  thang: đầu 33 (ô 49 gốc, loại 63) thay ô 6 giữa hai ô 6, thân trong đất 34 (50), ở hàng đáy 35 (51), giữa trời 36 (52),
    chân 37 (53) ở ô ngay trên mặt dưới (loại 35).
Kiểm tra tới được: check_reach.py (đã tính ô dốc là mặt đi được)."""
import random

import check_reach as CR
import layout_ai as A

Spec = A.Spec
save = A.save
EMPTY_TYPE = 72
SURF = (1, 2, 3, 4, 6, 9)           # mặt đứng phẳng
MID = (2, 6)                        # mặt phẳng giữa phiến (chân vật đặt được)
SLOPE = (10, 13)
LAD_TOP, LAD_BODY, LAD_DRIP, LAD_AIR, LAD_FOOT = 33, 34, 35, 36, 37
BODY = (19, 19, 19, 21, 22, 20)
BODIES = (19, 20, 21, 22, 27, 28, 29)
TYPE = {**{c: 31 for c in SURF}, 10: 65, 13: 66, 11: 80, 12: 80, LAD_TOP: 63,
        LAD_BODY: 35, LAD_DRIP: 35, LAD_AIR: 35, LAD_FOOT: 35}


def chunk(cells, body, t, c0, c1, depth, rng, open_l, open_r, edge_l=False, edge_r=False):
    """Một phiến: mặt hàng t, cột c0..c1, `depth` hàng thân thu hẹp dần (0 = phiến mỏng). Ghi vào cells; ô thân vào body.
    open_*: đầu phiến tự do (bo 1/3 hoặc 4/9); bên giáp dốc thì không bo; edge_*: chạm mép map, thân không thu."""
    rows = []
    l, r = c0, c1
    for k in range(depth):
        # hàng thân thứ hai trở đi luôn thu 1 cột (M9/M12 không bao giờ có 27 trên 27, 29 trên 29: đáy 27 khuyết góc
        # trái, đỉnh 27 đặc -> chồng lên thành gờ phẳng không viền). rng.choice giữ lại để chuỗi ngẫu nhiên như cũ.
        tl = 0 if edge_l else (rng.random() < .3 if open_l else 0) if k == 0 else min(1, 1 + rng.choice((0, 1, 1)))
        tr = 0 if edge_r else (rng.random() < .3 if open_r else 0) if k == 0 else min(1, 1 + rng.choice((0, 1, 1)))
        if r - tr - (l + tl) < 1:
            break
        l, r = l + tl, r - tr
        rows.append((l, r))
    for k, (l, r) in enumerate(rows):
        nxt = rows[k + 1] if k + 1 < len(rows) else None
        for c in range(l, r + 1):
            if c == l and not edge_l:
                v = 27
            elif c == r and not edge_r:
                v = 29
            else:
                v = rng.choice(BODY) if nxt and nxt[0] <= c <= nxt[1] else 28
            cells[(t + 1 + k, c)] = v
            body.add((t + 1 + k, c))
    for c in range(c0, c1 + 1):
        has = bool(rows) and rows[0][0] <= c <= rows[0][1]
        v = 6 if has else 2
        if c == c0 and open_l:
            v = 4 if has else 1
        if c == c1 and open_r:
            v = 9 if has else 3
        cells[(t, c)] = v


def slope(cells, t1, a, t2):
    """Dốc từ mặt hàng t1 (bên trái, mặt kết thúc ở cột a-1) tới mặt hàng t2 (bên phải, bắt đầu ở cột a+d)."""
    d = abs(t1 - t2)
    for k in range(d):
        if t2 < t1:                                     # lên
            cells[(t1 - 1 - k, a + k)], cells[(t1 - k, a + k)] = 10, 11
        else:                                           # xuống
            cells[(t1 + k, a + k)], cells[(t1 + 1 + k, a + k)] = 13, 12


def piece(segs, depths, rng, edges=(False, False)):
    """Các mặt nối nhau bằng dốc: segs = [(hàng, cột đầu, cột cuối)], giữa hai mặt cách nhau d hàng là đúng d cột dốc."""
    cells, body = {}, set()
    for i, ((t, c0, c1), dp) in enumerate(zip(segs, depths)):
        chunk(cells, body, t, c0, c1, dp, rng, open_l=i == 0 and not edges[0], open_r=i == len(segs) - 1 and not edges[1],
              edge_l=i == 0 and edges[0], edge_r=i == len(segs) - 1 and edges[1])
    for (t, c0, c1), (u, d0, d1) in zip(segs, segs[1:]):
        assert d0 - c1 - 1 == abs(u - t) > 0, f'dốc {t}->{u} cần {abs(u - t)} cột, có {d0 - c1 - 1}'
        slope(cells, t, c1 + 1, u)
    return cells, body


def ground_segs(s):
    return [(t, c0, c1) for c0, c1, t in s.ground]


def heights(s):
    """Hàng mặt đi được của từng cột mặt đất (ô dốc tính hàng ô dốc)."""
    h = [None] * s.cols
    segs = ground_segs(s)
    for t, c0, c1 in segs:
        for c in range(c0, c1 + 1):
            h[c] = t
    for (t, c0, c1), (u, d0, d1) in zip(segs, segs[1:]):
        for k in range(d0 - c1 - 1):
            h[c1 + 1 + k] = (t - 1 - k) if u < t else (t + k)
    return h


def types_of(s, code, gbody):
    return [[(80 if (r, c) in gbody else 72) if code[r][c] in BODIES else TYPE.get(code[r][c], EMPTY_TYPE)
             for c in range(s.cols)] for r in range(s.rows)]


def jump_ok(cells, seen):
    for (t, c), v in cells.items():
        if v not in SURF + SLOPE:
            continue
        for k in range(1, CR.JUMP_ROWS + 1):
            for dc in range(-CR.JUMP_DX[k], CR.JUMP_DX[k] + 1):
                if (t + k, c + dc) in seen:
                    return True
    return False


def ladder_at(s, code, r, c, reserved, lo=4, hi=12):
    """Thang từ ô 6 (giữa hai ô 6, có thân liền bên dưới tới hàng đáy) xuống mặt phẳng giữa phiến bên dưới."""
    if not (0 < c < s.cols - 1) or code[r][c] != 6 or code[r][c - 1] != 6 or code[r][c + 1] != 6:
        return None
    db = r + 1
    if code[db][c] not in BODIES:
        return None
    while db + 1 < s.rows and code[db + 1][c] in BODIES:
        db += 1
    if code[db][c] not in (27, 28, 29) and code[db][c] != 28:
        pass
    land = db + 1
    while land < s.rows and code[land][c] == 0:
        land += 1
    if land >= s.rows or land - 1 <= db or code[land][c] not in MID or code[land][c - 1] not in SURF \
            or code[land][c + 1] not in SURF or not lo <= land - r <= hi:
        return None
    if any((k, c) in reserved for k in range(r, land)):
        return None
    return c, r, db, land


def put_ladder(code, lad):
    c, top, db, land = lad
    code[top][c] = LAD_TOP
    for k in range(top + 1, db):
        code[k][c] = LAD_BODY
    code[db][c] = LAD_DRIP
    for k in range(db + 1, land - 1):
        code[k][c] = LAD_AIR
    code[land - 1][c] = LAD_FOOT


def random_island(s, rng):
    t = rng.randint(4, 23)
    c = rng.randint(0, s.cols - 6)
    n = 1 if rng.random() < 0.6 else rng.choice((2, 2, 3))
    segs, depths = [], []
    for _ in range(n):
        w = rng.randint(3, 9) if n == 1 else rng.randint(3, 6)
        segs.append((t, c, c + w - 1))
        depths.append(rng.choice((0, 1, 1, 1, 2, 2, 3)) if w >= 3 else 0)
        d = rng.choice((2, 2, 3))
        c += w + d
        t += rng.choice((-d, d))
    return segs, depths


def add_ladders(s, code, gbody, islands, reserved):
    ladders = []
    while True:
        tops, seen = CR.reach(code, types_of(s, code, gbody), s.rows, s.cols)
        bad = sorted(CR.islands(tops - seen), key=lambda g: -max(r for r, _ in g))
        if not bad:
            return ladders
        g = bad[0]
        cands = [lad for r, c in g if (lad := ladder_at(s, code, r, c, reserved, hi=18))]
        if cands:
            best = min(cands, key=lambda l: l[3] - l[1])
            put_ladder(code, best)
            ladders.append(best)
            continue
        for cells in islands:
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
    segs = ground_segs(s)
    depths = [min(s.rows - 1 - t, rng.choice((2, 3, 3))) for t, _, _ in segs]
    cells, gbody = piece(segs, depths, rng, edges=(True, True))
    for (r, c), v in cells.items():
        code[r][c] = v
    h = heights(s)
    reserved = set()
    for name, (bottom, c0, w, hh) in s.buildings.items():
        assert all(h[c] == bottom + 1 for c in range(c0 - 1, c0 + w + 1)), f'{name}: mặt đất dưới nhà phải phẳng'
        reserved |= {(r, c) for r in range(bottom - hh, bottom + 1) for c in range(c0 - 1, c0 + w + 1)}
    t, a, b = s.summit
    reserved |= {(r, c) for r in range(0, t) for c in range(a - 2, b + 3) if c < s.cols}
    reserved |= {(t, c) for c in range(s.summit_keep[0], s.summit_keep[1] + 1)}
    sc, _ = piece([s.summit], [3], rng)
    for (r, c), v in sc.items():
        code[r][c] = v
    islands, ladders = [], []
    seen = CR.reach(code, types_of(s, code, gbody), s.rows, s.cols)[1]
    tries = 0
    while len(islands) < s.island_target and tries < 40000:
        tries += 1
        isegs, idep = random_island(s, rng)
        if any(not (3 <= t <= 23) or c0 < 0 or c1 >= s.cols for t, c0, c1 in isegs):
            continue
        cells, _ = piece(isegs, idep, rng)
        if not A.free(s, code, cells, reserved, h):
            continue
        lad = None
        if not jump_ok(cells, seen):
            if rng.random() > s.ladder_chance:
                continue
            for (r, c), v in cells.items():
                code[r][c] = v
            cands = [l for (r, c), v in cells.items() if v == 6 and (l := ladder_at(s, code, r, c, reserved, hi=8))]
            if not cands:
                for p in cells:
                    code[p[0]][p[1]] = 0
                continue
            lad = min(cands, key=lambda l: l[3] - l[1])
        for (r, c), v in cells.items():
            code[r][c] = v
        if lad:
            put_ladder(code, lad)
            ladders.append(lad)
        islands.append(set(cells))
        seen = CR.reach(code, types_of(s, code, gbody), s.rows, s.cols)[1]
    ladders += add_ladders(s, code, gbody, islands, reserved)
    return code, types_of(s, code, gbody), dict(h=h, islands=islands, ladders=ladders)


def ascii(code):
    return '\n'.join('%2d ' % r + ''.join(
        '.' if not v else 'H' if 33 <= v <= 37 else '/' if v == 10 else '\\' if v == 13 else
        '=' if v in SURF else '#' if v in (19, 20, 21, 22, 11, 12) else '_' if v in (27, 28, 29) else '*'
        for v in code[r]) for r in range(len(code)))


def cli(s):
    import sys
    code, _, info = build(s, int(sys.argv[1]) if len(sys.argv) > 1 else None)
    print(ascii(code))
    print(len(info['islands']), 'đảo,', len(info['ladders']), 'thang')
