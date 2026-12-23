"""raw/<job>/out.png -> out/<job>.png, 3 px per stage unit, cropped to the drawing.
Prints the box in stage units relative to the face centre (left, top, width, height). python3.13 finish_big.py job ..."""
import json
import math
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(D / 'scripts'))
sys.path.insert(0, str(D.parent / 'gift/scripts'))
from fx import key2, arr, resize  # noqa: E402
from prep_blank import CENTRE, SIZE  # noqa: E402

PX = 3
FACE_UNITS = 51.2     # navy face width of the chosen plate inside the 60.25 ring


def face(a):
    """circle fit on the side edges of the navy face"""
    k = a.shape[1] / SIZE[0]
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = Image.fromarray(((b > 1.6 * r) & (b > 1.5 * g) & (b < 200) & (b > 85) & (a[..., 3] > 200)).astype(np.uint8) * 255).copy()
    ImageDraw.floodfill(m, (int(CENTRE[0] * k), int(CENTRE[1] * k)), 128)
    f = np.asarray(m) == 128
    ys = np.where(f.any(1))[0]
    p = []
    for y in range(int(ys[0] + 0.25 * len(ys)), int(ys[0] + 0.75 * len(ys))):
        x = np.where(f[y])[0]
        p += [(x[0], y), (x[-1] + 1, y)]
    p = np.array(p, float)
    s = np.linalg.lstsq(np.c_[2 * p, np.ones(len(p))], (p ** 2).sum(1), rcond=None)[0]
    return s[0], s[1], 2 * (s[2] + s[0] ** 2 + s[1] ** 2) ** 0.5


boxes = {}
for job in sys.argv[1:]:
    im = key2(Image.open(D / 'raw' / job / 'out.png').convert('RGBA'))
    a = arr(im)
    cx, cy, d = face(a)
    u = d / FACE_UNITS                      # source px per stage unit
    ys, xs = np.where(a[..., 3] > 100)
    half = math.ceil(max(cx - xs.min(), xs.max() + 1 - cx) / u + 0.5)
    top = -math.ceil((cy - ys.min()) / u + 0.5)
    h = math.ceil((ys.max() + 1 - cy) / u + 0.5) - top
    box = [round(v) for v in (cx - half * u, cy + top * u, cx + half * u, cy + (top + h) * u)]
    big = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    big.paste(im, (-box[0], -box[1]))
    resize(big, (2 * half * PX, h * PX)).save(D / 'out' / f'{job}.png')
    boxes[job] = [-half, top, 2 * half, h]
    print(job, im.size, 'face', round(cx), round(cy), round(d), 'box', boxes[job])
p = D / 'out/boxes.json'
old = json.loads(p.read_text()) if p.exists() else {}
p.write_text(json.dumps({**old, **boxes}, indent=1) + '\n')
