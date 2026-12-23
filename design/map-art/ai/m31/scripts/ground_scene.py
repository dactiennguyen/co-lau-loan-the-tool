"""M31 Hỏa Diệm Sơn (chép từ M30 ground_scene.py): đá núi lửa nâu đỏ, mặt đất cát son, dải cỏ khô cam. Ô đất phải ghép theo dáng bộ 3 (layout_ts3)
nhưng nét vẽ mới hoàn toàn: dựng một CẢNH đảo từ bóng các ô bộ 3 (chỉ alpha, tô phẳng hai vùng cỏ/đất, không lấy nét gốc),
Codex vẽ cả cảnh theo mẫu, rồi ground_cells.py cắt cảnh ra ô và nối mép.
Ra scene/in.png 1536×1024 (ô 108 px, lưới 14×9, lề magenta) và scene/grid.json (mã ô từng chỗ, cỡ ô, gốc tọa độ)."""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ORIG = '/Volumes/D/TEST/co-lau-loan-the/games/Assets/GameAssets/maps/3.png'
OUT = Path('.')                 # chạy trong thư mục job ground/
CELL, PX = 96, 108
W, H = 1536, 1024
MAG = (255, 0, 255, 255)
EARTH = (150, 78, 60, 255)      # đá núi lửa nâu đỏ
PATHC = (222, 184, 128, 255)               # đất cát son nén (mặt đi)
GRASS = (206, 104, 52, 255)                 # cỏ khô cam rủ
LINE = (84, 34, 28, 255)
TOPS = (1, 2, 3, 4, 6, 9, 10, 13)           # ô có mặt cỏ
PATH = 12                                   # dày đường đất nện trên cùng (px ô gốc): chỗ nhân vật đi
BAND = 30                                   # đường + cỏ rủ (px ô gốc) dưới mép trên của bóng
# lưới cảnh (mã bộ 3): dốc lên 3 hàng, phiến dày có thân 19–22, dốc xuống 2 hàng, phiến mỏng dưới, đuôi phiến 27/28/29
GRID = [
    '. . . . . . . . . . . . . .',
    '. . . . 10 6 6 6 6 6 13 . . .',
    '. . . 10 11 27 19 21 20 29 12 13 . .',
    '. . 10 11 . . 27 28 29 . . 12 6 9',
    '4 6 11 . . . . . . . . . 27 29',
    '27 29 . . . . . . . . . . . .',
    '. . . . . . . . . . . . . .',
    '. . . . 1 2 2 2 3 . . . . .',
    '. . . . . . . . . . . . . .',
]


def cells():
    im = Image.open(ORIG).convert('RGBA')
    per = im.width // CELL

    def get(n):
        i = n - 1
        return im.crop(((i % per) * CELL, (i // per) * CELL, (i % per + 1) * CELL, (i // per + 1) * CELL))
    return get


def alpha(n, src):
    """Bóng ô gốc; ô mặt cỏ: bỏ ngọn cỏ lởm chởm của nét gốc (mép trên lấy trung vị 9 cột, hai mép ô giữ nguyên
    giá trị nên vẫn khớp ô bên cạnh)."""
    a = src.split()[3].point(lambda v: 255 if v > 128 else 0)
    if n not in TOPS:
        return a
    pa = a.load()
    y0 = [next((y for y in range(CELL) if pa[x, y]), CELL) for x in range(CELL)]
    sm = [sorted(y0[max(0, x - 4):x + 5])[len(y0[max(0, x - 4):x + 5]) // 2] for x in range(CELL)]
    if n in (10, 13):                       # dốc: đúng đường chéo ô (gốc lệch ~19 px mỗi ô, nét cỏ gốc che đi), nối liền
        sm = [CELL - 1 - x if n == 10 else x for x in range(CELL)]      # ô dốc kế tiếp và mặt phẳng (mép trên y = 0)
    for x in range(CELL):
        for y in range(CELL):
            if y < sm[x]:
                pa[x, y] = 0
            elif y < sm[x] + BAND:
                pa[x, y] = 255
            else:
                break
    return a


def compose(grid, get):
    """Ghép bóng các ô thành cảnh (ảnh L 0/255 cỡ ô gốc)."""
    rows, cols = len(grid), len(grid[0])
    a = Image.new('L', (cols * CELL, rows * CELL), 0)
    for r, row in enumerate(grid):
        for c, v in enumerate(row):
            if v:
                a.paste(alpha(v, get(v)), (c * CELL, r * CELL))
    return a


def paint(a):
    """Bóng -> khuôn: đất phẳng; trên cùng PATH px đường đất nện, rồi cỏ tới BAND px ngay dưới mỗi chỗ trống -> đặc theo cột (tính trên cả cảnh nên dải cỏ
    của dốc chạy liền qua góc ô 11/12 bên dưới)."""
    out = Image.new('RGBA', a.size, (0, 0, 0, 0))
    pa, po = a.load(), out.load()
    for x in range(a.width):
        start = None
        for y in range(a.height):
            if pa[x, y]:
                if start is None:
                    start = y
                po[x, y] = PATHC if y - start < PATH else GRASS if y - start < BAND else EARTH
            else:
                start = None
    return out


def main():
    OUT.mkdir(exist_ok=True)
    get = cells()
    grid = [[0 if t == '.' else int(t) for t in row.split()] for row in GRID]
    rows, cols = len(grid), len(grid[0])
    flat = paint(compose(grid, get))
    big = flat.resize((cols * PX, rows * PX), Image.LANCZOS)
    # viền: mép bóng (alpha) dày 3 px, màu đất tối; giữa vùng cỏ/đất cũng một nét mảnh
    a = big.split()[3].point(lambda v: 255 if v > 128 else 0)
    edge = Image.eval(Image.eval(a, lambda v: 255 - v).filter(ImageFilter.MaxFilter(7)), lambda v: v)
    ox, oy = (W - cols * PX) // 2, (H - rows * PX) // 2
    canvas = Image.new('RGBA', (W, H), MAG)
    body = Image.new('RGBA', big.size, (0, 0, 0, 0))
    body.paste(big, (0, 0), a)
    line = Image.new('RGBA', big.size, LINE)
    rim = Image.new('L', big.size, 0)
    rim.paste(edge, (0, 0), a)
    body.paste(line, (0, 0), rim)
    canvas.alpha_composite(body, (ox, oy))
    canvas.convert('RGB').save(OUT / 'in.png')
    json.dump({'grid': grid, 'px': PX, 'origin': [ox, oy], 'size': [W, H]}, open(OUT / 'grid.json', 'w'))
    print(OUT / 'in.png', (W, H), 'lưới', cols, '×', rows, 'gốc', (ox, oy))


if __name__ == '__main__':
    main()
