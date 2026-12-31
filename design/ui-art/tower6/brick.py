# Viền gạch quanh một ô bàn (tầng 11, Phá Thành Trảm): vẽ bằng code, 126 px cho ô 42 đơn vị. Chạy bằng /usr/bin/python3.
import os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(__file__), '../../../games/Assets/GameAssets/ui/tower/brick.png')
K, N = 8, 126
im = Image.new('RGBA', (N * K, N * K))
d = ImageDraw.Draw(im)
def box(x0, y0, x1, y1, r, fill):
    d.rounded_rectangle([x0 * K, y0 * K, x1 * K - 1, y1 * K - 1], r * K, fill=fill)
W = 25
LINE, BODY, DARK, LIGHT = (58, 28, 22, 255), (196, 106, 66, 255), (150, 72, 48, 255), (232, 158, 104, 255)
box(1, 1, N - 1, N - 1, 9, LINE)
bricks = []
a = 4
def row(y, cuts):
    for x0, x1 in zip(cuts, cuts[1:]):
        bricks.append((x0, y, x1 - 3, y + W - 6))
row(a, [a, 46, 86, N - a + 3])
row(N - a - W + 6, [a, 40, 80, N - a + 3])
for x in (a, N - a - W + 6):
    for y0, y1 in ((a + W - 3, 62), (65, N - a - W + 3)):
        bricks.append((x, y0, x + W - 6, y1))
for x0, y0, x1, y1 in bricks:
    box(x0, y0, x1, y1, 4, DARK)
    box(x0, y0, x1, y1 - 5, 4, BODY)
    box(x0 + 3, y0 + 2, x1 - 3, y0 + 5, 1.5, LIGHT)
hole = Image.new('L', im.size, 255)
ImageDraw.Draw(hole).rounded_rectangle([W * K, W * K, (N - W) * K, (N - W) * K], 6 * K, fill=0)
im.putalpha(Image.composite(im.getchannel('A'), Image.new('L', im.size), hole))
im = im.convert('RGBa').resize((N, N), Image.LANCZOS).convert('RGBA')
im.save(OUT)
