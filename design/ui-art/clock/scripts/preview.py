"""Paste plates over a battle mock to compare. python3.13 preview.py BATTLE.png OUT.png name=plate.png ..."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
GA = Path(__file__).resolve().parents[4] / 'games/Assets/GameAssets/unclassified'
shot, out, *items = sys.argv[1:]
base = Image.open(shot).convert('RGBA')
U = base.height / 500
OLD = Image.open(GA / 'mb_clock_plate.png').convert('RGBA')
PX, PY = None, None


def put(im, plate, text, red=False):
    p = plate.resize((round(78 * U), round(79 * U)), Image.BILINEAR)
    im.alpha_composite(p, (PX, PY))
    sheet = Image.open(GA / ('mb_digits_red.png' if red else 'mb_digits.png')).convert('RGBA')
    n = len(text); adv = 20
    for i, c in enumerate(text):
        g = sheet.crop((int(c) * 44, 0, int(c) * 44 + 44, 56)).resize((round(22 * U), round(28 * U)), Image.LANCZOS)
        x = 38.79 - (n * adv) / 2 + i * adv + adv / 2 - 11
        im.alpha_composite(g, (PX + round(x * U), PY + round(32.7 * U)))


cx = base.width / 2
PX = round(cx - 39 * U); PY = 28
x0, x1 = PX - 8, PX + round(78 * U) + 8
a = np.asarray(base).astype(float).copy()
y1 = PY + round(79 * U) + 1
t = np.linspace(0, 1, x1 - x0)[None, :, None]
l, r = a[:y1, x0 - 4:x0].mean(1, keepdims=True), a[:y1, x1:x1 + 4].mean(1, keepdims=True)
a[:y1, x0:x1] = l * (1 - t) + r * t
clean = Image.fromarray(a.round().astype(np.uint8), 'RGBA')
tiles = []
for it in items:
    name, path = it.split('=')
    im = clean.copy(); put(im, Image.open(path).convert('RGBA'), '29')
    red = clean.copy(); put(red, Image.open(path).convert('RGBA'), '5', True)
    c = (int(cx) - 260, 0, int(cx) + 260, 400)
    tiles.append((name, im.crop(c), red.crop(c)))
W = 520
board = Image.new('RGB', (W * len(tiles) + 10 * (len(tiles) - 1), 400 + 480 + 40), (30, 30, 34))
d = ImageDraw.Draw(board)
for i, (name, im, red) in enumerate(tiles):
    x = i * (W + 10)
    d.text((x + 12, 10), name, fill='white', font_size=24)
    board.paste(im.convert('RGB'), (x, 40))
    z = im.crop((151, 10, 368, 211)).convert('RGB').resize((W, 480), Image.LANCZOS)
    board.paste(z, (x, 440))
board.save(out, dpi=(144, 144))
