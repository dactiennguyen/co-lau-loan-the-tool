"""Colour pass on out/<job>.png: per colour family (gold, red, teal, face) shift hue, scale saturation and value in HSV.
python3.13 tone.py in.png out.png SET      SET: soft | calm"""
import sys
import numpy as np
from PIL import Image
# family: (hue centre, half width, soft edge) in degrees -> hue shift, saturation factor, value factor
FAM = {'red': (11, 11, 5), 'gold': (40, 14, 6), 'teal': (176, 22, 12)}
SETS = {
    'soft': {'red': (-3, 0.90, 0.92), 'gold': (1, 0.84, 0.98), 'teal': (6, 0.88, 0.90)},
    'calm': {'red': (-5, 0.84, 0.80), 'gold': (1, 0.74, 0.95), 'teal': (14, 0.82, 0.80)},
}


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    v = a.max(-1); c = v - a.min(-1)
    with np.errstate(all='ignore'):
        h = np.where(v == r, (g - b) / c % 6, np.where(v == g, (b - r) / c + 2, (r - g) / c + 4)) * 60
        s = np.where(v > 0, c / v, 0)
    return np.nan_to_num(h), s, v


def rgb(h, s, v):
    k = lambda n: (n + h / 60) % 6
    f = lambda n: v - v * s * np.clip(np.minimum(k(n), 4 - k(n)), 0, 1)
    return np.stack([f(5), f(3), f(1)], -1)


def tone(im, name):
    a = np.asarray(im.convert('RGBA')).astype(float)
    h, s, v = hsv(a[..., :3] / 255)
    dh, fs, fv = np.zeros_like(h), np.ones_like(h), np.ones_like(h)
    for fam, (dx, ks, kv) in SETS[name].items():
        c, w, e = FAM[fam]
        m = np.clip((w + e - np.abs((h - c + 180) % 360 - 180)) / e, 0, 1) * np.clip((s - 0.12) / 0.15, 0, 1)
        dh += m * dx; fs *= 1 + m * (ks - 1); fv *= 1 + m * (kv - 1)
    out = rgb((h + dh) % 360, np.clip(s * fs, 0, 1), np.clip(v * fv, 0, 1)) * 255
    return Image.fromarray(np.dstack([out, a[..., 3]]).round().clip(0, 255).astype(np.uint8), 'RGBA')


if __name__ == '__main__':
    tone(Image.open(sys.argv[1]), sys.argv[3]).save(sys.argv[2])
