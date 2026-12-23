"""Dựng một map vẽ mới bằng Codex (M16, M17, ...) từ ô đất, nền, nhà, cây, bụi, đèn đã hậu kỳ ở design/map-art/ai/mXX/
(xem docs/remake/map-art.md "Vẽ mới bằng Codex") và bố cục của layout_ai.py. Mỗi map một `Art` (m16_ai.py, m17_ai.py).
Nhà đặt chỗ cố định; cây, bụi, cỏ rải theo seed lên mặt phẳng của đảo và mặt đất như mật độ map gốc.
Ra out/<ts>.png, out/<far>.png, out/<near>.png, out/Mxx.bin, out/Mxx_full.png."""
import random
import shutil
import sys
from dataclasses import dataclass, field
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from kitbash import CELL, OUT, Image, append_cells, flip
import check_reach
import layout_ai as L


@dataclass
class Art:
    name: str               # 'M16'
    ai: Path                # thư mục ảnh đã hậu kỳ
    ts: int                 # mã tileset
    far: int
    near: int
    layout: L.Spec
    names: tuple            # vật (tên file .png trong ai/)
    flips: tuple            # vật có thêm bản lật (tên + '_r')
    trees: list             # [(tên, trọng số)] cây rải
    low: list               # cỏ, bụi rải
    fixed: list             # [(tên, hàng đáy, cột trái)] vật đặt cố định ngoài nhà
    tree_rate: float = 0.45
    low_rate: float = 0.35
    sky: tuple = (246, 214, 190, 255)   # màu nền ảnh xem nhanh
    kit: object = L                     # cách ghép ô: layout_ai (dáng bộ 4) hoặc layout_ts3 (dáng bộ 3)


def objects(a):
    o = {n: Image.open(a.ai / f'{n}.png').convert('RGBA') for n in a.names}
    for n in a.flips:
        o[n + '_r'] = flip(o[n])
    return o


def feet(im):
    """Cột ô nào có chân vật (pixel đặc ở 4 hàng đáy ảnh)."""
    al = im.split()[3]
    return {x // CELL for x in range(im.width) for y in range(im.height - 4, im.height) if al.getpixel((x, y)) > 128}


def fits(s, code, grid, r_bottom, c0, foot=None, kit=L):
    h = len(grid)
    for gr, row in enumerate(grid):
        for gc, v in enumerate(row):
            if not v:
                continue
            r, c = r_bottom - h + 1 + gr, c0 + gc
            if not (0 <= r and 0 <= c < s.cols) or code[r][c]:
                return False
    # chân đứng trên mặt cỏ, không che đầu thang (mã 4); cột có chân vật phải là ô cỏ giữa (mã 2): ô đầu đảo 1/3 bo
    # tròn xuống nên chân phẳng đặt lên đó hở trời ở góc, nhìn như vật bay
    w = len(grid[0])
    return all(c < s.cols and code[r_bottom + 1][c] in (kit.MID if foot is not None and c - c0 in foot else kit.SURF)
               for c in range(c0, c0 + w))


def place(s, code, types, grid, r_bottom, c0, foot=None, kit=L):
    assert fits(s, code, grid, r_bottom, c0, foot, kit), f'không đặt được ở ({r_bottom},{c0})'
    h = len(grid)
    for gr, row in enumerate(grid):
        for gc, v in enumerate(row):
            if v:
                r, c = r_bottom - h + 1 + gr, c0 + gc
                code[r][c] = v
                types[r][c] = kit.EMPTY_TYPE


def flat_runs(s, code, kit=L):
    """Các đoạn mặt cỏ phẳng (mã 1/2/3 liền nhau, ô trên trống): (hàng, cột đầu, cột cuối)."""
    runs = []
    for r in range(1, s.rows):
        c = 0
        while c < s.cols:
            if code[r][c] in kit.SURF and code[r - 1][c] == 0:
                c1 = c
                while c1 + 1 < s.cols and code[r][c1 + 1] in kit.SURF and code[r - 1][c1 + 1] == 0:
                    c1 += 1
                runs.append((r, c, c1))
                c = c1 + 1
            else:
                c += 1
    return runs


def decorate(a, code, types, grids, foots, rng):
    s = a.layout
    names = [n for n, w in a.trees for _ in range(w)]
    placed = []
    for r, c0, c1 in flat_runs(s, code, a.kit):
        c = c0 + rng.randint(0, 1)
        while c <= c1:
            roll = rng.random()
            name = rng.choice(names) if roll < a.tree_rate else rng.choice(a.low) if roll < a.tree_rate + a.low_rate \
                else None
            w = len(grids[name][0]) if name else 1
            if name and c + w - 1 <= c1 and fits(s, code, grids[name], r - 1, c, foots[name], a.kit):
                place(s, code, types, grids[name], r - 1, c, foots[name], a.kit)
                placed.append((name, r - 1, c))
                c += w + rng.randint(0, 2)
            else:
                c += 1
    return placed


def build(a):
    s = a.layout
    OUT.mkdir(exist_ok=True)
    objs = objects(a)
    names = list(objs)
    sheet, cells = append_cells(Image.open(a.ai / 'terrain.png').convert('RGBA'), [objs[n] for n in names])
    grids = {n: cells[i] for i, n in enumerate(names)}
    foots = {n: feet(objs[n]) for n in names}
    top = max(v for g in cells for row in g for v in row)
    assert top <= 255, f'mã ô {top} vượt 255'
    sheet.save(OUT / f'{a.ts}.png')
    shutil.copy(a.ai / f'{a.far}.png', OUT / f'{a.far}.png')
    shutil.copy(a.ai / f'{a.near}.png', OUT / f'{a.near}.png')
    code, types, info = a.kit.build(s)
    for name, (bottom, c0, _, _) in s.buildings.items():
        place(s, code, types, grids[name], bottom, c0, kit=a.kit)
    for name, r, c in a.fixed:
        place(s, code, types, grids[name], r, c, foots[name], a.kit)
    placed = decorate(a, code, types, grids, foots, random.Random(s.seed))
    a.kit.save(s, OUT / f'{a.name}.bin', a.ts, a.far, a.near, code, types)
    print(f'{a.ts}.png', sheet.size, 'mã ô tới', top, '| đảo', len(info['islands']), '| thang', len(info['ladders']),
          '| vật rải', len(placed))
    assert check_reach.check(OUT / f'{a.name}.bin')
    render(a, code, sheet)
    return code, placed


def render(a, code, sheet, scale=0.5):
    """Ảnh toàn map (nền dán phẳng, không parallax) để xem nhanh."""
    s = a.layout
    W, H = s.cols * CELL, s.rows * CELL
    per = sheet.width // CELL
    im = Image.new('RGBA', (W, H), a.sky)
    far = Image.open(OUT / f'{a.far}.png').convert('RGBA')
    far = far.resize((far.width * 2, far.height * 2))
    near = Image.open(OUT / f'{a.near}.png').convert('RGBA')
    near = near.resize((near.width * 2, near.height * 2))
    for x in range(0, W, far.width):
        im.alpha_composite(far, (x, 0))
    for x in range(0, W, near.width):
        im.alpha_composite(near, (x, H - near.height))
    for r in range(s.rows):
        for c in range(s.cols):
            t = code[r][c]
            if t:
                i = t - 1
                im.alpha_composite(sheet.crop(((i % per) * CELL, (i // per) * CELL, (i % per + 1) * CELL,
                                               (i // per + 1) * CELL)), (c * CELL, r * CELL))
    im.resize((int(W * scale), int(H * scale)), Image.LANCZOS).convert('RGB').save(OUT / f'{a.name}_full.png')
