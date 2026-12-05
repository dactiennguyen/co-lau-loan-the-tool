"""Ghép nhà từ mảnh art gốc: lấy nhà đã ráp sẵn trong map gốc hoặc cắt ô trong tileset,
khoét, vẽ viền màu ở mép khoét, đổi màu, rồi thêm ô vào cuối tileset mới và đặt vào layout.
Xem docs/remake/map-art.md#3-vẽ-nhà."""
import colorsys
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
G = ROOT / "games/Assets/GameAssets/maps"
MAPS = ROOT / "game-server/data/maps"
FONT = ROOT / "games/Assets/GameAssets/fonts/ttf/barmene_bold.ttf"
OUT = Path(__file__).parent / "out"
CELL = 96
EMPTY = {0, 11, 15, 72}          # loại ô trống (ts1/2/4/6/7/9/13: 11 hoặc 15; ts3/5: 72)


def sheet(ts):
    return Image.open(G / f"{ts}.png").convert("RGBA")


def load_bin(path):
    b = bytearray(Path(path).read_bytes())
    ts, far, near, rows, cols = struct.unpack_from(">5H", b, 5)
    return b, ts, rows, cols


def grab(mid, r0, r1, c0, c1, keep=None):
    """Nhà đã ráp trong map gốc: ô hàng r0..r1, cột c0..c1 (gồm cả hai đầu), chỉ lấy ô loại trống.
    keep(r, c, code) -> bool để bỏ bớt ô (cây, cỏ của nhà bên cạnh)."""
    b, ts, rows, cols = load_bin(MAPS / f"{mid}.bin")
    n = rows * cols
    sh = sheet(ts)
    per = sh.width // CELL
    im = Image.new("RGBA", ((c1 - c0 + 1) * CELL, (r1 - r0 + 1) * CELL))
    for r in range(r0, r1 + 1):
        for c in range(c0, c1 + 1):
            t = b[15 + r * cols + c]
            if not t or b[15 + n + r * cols + c] not in EMPTY:
                continue
            if keep and not keep(r, c, t):
                continue
            i = t - 1
            box = ((i % per) * CELL, (i // per) * CELL, (i % per + 1) * CELL, (i // per + 1) * CELL)
            im.alpha_composite(sh.crop(box), ((c - c0) * CELL, (r - r0) * CELL))
    return im


def crop(ts, box):
    """Cắt theo pixel từ tileset gốc."""
    return sheet(ts).crop(box)


def clear(im, boxes):
    """Xoá các vùng (x0, x1, y0, y1); trả về tập pixel vừa bị xoá để vẽ viền."""
    p = im.load()
    cut = set()
    for x0, x1, y0, y1 in boxes:
        for y in range(y0, y1):
            for x in range(x0, x1):
                if p[x, y][3]:
                    cut.add((x, y))
                p[x, y] = (0, 0, 0, 0)
    return cut


def outline(im, cut, width=2):
    """Viền màu ở mép khoét: pixel sát mép tối còn 0.38 value, pixel thứ hai 0.6, tăng saturation.
    Nét gốc là nét màu theo vật, không đen."""
    p = im.load()
    W, H = im.size
    near = {}
    for (x, y) in cut:
        for dy in range(-width, width + 1):
            for dx in range(-width, width + 1):
                q = (x + dx, y + dy)
                if 0 <= q[0] < W and 0 <= q[1] < H and p[q][3] == 255:
                    near[q] = min(near.get(q, 9), max(abs(dx), abs(dy)))
    for (x, y), d in near.items():
        r, g, b, a = p[x, y]
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        r2, g2, b2 = colorsys.hsv_to_rgb(h, min(1, s * 1.25 + 0.1), v * (0.38 if d == 1 else 0.6))
        p[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)


def split(im, is_top, y_lo, y_hi, smooth=31):
    """Tách mái khỏi thân theo từng cột: đi từ y_lo xuống, ranh giới là pixel đầu tiên có 3 pixel liền
    không thuộc mái (is_top(h, s, v) sai, bỏ qua pixel trong suốt); không gặp thì ranh ở y_hi.
    Trả về (phần trên, phần dưới, tập pixel cắt của phần trên, tập pixel cắt của phần dưới)."""
    W, H = im.size
    p = im.load()

    def top(x, y):
        r, g, b, a = p[x, y]
        return a < 40 or is_top(*colorsys.rgb_to_hsv(r / 255, g / 255, b / 255))
    raw = []
    for x in range(W):
        b = y_hi
        for y in range(y_lo, min(y_hi, H - 3)):
            if not any(top(x, y + k) for k in range(3)):
                b = y
                break
        raw.append(b)
    # trung vị theo cửa sổ để ranh giới liền, không răng cưa theo từng cột
    bound = [sorted(raw[max(0, x - smooth // 2):x + smooth // 2 + 1])[len(raw[max(0, x - smooth // 2):x + smooth // 2 + 1]) // 2]
             for x in range(W)]
    return cut_at(im, bound)


def cut_at(im, bound):
    """Cắt ảnh theo ranh giới bound[x] (pixel y >= bound[x] thuộc phần dưới).
    Trả về (phần trên, phần dưới, tập pixel cắt của phần trên, tập pixel cắt của phần dưới)."""
    W, H = im.size
    up, down = im.copy(), im.copy()
    pu, pd = up.load(), down.load()
    cut_u, cut_d = set(), set()
    for x in range(W):
        b = bound[x]
        for y in range(H):
            if y >= b:
                if pu[x, y][3]:
                    cut_u.add((x, y))
                pu[x, y] = (0, 0, 0, 0)
            else:
                if pd[x, y][3]:
                    cut_d.add((x, y))
                pd[x, y] = (0, 0, 0, 0)
    return up, down, cut_u, cut_d


def line(W, pts):
    """Ranh giới cắt từ các điểm (x, y) nối thẳng, dùng cho cut_at; ngoài hai đầu giữ y của điểm đầu/cuối."""
    pts = sorted(pts)
    out = []
    for x in range(W):
        if x <= pts[0][0]:
            out.append(pts[0][1])
        elif x >= pts[-1][0]:
            out.append(pts[-1][1])
        else:
            for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
                if x0 <= x <= x1:
                    out.append(round(y0 + (y1 - y0) * (x - x0) / (x1 - x0)))
                    break
    return out


def trim(im):
    return im.crop(im.getbbox())


def flip(im):
    return im.transpose(Image.FLIP_LEFT_RIGHT)


def sign(text, width, size=22):
    """Biển hiệu: viền trái/phải biển "Tửu Quán" (tileset 13) + một cột nền kéo dài, chữ font game."""
    s = crop(13, (508, 883, 652, 922))
    sw, sh = s.size
    board = Image.new("RGBA", (width, sh))
    board.paste(s.crop((0, 0, 14, sh)), (0, 0))
    for x in range(14, width - 14):
        board.paste(s.crop((16, 0, 17, sh)), (x, 0))
    board.paste(s.crop((sw - 14, 0, sw, sh)), (width - 14, 0))
    d = ImageDraw.Draw(board)
    f = ImageFont.truetype(str(FONT), size)
    bb = d.textbbox((0, 0), text, font=f, stroke_width=2)
    d.text(((width - (bb[2] - bb[0])) // 2 - bb[0], (sh - (bb[3] - bb[1])) // 2 - bb[1]), text, font=f,
           fill=(240, 214, 160), stroke_width=2, stroke_fill=(92, 28, 22))
    return board


class Canvas:
    """Khung w×h ô; đặt mảnh theo pixel, gốc ở góc trên trái. bottom(img, x) đặt mảnh đứng trên đáy khung."""

    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w * CELL, h * CELL))

    def put(self, img, x, y):
        self.im.alpha_composite(img, (x, y))
        return self

    def bottom(self, img, x, lift=0):
        return self.put(img, x, self.im.height - img.height - lift)


def append_cells(ts_img, objects):
    """Thêm ô của các nhà vào cuối tileset (mã ô cũ giữ nguyên vì client chia theo width/96).
    Ô trong suốt hoàn toàn được bỏ (mã 0), ô giống hệt nhau dùng chung một mã.
    Trả về (ảnh mới, [lưới mã ô của từng nhà])."""
    per = ts_img.width // CELL
    base = (ts_img.height // CELL) * per
    tiles, index, grids = [], {}, []
    for obj in objects:
        w, h = obj.width // CELL, obj.height // CELL
        grid = []
        for r in range(h):
            row = []
            for c in range(w):
                cell = obj.crop((c * CELL, r * CELL, (c + 1) * CELL, (r + 1) * CELL))
                if not cell.getbbox() or cell.getchannel("A").getextrema()[1] < 8:
                    row.append(0)
                    continue
                key = cell.tobytes()
                if key not in index:
                    tiles.append(cell)
                    index[key] = base + len(tiles)
                row.append(index[key])
            grid.append(row)
        grids.append(grid)
    assert base + len(tiles) <= 255, f"hết mã ô: {base + len(tiles)} > 255"
    extra = -(-len(tiles) // per)
    out = Image.new("RGBA", (ts_img.width, ts_img.height + extra * CELL))
    out.paste(ts_img, (0, 0))
    for i, cell in enumerate(tiles):
        out.paste(cell, ((i % per) * CELL, ts_img.height + (i // per) * CELL))
    return out, grids


def place(b, cols, rows, grid, r_bottom, c0, empty_type):
    """Đặt nhà sao cho hàng cuối của nó ở hàng r_bottom (ngay trên mặt đất), cột trái c0.
    Ô của nhà ghi đè ô trang trí cũ; ô mã 0 giữ nguyên ô cũ."""
    n = rows * cols
    h = len(grid)
    for gr, row in enumerate(grid):
        for gc, code in enumerate(row):
            if not code:
                continue
            r, c = r_bottom - h + 1 + gr, c0 + gc
            i = 15 + r * cols + c
            assert b[15 + n + r * cols + c] in EMPTY, f"ô ({r},{c}) không trống"
            b[i] = code
            b[15 + n + r * cols + c] = empty_type


def clear_box(b, cols, rows, r_bottom, c0, w, h, reach=4):
    """Xoá đồ trang trí cũ trong khung w×h (đáy ở r_bottom), xoá trọn cả vật thò vào khung
    (cây, nhà) để không còn nửa vật; không đụng đất, thang."""
    n = rows * cols
    T = lambda r, c: b[15 + r * cols + c]
    deco = lambda r, c: 0 <= r < rows and 0 <= c < cols and T(r, c) and b[15 + n + r * cols + c] in EMPTY
    st = [(r, c) for r in range(r_bottom - h + 1, r_bottom + 1) for c in range(c0, c0 + w) if deco(r, c)]
    seen = set(st)
    while st:
        r, c = st.pop()
        b[15 + r * cols + c] = 0
        for q in ((r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1)):
            if q not in seen and deco(*q) and c0 - reach <= q[1] < c0 + w + reach and q[0] > r_bottom - h - reach:
                seen.add(q)
                st.append(q)


def spots(b, cols, rows, w, h, stand):
    """Chỗ đặt được nhà w×h ô: hàng dưới là mặt đứng (loại trong stand), các ô phía trên trống
    (không thang). Trả về [(hàng đáy, cột trái)]."""
    n = rows * cols
    T = lambda r, c: b[15 + r * cols + c]
    Y = lambda r, c: b[15 + n + r * cols + c]
    res = []
    for r in range(h - 1, rows - 1):
        for c in range(cols - w + 1):
            if all(Y(r + 1, c + k) in stand for k in range(w)) and all(
                    Y(r - k, c + j) in EMPTY for k in range(h) for j in range(w)):
                res.append((r, c))
    return res


def rc(im, rules, box=None):
    """Đổi màu cả ảnh, hoặc chỉ trong khung box (x0, y0, x1, y1) khi cùng một màu có ở hai chất liệu."""
    from recolor import recolor_im
    if box is None:
        return recolor_im(im, rules)
    part = recolor_im(im.crop(box), rules)
    im.paste(part, box[:2])
    return im


def preview(objs, path):
    """Các nhà xếp ngang trên nền hồng để xem."""
    W = sum(o.width for o in objs) + 20 * len(objs)
    H = max(o.height for o in objs)
    im = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    x = 0
    for o in objs:
        im.alpha_composite(o, (x, H - o.height))
        x += o.width + 20
    im.convert('RGB').save(path)


def build(mid, ts, objs, spots, empty_type, base_size):
    """Thêm ô của các nhà vào cuối OUT/{ts}.png và đặt nhà vào OUT/{mid}.bin.
    objs: {tên: ảnh}; spots: [(tên, hàng đáy, cột trái)]; base_size: cỡ tileset trước khi thêm nhà."""
    names = list(objs)
    sh = Image.open(OUT / f'{ts}.png').convert('RGBA')
    assert sh.size == base_size, f'chạy recolor_m16_m17.py trước ({ts}.png phải {base_size}, đang {sh.size})'
    sh, grids = append_cells(sh, [objs[k] for k in names])
    sh.save(OUT / f'{ts}.png')
    b, _, rows, cols = load_bin(OUT / f'{mid}.bin')
    for name, r, c in spots:
        grid = grids[names.index(name)]
        clear_box(b, cols, rows, r, c, len(grid[0]), len(grid))
        place(b, cols, rows, grid, r, c, empty_type)
    (OUT / f'{mid}.bin').write_bytes(b)
    print(mid, f'{ts}.png', sh.size, 'mã ô tới', (sh.height // CELL) * (sh.width // CELL))
