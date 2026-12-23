"""Menu and event-row icons, hand-inked repaint: raw/menu_taya1-4 (cut by icon.py) -> out/menu_tay/KEY.png + the round Donate button.

python3.13 tay.py            small colour corrections after `icon.py cut` (parchment, ochre gold, leftover key pixels, livelier paint)
python3.13 tay.py install    the same + copies the pictures over the ones in games/
"""
import shutil
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from skimage import color
import icon
from cards import GA, disc, image

CELLS = {
    'i-char': (1, 1, 1), 'i-title-badge': (1, 1, 2), 'i-task': (1, 1, 3), 'i-friend': (1, 1, 4), 'i-clan': (1, 1, 5),
    'i-ctg': (2, 1, 1), 'i-social': (2, 1, 2), 'i-market': (2, 1, 3),
    'i-rank': (3, 1, 1), 'i-tutorial': (3, 1, 2), 'i-config': (3, 1, 3), 'i-logout': (3, 1, 4),
    'i-event': (4, 2, 1), 'icon10': (4, 2, 2), 'i-book': (4, 2, 3), 'i-tiger': (4, 2, 4), 'i-auto': (4, 2, 5), 'i-donate': (4, 2, 6),
}
OUT = icon.HERE / 'out/menu_tay'


def fix(key, im):
    a = np.asarray(im.convert('RGBA')).astype(float)
    r, g, b, al = np.moveaxis(a, -1, 0)
    a[(np.minimum(r, b) - g > 18) & (r < 170) & (al > 40) & (b > 60) & (b > r * 0.8), :3] = (0x2A, 0x17, 0x12)     # key colour in a closed gap
    l = color.rgb2lab(a[..., :3] / 255)
    c, h = np.hypot(l[..., 1], l[..., 2]), np.degrees(np.arctan2(l[..., 2], l[..., 1])) % 360
    if key == 'i-task':         # grey paper -> parchment, the brush head stays white
        y, x = np.mgrid[:88, :88]
        w = np.clip((l[..., 0] - 35) / 20, 0, 1) * np.clip((28 - c) / 8, 0, 1) * ~((y < 34) & (x < 32))
        l[..., 1] += w * (4 - l[..., 1])
        l[..., 2] += w * (22 - l[..., 2])
        l[..., 0] -= w * 3
    if key not in ('i-market', 'i-char') and CELLS[key][0] < 4:        # fresher ochre, still matt
        gold = np.clip((c - 28) / 12, 0, 1) * np.clip(1 - np.abs(h - 76) / 16, 0, 1) * np.clip((l[..., 0] - 40) / 10, 0, 1)
        l += gold[..., None] * np.array([6, -2, 5])
    a[..., :3] = np.clip(color.lab2rgb(l) * 255, 0, 255)
    return image(a)


def fresh(im, blue_turn=10):
    """Livelier colours on the pale menu panel, each paint its own way: red goes deeper and clearer (not neon orange), gold stays
    warm (not lemon), blue and green gain the most. Ink, greys, whites and skin stay. Chroma is held under what the game's own
    icons reach, so no channel burns out.
    blue_turn: degrees towards royal blue; 0 for pale blue clouds, which turn lilac otherwise."""
    a = np.asarray(im.convert('RGBA')).astype(float)
    l = color.rgb2lab(a[..., :3] / 255)
    li, c, h = l[..., 0].copy(), np.hypot(l[..., 1], l[..., 2]), np.degrees(np.arctan2(l[..., 2], l[..., 1])) % 360

    def near(mid, width):
        return np.clip(1.6 * (1 - np.abs((h - mid + 180) % 360 - 180) / width), 0, 1)

    body = np.clip((li - 22) / 18, 0, 1)
    skin = np.clip(1 - np.abs(h - 62) / 16, 0, 1) * np.clip((li - 62) / 8, 0, 1) * np.clip((44 - c) / 8, 0, 1)
    paint = body * np.clip((c - 14) / 12, 0, 1) * (1 - skin)
    red, gold, blue, green = paint * near(34, 20), paint * near(78, 18), paint * near(255, 50), paint * near(125, 30)
    lift = np.sin(np.pi * np.clip(li / 100, 0, 1))
    c2 = c * (1 + 0.16 * red + 0.14 * gold + 0.42 * blue + 0.2 * green)
    c2 = np.where(c2 > 60, 60 + 14 * np.tanh((c2 - 60) / 14), c2)
    h2 = np.radians(h - 4 * red + blue_turn * blue)
    l[..., 0] += lift * (2 * body + 1.5 * red + 5 * gold + 3 * blue + 4 * green)
    l[..., 1], l[..., 2] = c2 * np.cos(h2), c2 * np.sin(h2)
    a[..., :3] = np.clip(color.lab2rgb(l) * 255, 0, 255)
    return image(a)


def no_sleeve(im):
    """The hand with the heart, cut behind the gold cuff: in the small round button the sleeve only makes the arm long."""
    a = np.asarray(im).astype(float)
    h, w = a.shape[:2]
    y, x = np.mgrid[:h, :w]
    gold = (a[..., 0] > 190) & (a[..., 1] > 120) & (a[..., 2] < 110) & (x < w * 0.32) & (y > h * 0.5)
    lab, n = nd.label(gold)
    gold = lab == 1 + np.argmax(nd.sum(gold, lab, range(1, n + 1)))
    d, (iy, ix) = nd.distance_transform_edt(~gold, return_indices=True)
    behind = ~gold & (x < ix) & (y > h * 0.5)
    ink = 9
    a[behind & (d <= ink + 1) & (a[..., 2] > 60), :3] = (0x2A, 0x17, 0x12)
    a[behind, 3] = np.minimum(a[behind, 3], np.clip(ink + 0.5 - d[behind], 0, 1) * 255)
    keep, _ = nd.label(a[..., 3] > 100)
    a[keep != keep[h // 4, w // 2], 3] = 0
    im = image(a)
    return im.crop(im.getchannel('A').point(lambda v: 255 * (v > 100)).getbbox())


def donate_button():
    p = no_sleeve(icon.pieces('menu_taya4', 2)[5])
    k = min(56 / p.width, 56 / p.height)
    p = fresh(icon.grade(icon.shrink(p, round(p.width * k), round(p.height * k))))
    o = image(disc('navy'))
    o.alpha_composite(p, ((88 - p.width) // 2 + 1, (88 - p.height) // 2 - 1))
    return o


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for key, (sheet, run, n) in CELLS.items():
        fresh(fix(key, Image.open(icon.HERE / f'out/menu_taya{sheet}/{run}_{n}.png'))).save(OUT / f'{key}.png')
        if 'install' in sys.argv:
            shutil.copyfile(OUT / f'{key}.png', GA / f'unclassified/{key}.png')
    donate_button().save(OUT / 'btn_donate.png')
    if 'install' in sys.argv:
        shutil.copyfile(OUT / 'btn_donate.png', GA / 'ui/btn_donate.png')
