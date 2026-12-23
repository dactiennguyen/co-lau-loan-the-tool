"""The empty backgrounds the game's icons sit on, rebuilt from the originals (nothing is drawn by hand).

python3.13 cards.py OUT.png     every background on one board

card(name)   96x96 bag card: nam nu vukhi tim xam canh
disc(name)   88x88 round HUD button: navy gold teal red
skill()      84x84 skill frame: (frame RGBA, mask of the picture area)
"""
import sys
from functools import lru_cache
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = Path(__file__).resolve().parent
GA = HERE.parents[1] / 'games/Assets/GameAssets'
# name: originals that share the card
CARDS = {
    'nam': [46, 47, 48, 49, 50, 51, 56, 57, 58, 59, 60, 61, 270, 271, 274, 276, 278, 280, 282, 283, 284, 285, 286],
    'nu': [62, 63, 65, 66, 69, 72, 73, 75, 76, 77, 78, 272, 273, 275, 277, 279, 281, 287, 288, 289, 290, 291],
    'vukhi': [115, 116, 117, 118, 119, 121, 122, 125, 126, 194, 195, 197, 199, 200, 203, 204, 205],
    'tim': list(range(134, 163)) + list(range(215, 239)) + list(range(242, 245)) + list(range(300, 316)),
    'xam': [316, 317, 318, 319, 320, 321, 322, 323, 324, 325, 326, 327, 328, 329, 330],
    'canh': [163, 164, 188, 189, 190, 191, 192, 193, 209],
}
# name: an original button with that disc
# teal and red were cut from the first jump and attack buttons, which the game no longer has: ready-made in discs/
DISCS = {'navy': 'unclassified/iconmenu', 'gold': 'ui/btn_topup', 'teal': None, 'red': None}


def load(path):
    return np.asarray(Image.open(path).convert('RGBA')).astype(float)


def item(n):
    return load(GA / f'items/i{n}.png')


def surface(a, known, where, terms):
    """Fill `where` with the smooth surface that fits the `known` pixels (the cards and discs are soft gradients)."""
    h, w = known.shape
    y, x = (np.mgrid[:h, :w] + 0.5) / h * 2 - 1
    r = x * x + y * y
    f = np.stack([np.ones_like(x), x, y, r, r * r, x * x - y * y][:terms], -1)
    out = a.copy()
    for c in range(3):
        k = known.copy()
        for _ in range(4):      # throw out what is left of the object
            coef = np.linalg.lstsq(f[k], a[..., c][k], rcond=None)[0]
            err = np.abs(f @ coef - a[..., c])
            k = known & (err < max(4, 2 * np.median(err[k])))
        out[..., c] = np.where(where, np.clip(f @ coef, 0, 255), out[..., c])
    out[..., 3] = np.where(where, 255, out[..., 3])
    return out


@lru_cache(None)
def card(name):
    s = np.stack([item(n) for n in CARDS[name]])
    med = np.median(s, 0)
    same = (np.abs(s - med).max(-1) <= 4).mean(0) >= 0.6
    y, x = np.mgrid[:96, :96]
    inner = np.minimum.reduce([x, 95 - x, y, 95 - y]) >= 7
    out = surface(med, same & inner, inner & ~same, 4)
    for _ in range(3):          # near the middle only a few icons show the card: use the pixels that look like the card there
        ok = np.abs(s - out).max(-1) <= 14
        n = ok.sum(0)
        seen = np.where(n[..., None] > 0, (s * ok[..., None]).sum(0) / np.maximum(n, 1)[..., None], med)
        out = surface(np.where(inner[..., None], seen, med), inner & (n >= 2), inner, 6)
    near = lambda v: nd.gaussian_filter(v, 3)       # what the surface misses (the corners), taken from the pixels all icons share
    w = (same & inner).astype(float)
    for c in range(3):
        fix = near((med[..., c] - out[..., c]) * w) / np.maximum(near(w), 0.05) * np.clip(near(w) * 3, 0, 1)
        out[..., c] += np.where(inner, fix, 0)
    return out.clip(0, 255)


@lru_cache(None)
def disc(name):
    if DISCS[name] is None:
        return load(HERE / f'discs/{name}.png')
    a = load(GA / f'{DISCS[name]}.png')
    n = a.shape[0]
    y, x = np.mgrid[:n, :n]
    r = np.hypot(x - (n - 1) / 2, y - (n - 1) / 2) / (n / 2)
    rgb = a[..., :3] / 255
    unit = rgb / np.maximum(np.linalg.norm(rgb, axis=-1, keepdims=True), 1e-3)
    tone = np.median(unit[(r > 0.64) & (r < 0.72)], 0)
    known = (r < 0.72) & (unit @ tone > 0.985) & (rgb.max(-1) < 0.97)      # same hue as the rim of the disc = not the symbol
    out = surface(a, known, r < 0.70, 4)
    if name == 'gold':          # the red + badge of btn_topup covers the lower right of the ring: take the lower left
        m = (x > n / 2) & (y > n / 2)
        out[m] = out[:, ::-1][m]
    return np.asarray(image(out).resize((88, 88), Image.LANCZOS)).astype(float)


@lru_cache(None)
def skill():
    s = np.concatenate([np.stack([load(GA / f'skills/skill{k}.png')[:, i * 84:i * 84 + 84] for i in range(9)]) for k in (1, 2, 4)])
    med = np.median(s, 0)
    y, x = np.mgrid[:84, :84]
    same = (np.abs(s - med).max(-1) <= 12).mean(0) >= 0.6
    return med, ~same & (np.minimum.reduce([x, 83 - x, y, 83 - y]) >= 3)


def image(a):
    return Image.fromarray(a.round().clip(0, 255).astype(np.uint8), 'RGBA')


if __name__ == '__main__':
    L = [image(card(n)) for n in CARDS] + [image(disc(n)) for n in DISCS]
    f, m = skill(); g = f.copy(); g[m, :3] = 120
    L.append(image(g))
    B = Image.new('RGBA', (300 * len(L), 300), (96, 120, 110, 255))
    for i, im in enumerate(L):
        B.alpha_composite(im.resize((im.width * 3, im.height * 3), Image.NEAREST), (i * 300 + 6, 6))
    B.save(sys.argv[1])
