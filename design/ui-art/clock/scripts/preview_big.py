"""Wide plates over a landscape and a portrait battle mock. python3.13 preview_big.py LAND.png PORT.png OUT.png job ..."""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parents[1]
GA = D.parents[2] / 'games/Assets/GameAssets/unclassified'
BOX = json.loads((D / 'out/boxes.json').read_text())
IN_GAME = 'stopwatch'   # the plate in the battle screenshots: out/stopwatch.png since 24/12 (before: 'gong_short')


def scene(path, unit, top):
    """(clean background without the plate in the screenshot, px per unit, face centre)"""
    b = Image.open(path).convert('RGBA')
    u, cx = unit, b.width / 2
    # wipe the whole box of the plate the game draws now (IN_GAME), not the 78 x 79 of the original plate
    gx, gy, gw, gh = BOX[IN_GAME]
    cy = top + 46.7 * u
    x0, x1 = round(cx + gx * u) - 8, round(cx + (gx + gw) * u) + 8
    a = np.asarray(b).astype(float).copy()
    y0, y1 = max(0, round(cy + gy * u) - 2), round(cy + (gy + gh) * u) + 2
    t = np.linspace(0, 1, x1 - x0)[None, :, None]
    l, r = a[y0:y1, x0 - 4:x0].mean(1, keepdims=True), a[y0:y1, x1:x1 + 4].mean(1, keepdims=True)
    a[y0:y1, x0:x1] = l * (1 - t) + r * t
    return Image.fromarray(a.round().astype(np.uint8), 'RGBA'), u, (cx, top + 46.7 * u)


def put(bg, u, c, job):
    im = bg.copy()
    p = Image.open(D / f'out/{job}.png').convert('RGBA')
    x, y, w, h = BOX[job]
    im.alpha_composite(p.resize((round(w * u), round(h * u)), Image.BILINEAR), (round(c[0] + x * u), max(0, round(c[1] + y * u))))
    sheet = Image.open(GA / 'mb_digits.png').convert('RGBA')
    for i, n in enumerate((2, 9)):
        g = sheet.crop((n * 44, 0, n * 44 + 44, 56)).resize((round(22 * u), round(28 * u)), Image.LANCZOS)
        im.alpha_composite(g, (round(c[0] + (i * 20 - 21.2) * u), round(c[1] - 14 * u)))
    return im


if __name__ == '__main__':
    land, port, out, *jobs = sys.argv[1:]
    L = scene(land, 1080 / 500, 28)
    P = scene(port, 1080 * 168 / 168 / 500, 942)
    tiles = []
    for j in jobs:
        l, p = put(*L, j), put(*P, j)
        c = int(L[2][0])
        tiles.append((j, l.crop((c - 330, 0, c + 330, 330)), l.crop((c - 165, 10, c + 165, 215)).resize((660, 410), Image.LANCZOS),
                      p.crop((210, 870, 870, 1180))))
    W = 660
    B = Image.new('RGB', (W * len(tiles) + 10 * (len(tiles) - 1), 40 + 330 + 10 + 410 + 10 + 310), (30, 30, 34))
    d = ImageDraw.Draw(B)
    for i, (n, *ims) in enumerate(tiles):
        x, y = i * (W + 10), 40
        d.text((x + 12, 8), n, fill='white', font_size=24)
        for t in ims:
            B.paste(t.convert('RGB'), (x, y)); y += t.height + 10
    B.save(out, dpi=(144, 144))
