"""raw/<job>/out.png -> out/<job>.png (234x237 = 3 px per stage unit, same face centre and ring width as the old plate).
python3.13 finish.py [job ...]"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(D.parent / 'gift/scripts'))
from fx import key2, arr, resize  # noqa: E402

W, H = 156, 158
OUT = (234, 237)
FACE = (77.6, 93.4)   # BattleClockSpec.DigitCenter / CircleY x2
RING = 120.5          # outer width of the old gold ring
PREP = 6              # prep.py SCALE
SIDE = 1024


def measure(a):
    """face centre and ring width from the empty dark face: flood fill from where the old face centre was"""
    h, w = a.shape[:2]
    k = w / SIDE
    x0 = (SIDE - W * PREP) // 2 + FACE[0] * PREP
    y0 = (SIDE - H * PREP) // 2 + FACE[1] * PREP
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    dark = Image.fromarray(((b > 1.6 * r) & (b > 1.6 * g) & (b < 200) & (a[..., 3] > 200)).astype(np.uint8) * 255).copy()
    ImageDraw.floodfill(dark, (int(x0 * k), int(y0 * k)), 128)
    face = np.asarray(dark) == 128
    ys = np.where(face.any(1))[0]
    # circle fit on the side edges only: a roof or an ornament may cut the top and the bottom
    pts = []
    for y in range(int(ys[0] + 0.25 * len(ys)), int(ys[0] + 0.75 * len(ys))):
        x = np.where(face[y])[0]
        pts += [(x[0], y), (x[-1] + 1, y)]
    p = np.array(pts, float)
    sol = np.linalg.lstsq(np.c_[2 * p, np.ones(len(p))], (p ** 2).sum(1), rcond=None)[0]
    cx, cy = sol[0], sol[1]
    row = np.where(a[int(cy), :, 3] > 128)[0]
    return cx, cy, row.max() - row.min() + 1, 2 * (sol[2] + cx * cx + cy * cy) ** 0.5


for job in sys.argv[1:] or ['lotus', 'dragon', 'roof']:
    im = key2(Image.open(D / 'raw' / job / 'out.png').convert('RGBA'))
    a = arr(im)
    cx, cy, ring, face = measure(a)
    ys, xs = np.where(a[..., 3] > 128)
    s = RING / min(ring, 1.25 * face)   # ornaments beside the ring are not part of it
    fit = min(FACE[0] / (cx - xs.min()), (W - FACE[0]) / (xs.max() + 1 - cx),
              FACE[1] / (cy - ys.min()), (H - FACE[1]) / (ys.max() + 1 - cy))
    print(job, im.size, 'face', round(cx), round(cy), round(face), 'ring', ring, 'scale %.4f fit %.4f' % (s, fit))
    s = min(s, fit)
    # canvas that maps exactly on the old 156x158 plate around the face centre
    box = (cx - FACE[0] / s, cy - FACE[1] / s, cx + (W - FACE[0]) / s, cy + (H - FACE[1]) / s)
    box = tuple(round(v) for v in box)
    big = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    big.paste(im, (-box[0], -box[1]))
    (D / 'out').mkdir(exist_ok=True)
    resize(big, OUT).save(D / 'out' / f'{job}.png')
