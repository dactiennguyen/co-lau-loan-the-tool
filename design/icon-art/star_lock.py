"""HUD effect of Ẩn Binh Phù (EXP lock): the star of the original x2 EXP effect (unclassified/200000) with the padlock of
Xu khóa (i190) where "x2" was. Only original pixels; the part of the star under "x2" is its left side mirrored.

python3.13 star_lock.py          -> GameAssets/ui/fx_exp_lock.png, 65x58
"""
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
from cards import GA

Z, W, H = 8, 65, 58
AXIS = 29.6                                          # the star is symmetric around this column
LOCK = (44, 38, 77, 77)                              # the padlock inside i190
AT = (31, 19)                                        # where that box goes
RIM = np.array([186, 94, 16.])


def up(a):
    p = a.astype(float).copy()
    p[..., :3] *= p[..., 3:] / 255
    return np.dstack([np.asarray(Image.fromarray(p[..., i].astype(np.float32)).resize((a.shape[1] * Z, a.shape[0] * Z), Image.BICUBIC)) for i in range(4)])


def plain(p):
    return np.clip(p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0, 255), np.clip(p[..., 3] / 255, 0, 1)


def polygon(size, pts):
    m = Image.new('L', size)
    ImageDraw.Draw(m).polygon([(x * Z, y * Z) for x, y in pts], fill=255)
    return np.asarray(m) / 255


def star():
    rgb, al = plain(up(np.asarray(Image.open(GA / 'unclassified/200000.png').convert('RGBA'))))
    x = np.clip(np.round(2 * AXIS * Z - np.arange(W * Z)).astype(int), 0, W * Z - 1)
    m, ma = rgb[:, x], al[:, x]
    # the right side of the star is in the shade: the same greens, darker
    l = m @ [.3, .59, .11]
    green = (m[..., 1] > m[..., 0] * 1.15)
    m = np.where(green[..., None], m * np.array([.45, .78, .35]), m)
    hidden = polygon((W * Z, H * Z), [(23, 30), (29, 30), (35, 33), (41, 28), (45, 25), (56, 24.5), (65, 24), (65, 58), (21, 58), (23, 50)])
    k = nd.gaussian_filter(hidden, .5 * Z)[..., None]
    return rgb * (1 - k) + m * k, al * (1 - k[..., 0]) + ma * k[..., 0]


def mend(rgb, al):
    """The bottom middle of the star, where the x was on both sides of the axis: greens from around it, the two rims redrawn."""
    hole = polygon((W * Z, H * Z), [(22.5, 31), (24, 27.5), (35, 27.5), (38, 30), (38, 58), (20.5, 58), (20.5, 49), (22.5, 45)]) > 0
    yy, xx = np.mgrid[:H * Z, :W * Z] / Z
    d = yy - (45.8 + .38 * np.sqrt((xx - AXIS) ** 2 + 3))            # below 0 is inside the star with its dark line
    l = rgb @ [.3, .59, .11]
    ok = ~hole & (al > .99) & (d < -3.2) & (l > 60)
    small = slice(None, None, 4)
    i = nd.distance_transform_edt(~ok, return_distances=False, return_indices=True)
    fill = rgb[i[0], i[1]][small, small]
    keep = ~hole[small, small]
    for _ in range(1500):
        fill = np.where(keep[..., None], fill, nd.uniform_filter(fill, (3, 3, 0)))
    fill = np.asarray(Image.fromarray(fill.clip(0, 255).round().astype(np.uint8)).resize((W * Z, H * Z), Image.BICUBIC)).astype(float)
    step = lambda at: np.clip((d - at) / .8 + .5, 0, 1)[..., None]
    out = fill * (1 - step(-2.3)) + np.array([6, 74, 12.]) * step(-2.3)
    out = out * (1 - step(0)) + RIM * step(0)
    k = nd.gaussian_filter(hole.astype(float), .35 * Z)
    return rgb * (1 - k[..., None]) + out * k[..., None], al * (1 - k) + np.clip((2.2 - d) / .8 + .5, 0, 1) * k


def lock():
    x0, y0, x1, y1 = LOCK
    rgb, _ = plain(up(np.asarray(Image.open(GA / 'items/i190.png').convert('RGBA'))[y0:y1, x0:x1]))
    m = Image.new('L', (rgb.shape[1], rgb.shape[0]))
    d = ImageDraw.Draw(m)
    q = lambda *v: tuple(round(n * Z) for n in v)
    d.ellipse(q(5.7, 2.1, 26.9, 23.3), fill=255)                     # shackle
    d.rectangle(q(5.7, 12.7, 26.9, 18), fill=255)
    d.ellipse(q(12.1, 8.4, 20.5, 16.8), fill=0)                      # the star shows through it
    d.rectangle(q(12.1, 12.6, 20.5, 15.2), fill=0)
    d.rounded_rectangle(q(2.9, 15, 30.3, 35.2), q(3.2)[0], fill=255)   # body
    return rgb, np.asarray(m) / 255


if __name__ == '__main__':
    rgb, al = mend(*star())
    al[:, 57 * Z:] = 0                                               # crumbs of the orange line of "x2"
    k, ka = lock()
    x, y = (v * Z for v in AT)
    area = np.s_[y:y + k.shape[0], x:x + k.shape[1]]
    big = np.zeros((H * Z, W * Z))
    big[area] = ka[:H * Z - y, :W * Z - x]
    col = np.zeros((H * Z, W * Z, 3))
    col[area] = k[:H * Z - y, :W * Z - x]
    rim = np.clip((2 * Z - nd.distance_transform_edt(big < .5)) / Z + .5, 0, 1) * (al < .99)        # the orange line runs round the padlock too
    rgb = rgb * al[..., None] + RIM * (1 - al[..., None])
    rgb = np.where(al[..., None] > 0, rgb, RIM)
    al = np.maximum(al, rim)
    big = nd.gaussian_filter(big, .3 * Z)
    rgb, al = rgb * (1 - big[..., None]) + col * big[..., None], np.maximum(al, big)
    p = np.dstack([rgb * al[..., None], al * 255]).reshape(H, Z, W, Z, 4).mean((1, 3))
    p[..., :3] = np.clip(p[..., :3] / np.maximum(p[..., 3:], 1) * 255, 0, 255)
    Image.fromarray(p.round().astype(np.uint8), 'RGBA').save(GA / 'ui/fx_exp_lock.png')
