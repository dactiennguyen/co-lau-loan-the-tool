"""Vật nhiều ô của tileset 5 nằm rải ở các hàng (tảng đá 69–78, cây 79–87, pha lê 88–93...): ghép lại đúng hình như khi
đặt trong map (ln56_layout.OBJ) thành một tấm cho Codex vẽ cả vật, rồi cắt lại về ô.
  python3 props.py in <job>      → <job>/in.png (2×, nền magenta)
  python3 props.py cells <out.png> → dict ô → ảnh 96 px RGB (dùng trong cells.py)"""
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[5]
G = ROOT / 'games/Assets/GameAssets/maps'
# (ô tileset theo hàng, cột trái, hàng trên) trên tấm 10 × 7 ô
PROPS = [
    ([[40], [41], [42]], 0, 0),                                    # tinh thể cao
    ([[43], [44]], 2, 1),                                          # tinh thể nhỏ
    ([[45]], 4, 2), ([[46]], 6, 2),                                # nấm
    ([[88, 89], [90, 91], [92, 93]], 8, 0),                        # khối pha lê
    ([[69, 70, None, None], [71, 72, 73, 74], [75, 76, 77, 78]], 0, 4),   # tảng đá
    ([[79, 80, 81], [82, 83, 84], [85, 86, 87]], 5, 4),            # cây
]
COLS, ROWS, CELL = 10, 7, 96


def tile(sheet, n):
    i = n - 1
    return sheet.crop(((i % 10) * CELL, (i // 10) * CELL, (i % 10 + 1) * CELL, (i // 10 + 1) * CELL))


def board():
    sh = Image.open(G / '5.png').convert('RGBA')
    im = Image.new('RGBA', (COLS * CELL, ROWS * CELL))
    for grid, c0, r0 in PROPS:
        for gr, row in enumerate(grid):
            for gc, n in enumerate(row):
                if n:
                    im.alpha_composite(tile(sh, n), ((c0 + gc) * CELL, (r0 + gr) * CELL))
    return im


def cells(out_png):
    new = Image.open(out_png).convert('RGB').resize((COLS * CELL, ROWS * CELL), Image.LANCZOS)
    res = {}
    for grid, c0, r0 in PROPS:
        for gr, row in enumerate(grid):
            for gc, n in enumerate(row):
                if n:
                    x, y = (c0 + gc) * CELL, (r0 + gr) * CELL
                    res[n] = new.crop((x, y, x + CELL, y + CELL))
    return res


if __name__ == '__main__':
    if sys.argv[1] == 'in':
        b = board()
        bg = Image.new('RGBA', b.size, (255, 0, 255, 255))
        bg.alpha_composite(b)
        bg.convert('RGB').resize((b.width * 2, b.height * 2), Image.LANCZOS).save(Path(sys.argv[2]) / 'in.png')
