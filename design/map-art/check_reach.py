"""Kiểm tra mọi mặt đứng được của map đều đi tới được từ mặt đất (không có "đất một mình không nhảy lên được").
Luật lấy từ vật lý remake (games/Assets/Games/Core/Map/PhysicsSpec.cs): lực nhảy 14 (cấp thấp) → cao 105 px ≈ 3 hàng,
chạy 7 px/nhịp; ô loại có cờ Ground (0x10) là mặt đứng, ô 11 (thân đất, vật trang trí) đi xuyên được nên nhảy từ dưới
lên xuyên đảo được. Thang (0x20) nối đầu thang với chân thang.
Chạy: python3 design/map-art/check_reach.py [M8 M13 ...]  (không tham số: out/M16.bin)"""
import struct
import sys
from collections import deque
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
GROUND, LADDER = 0x10, 0x20
SLOPE_UP, SLOPE_DOWN = 0x41, 0x42   # ô dốc bộ 3 (loại 65/66) không có cờ Ground nhưng đi được (TileSpec.cs)
JUMP_ROWS = 3                       # nhảy lên tối đa 3 hàng (105 px, nhân vật cấp thấp)
JUMP_DX = {0: 6, 1: 5, 2: 4, 3: 3}  # lên k hàng (0 = nhảy ngang qua khe) thì với ngang tối đa bao nhiêu cột tới mép đảo
FALL_DX = 4                         # rơi khỏi mép trôi ngang tối đa


def load(path):
    b = Path(path).read_bytes()
    ts, far, near, rows, cols = struct.unpack('>HHHHH', b[5:15])
    n = rows * cols
    code = [list(b[15 + r * cols:15 + (r + 1) * cols]) for r in range(rows)]
    typ = [list(b[15 + n + r * cols:15 + n + (r + 1) * cols]) for r in range(rows)]
    return code, typ, rows, cols


def walk(t):
    return t & GROUND or t & SLOPE_UP == SLOPE_UP or t & SLOPE_DOWN == SLOPE_DOWN


def stand(typ, r, c):
    return walk(typ[r][c]) and (r == 0 or not walk(typ[r - 1][c]))


def reach(code, typ, rows, cols):
    tops = {(r, c) for r in range(rows) for c in range(cols) if stand(typ, r, c)}
    by_col = {}
    for r, c in tops:
        by_col.setdefault(c, []).append(r)
    start = max(tops)                                   # mặt thấp nhất (hàng lớn nhất) = mặt đất
    seen, q = {start}, deque([start])

    def go(p):
        if p in tops and p not in seen:
            seen.add(p)
            q.append(p)

    while q:
        r, c = q.popleft()
        for dc in (-1, 1):                              # đi bộ, kể cả lên/xuống dốc một hàng
            for dr in (0, -1, 1):
                go((r + dr, c + dc))
        if typ[r][c] & LADDER or (r + 1 < rows and typ[r + 1][c] & LADDER):   # leo thang xuống
            rr = r + 1
            while rr < rows and typ[rr][c] & LADDER and not (rr > r + 1 and stand(typ, rr, c)):
                rr += 1
            go((rr, c))
        for dc in range(-FALL_DX, FALL_DX + 1):          # rơi / nhảy xuống
            for rr in by_col.get(c + dc, []):
                if rr > r:
                    go((rr, c + dc))
        for k in range(0, JUMP_ROWS + 1):                # nhảy lên (k = 0: qua khe cùng hàng)
            for dc in range(-JUMP_DX[k], JUMP_DX[k] + 1):
                if 0 <= c + dc < cols:
                    go((r - k, c + dc))
        if r > 0:                                        # leo thang lên: thang ngay trên chỗ đứng
            rr = r - 1
            if typ[r][c] & LADDER or typ[rr][c] & LADDER:
                while rr >= 0 and typ[rr][c] & LADDER and not stand(typ, rr, c):
                    rr -= 1
                go((rr, c))
    return tops, seen


def islands(tops):
    """Gom mặt đứng liền nhau (cùng hàng hoặc lệch 1 hàng ở cột kề) thành từng mảng."""
    left, out = set(tops), []
    while left:
        p = left.pop()
        grp, q = {p}, [p]
        while q:
            r, c = q.pop()
            for dr in (-1, 0, 1):
                for dc in (-1, 1):
                    n = (r + dr, c + dc)
                    if n in left:
                        left.discard(n)
                        grp.add(n)
                        q.append(n)
        out.append(grp)
    return out


def check(path):
    code, typ, rows, cols = load(path)
    tops, seen = reach(code, typ, rows, cols)
    bad = [g for g in islands(tops - seen)]
    name = Path(path).stem
    print(f'{name}: {len(tops)} mặt đứng, {len(tops) - len(seen)} không tới được, {len(bad)} mảng')
    for g in sorted(bad, key=min):
        rs = sorted({r for r, _ in g})
        cs = sorted(c for _, c in g)
        print(f'   hàng {rs[0]}{"–%d" % rs[-1] if len(rs) > 1 else ""}, cột {cs[0]}–{cs[-1]}')
    return not bad


if __name__ == '__main__':
    args = sys.argv[1:] or [str(Path(__file__).parent / 'out' / 'M16.bin')]
    ok = True
    for a in args:
        p = Path(a) if a.endswith('.bin') else ROOT / 'game-server/data/maps' / f'{a}.bin'
        ok &= check(p)
    sys.exit(0 if ok else 1)
