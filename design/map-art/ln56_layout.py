"""Bố cục mới cho Luyện Ngục 5 (M22) và Luyện Ngục 6 (M23), chủ game chọn 11/12 (game gốc: M18–M23 cùng một lưới).
Cùng khổ 30 × 47 ô và cùng bộ ô của tileset 5 như Luyện Ngục 1–4 (ln56_art.py đổi màu thành tileset 22, 23), cùng luật
loại ô đọc từ M18: mặt đứng 31 chỉ ở hàng mặt (bục cho nhảy xuyên từ dưới lên), đầu thang 63, thân thang 35, cột đá 0
(tường), sàn đáy 80, còn lại 72 (không khí). Tượng cổng Luyện Ngục ở góc trên trái như mọi tầng: Bản đồ thế giới thả
nhân vật ở cột 3 (world.toml [world_map] arrive_x 108) xuống bục tượng, cổng đóng ở (97, 200).
Chạy: python3 design/map-art/ln56_layout.py [M22|M23]  → out/M22.bin, out/M23.bin, out/M22_full.png, out/M23_full.png"""
import random
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import check_reach
from PIL import Image

HERE = Path(__file__).parent
OUT = HERE / 'out'
ROWS, COLS, CELL = 47, 30, 96
AIR, STAND, LADTOP, LADDER, WALL, FLOOR = 72, 31, 63, 35, 0, 80

# Vật nhiều ô (ô của tileset 5, hàng trên xuống, None = trống), đứng trên mặt ngay dưới hàng cuối.
OBJ = {
    'statue': [[None, 47, 48, 49, 50, None], [51, 52, 53, 54, 55, 56], [57, 58, 59, 60, 61, 62],
               [63, 64, 65, 66, 67, 68]],
    'rock': [[69, 70, None, None], [71, 72, 73, 74], [75, 76, 77, 78]],
    'tree': [[79, 80, 81], [82, 83, 84], [85, 86, 87]],
    'pink': [[88, 89], [90, 91], [92, 93]],
    'spire': [[40], [41], [42]],
    'shard': [[43], [44]],
    'lamp': [[35], [36]],
    'tip': [[40]],
}
UNDER_MID = [14, 14, 7, 8, 6, 12, 13, 14]   # hàng dưới bục dày (đá rủ), ô giữa; không dùng 16, 17, 18 (thân đá chạm đáy ô)
GRASS = [37, 37, 37, 45, 46]


class Map:
    def __init__(self, name, ts, bg, seed):
        self.name, self.ts, self.bg = name, ts, bg
        self.t = [[0] * COLS for _ in range(ROWS)]
        self.k = [[AIR] * COLS for _ in range(ROWS)]
        self.rng = random.Random(seed)
        self.thick = []          # (hàng, c0, c1)
        self.busy = set()        # ô có vật, không rải cỏ
        self.ground()

    def ground(self):
        for c in range(COLS):
            self.t[ROWS - 2][c], self.k[ROWS - 2][c] = 2, FLOOR
            self.t[ROWS - 1][c], self.k[ROWS - 1][c] = self.rng.choice([14, 14, 14, 5]), FLOOR

    def free(self, r, c):
        return self.t[r][c] == 0 and self.k[r][c] == AIR

    def thin(self, r, c0, c1):
        """Bục mỏng: 22 28… 23."""
        for c in range(c0, c1 + 1):
            assert self.free(r, c), (self.name, 'thin', r, c)
            self.t[r][c] = 22 if c == c0 and c0 > 0 else 23 if c == c1 and c1 < COLS - 1 else 28
            self.k[r][c] = STAND

    def slab(self, r, c0, c1):
        """Bục dày: mặt 1 2… 4, hàng dưới 11 đá rủ… 10 (chạm mép map thì không bo đầu). Như M18, thỉnh thoảng một cặp
        29 (mặt có dây leo) trên 19 (dây leo rủ qua đá)."""
        for c in range(c0, c1 + 1):
            assert self.free(r, c) and self.free(r + 1, c), (self.name, 'slab', r, c)
            end = (c == c0 and c0 > 0) or (c == c1 and c1 < COLS - 1)
            vine = not end and self.rng.random() < 0.08
            self.t[r][c] = 1 if c == c0 and c0 > 0 else 4 if c == c1 and c1 < COLS - 1 else 29 if vine else 2
            self.k[r][c] = STAND
            self.t[r + 1][c] = 11 if c == c0 and c0 > 0 else 10 if c == c1 and c1 < COLS - 1 else \
                19 if vine else self.rng.choice(UNDER_MID)
        self.thick.append((r, c0, c1))

    def ladder(self, c, top, bottom):
        """Thang từ mặt hàng `top` (ô thành 3, đầu thang) xuống mặt hàng `bottom`."""
        assert self.k[top][c] == STAND and self.k[bottom][c] in (STAND, FLOOR), (self.name, 'ladder', c, top, bottom)
        self.t[top][c], self.k[top][c] = 3, LADTOP
        for r in range(top + 1, bottom):
            if self.t[r][c] in (10, 11) or (self.t[r][c] and self.k[r][c] == AIR and r == top + 1):
                self.t[r][c] = 9                         # thang xuyên hàng đá rủ của bục dày
            else:
                assert self.free(r, c), (self.name, 'ladder', r, c)
                self.t[r][c] = 34
            self.k[r][c] = LADDER
        self.busy.add((top - 1, c))

    def pillar(self, c, top, bottom):
        """Cột đá 2 ô (32 | 24, tường) từ dưới bục dày hàng `top` xuống tới mặt hàng `bottom`."""
        assert any(r == top and c0 <= c and c + 1 <= c1 for r, c0, c1 in self.thick), (self.name, 'pillar', c, top)
        self.t[top + 1][c], self.t[top + 1][c + 1] = 30, 26
        self.k[top + 1][c] = self.k[top + 1][c + 1] = WALL
        for r in range(top + 2, bottom):
            for cc, tile in ((c, 32), (c + 1, 24)):
                assert self.free(r, cc), (self.name, 'pillar', r, cc)
                self.t[r][cc], self.k[r][cc] = tile, WALL
        self.busy |= {(bottom - 1, c), (bottom - 1, c + 1)}

    def obj(self, name, bottom, c0):
        g = OBJ[name]
        for gr, row in enumerate(g):
            for gc, v in enumerate(row):
                r, c = bottom - len(g) + 1 + gr, c0 + gc
                if v is None:
                    continue
                assert self.free(r, c), (self.name, name, r, c)
                self.t[r][c] = v
                self.busy.add((r, c))
        for gc in range(len(g[0])):
            assert self.k[bottom + 1][c0 + gc] in (STAND, LADTOP, FLOOR), (self.name, name, 'chân', c0 + gc)
            self.busy.add((bottom, c0 + gc))

    def vine(self, c, r, n=2):
        """Dây leo rủ dưới bục dày hàng `r` (38… 39). Ô bục phía trên là cặp 29 / 19 (dây mọc từ mặt bục, luồn qua đá): đặt dưới ô
        đá rủ thường thì hở một khoảng, dây treo lơ lửng (21/12)."""
        assert self.k[r][c] == STAND and any(rr == r and c0 < c < c1 for rr, c0, c1 in self.thick), (self.name, 'vine', r, c)
        self.t[r][c], self.t[r + 1][c] = 29, 19
        for i in range(n):
            assert self.free(r + 2 + i, c), (self.name, 'vine', r + 2 + i, c)
            self.t[r + 2 + i][c] = 39 if i == n - 1 else 38

    def grass(self, rate=0.3):
        for r in range(1, ROWS):
            for c in range(COLS):
                if self.k[r][c] in (STAND, FLOOR) and self.k[r - 1][c] == AIR and self.t[r - 1][c] == 0 \
                        and (r - 1, c) not in self.busy and self.rng.random() < rate:
                    self.t[r - 1][c] = self.rng.choice(GRASS)

    def save(self):
        OUT.mkdir(exist_ok=True)
        out = b'CLMP\x01' + struct.pack('>HHHHH', self.ts, self.bg, self.bg, ROWS, COLS)
        out += bytes(self.t[r][c] for r in range(ROWS) for c in range(COLS))
        out += bytes(self.k[r][c] for r in range(ROWS) for c in range(COLS))
        out += bytes([1]) * (ROWS * COLS)      # làn quái: chưa có quái (design/mob-art/wire.py gắn khi có)
        path = OUT / f'{self.name}.bin'
        path.write_bytes(out)
        return path

    def render(self, scale=0.25):
        sh = Image.open(HERE / 'ai' / 'ln56' / f'{self.ts}.png').convert('RGBA')
        bg = Image.open(HERE / 'ai' / 'ln56' / f'{self.bg}.png').convert('RGBA')
        bg = bg.resize((bg.width * 2, bg.height * 2))
        W, H = COLS * CELL, ROWS * CELL
        im = Image.new('RGBA', (W, H), (0, 0, 0, 255))
        for x in range(0, W, bg.width):
            for y in range(H - bg.height, -bg.height, -bg.height):
                im.alpha_composite(bg, (x, y))
        per = sh.width // CELL
        for r in range(ROWS):
            for c in range(COLS):
                if self.t[r][c]:
                    i = self.t[r][c] - 1
                    im.alpha_composite(sh.crop(((i % per) * CELL, (i // per) * CELL, (i % per + 1) * CELL,
                                                (i // per + 1) * CELL)), (c * CELL, r * CELL))
        im.resize((int(W * scale), int(H * scale)), Image.LANCZOS).convert('RGB').save(OUT / f'{self.name}_full.png')


def m22():
    """Luyện Ngục 5 (Huyết Ngục): ba khoang so le, cột đá giữa trái nối cầu giữa xuống sàn phải, thang dài mép phải."""
    m = Map('M22', 22, 10065, seed=522)
    m.thin(7, 0, 6)
    m.obj('statue', 6, 0)
    m.slab(13, 0, 8)
    m.ladder(1, 7, 13)
    m.thin(10, 9, 12)
    m.slab(7, 13, 20)
    m.slab(4, 21, 29)
    m.obj('tree', 3, 24)
    m.slab(12, 19, 29)
    m.ladder(28, 4, 12)
    m.thin(16, 12, 16)
    m.thin(16, 3, 7)
    m.slab(20, 0, 8)
    m.slab(20, 13, 21)
    m.thin(17, 23, 27)
    m.thin(23, 24, 29)
    m.thin(24, 9, 12)
    m.pillar(14, 20, 27)
    m.ladder(20, 12, 20)
    m.slab(27, 14, 29)
    m.thin(27, 2, 7)
    m.ladder(4, 20, 27)
    m.thin(31, 0, 5)
    m.thin(31, 8, 12)
    m.slab(34, 13, 22)
    m.thin(31, 24, 29)
    m.ladder(27, 27, 31)
    m.slab(37, 0, 9)
    m.slab(38, 24, 29)
    m.thin(41, 11, 16)
    m.thin(42, 23, 25)
    m.pillar(20, 34, 45)
    m.ladder(26, 38, 45)
    m.ladder(5, 37, 45)
    m.ladder(15, 34, 41)
    m.obj('rock', 33, 16)
    m.obj('pink', 26, 25)
    m.obj('lamp', 30, 2)
    m.obj('spire', 44, 9)
    m.obj('shard', 37, 27)
    m.obj('lamp', 11, 22)
    m.vine(17, 7)
    m.vine(6, 20, 3)
    m.vine(18, 27)
    m.grass()
    return m


def m23():
    """Luyện Ngục 6 (U Minh): tháp giữa có hai cột đá, bục dày vươn hai bên xen kẽ, thang hai mép so le."""
    m = Map('M23', 23, 10066, seed=623)
    m.thin(7, 0, 6)
    m.obj('statue', 6, 0)
    m.slab(10, 9, 20)
    m.thin(5, 22, 27)
    m.obj('pink', 4, 24)
    m.thin(8, 26, 29)
    m.slab(14, 0, 7)
    m.ladder(2, 7, 14)
    m.slab(13, 22, 29)
    m.ladder(27, 8, 13)
    m.pillar(10, 10, 17)
    m.pillar(18, 10, 17)
    m.slab(17, 8, 21)
    m.ladder(15, 10, 17)
    m.thin(18, 1, 5)
    m.thin(17, 24, 28)
    m.slab(21, 0, 6)
    m.slab(21, 23, 29)
    m.thin(24, 9, 13)
    m.thin(24, 16, 20)
    m.slab(27, 5, 24)
    m.thin(31, 0, 7)
    m.thin(31, 22, 29)
    m.ladder(3, 21, 31)
    m.ladder(26, 21, 31)
    m.pillar(13, 27, 34)
    m.slab(34, 9, 20)
    m.thin(35, 2, 6)
    m.thin(35, 23, 27)
    m.slab(38, 0, 7)
    m.slab(38, 22, 29)
    m.thin(41, 10, 13)
    m.thin(41, 16, 19)
    m.ladder(5, 38, 45)
    m.ladder(24, 38, 45)
    m.ladder(19, 34, 41)
    m.obj('tree', 26, 21)
    m.obj('rock', 33, 15)
    m.obj('lamp', 9, 11)
    m.obj('lamp', 9, 18)
    m.obj('spire', 44, 2)
    m.obj('shard', 12, 25)
    m.obj('pink', 37, 0)
    m.obj('spire', 37, 29)
    m.vine(6, 14)
    m.vine(25, 13)
    m.vine(7, 27)
    m.vine(22, 27)
    m.grass()
    return m


if __name__ == '__main__':
    which = sys.argv[1:] or ['M22', 'M23']
    ok = True
    for name in which:
        m = {'M22': m22, 'M23': m23}[name]()
        ok &= check_reach.check(m.save())
        m.render()
    sys.exit(0 if ok else 1)
