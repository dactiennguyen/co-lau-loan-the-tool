"""tone.py: takes the plastic look off a Codex drawing: fewer white shines, natural greens, violets and blues, warm brown shadows.

tone(pic)                      the house grade
tone(pic, hue={(80, 170): (-12, .8, .9)}, gain=1.1)    hue window in degrees -> (turn, saturation, brightness), on top of it
python3.13 tone.py OUT.png JOB ...                     before / after of cut pieces
"""
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

# what looks like dyed plastic is one pure neon hue from shadow to light. The originals (9264, 9288) are deep, not pale: the hue stays rich and
# its light goes down, most where it is purest. (from, to) degrees: (turn, saturation, brightness)
HOUSE = {(75, 170): (14, .90, .72), (170, 250): (-4, .92, .84), (250, 335): (-4, .86, .74), (335, 375): (2, .97, .90), (15, 75): (-2, .97, .97)}


def hsv(rgb):
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = np.maximum(mx - mn, 1e-6)
    r, g, b = (rgb[..., i] for i in range(3))
    h = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return np.where(mx - mn < 1e-4, 0, h), np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0), mx


def back(h, s, v):
    k = lambda n: (n + h / 60) % 6
    f = lambda n: v - v * s * np.clip(np.minimum(k(n), 4 - k(n)), 0, 1)
    return np.dstack([f(5), f(3), f(1)])


def window(h, a, b, soft=12):
    """1 inside the hue window, fading over `soft` degrees, all round the circle."""
    mid, half = (a + b) / 2, (b - a) / 2
    return np.clip((half + soft / 2 - np.abs((h - mid + 180) % 360 - 180)) / soft, 0, 1)


def tone(pic, hue=None, shine=.5, warm=.10, gain=1.0, house=HOUSE):
    """`shine`: how much of a highlight is taken back to the colour around it; `warm`: brown mixed into the shadows; `gain`: brightness."""
    a = np.asarray(pic).astype(np.float32)
    al = a[..., 3:] / 255
    if not al.any():
        return pic
    rgb = a[..., :3] / 255
    # shines: much brighter than the colour around them
    r = max(2, min(pic.size) / 16)
    blur = lambda x: gaussian_filter(x, r, truncate=2.5)
    weight = np.maximum(blur(al[..., 0]), 1e-3)
    around = np.dstack([blur(rgb[..., i] * al[..., 0]) / weight for i in range(3)])
    lum = lambda x: x @ np.array([.3, .59, .11], np.float32)
    _, s0, v0 = hsv(rgb)
    _, s1, _ = hsv(around)
    over = np.clip((lum(rgb) - lum(around) - .10) / .30, 0, 1) * np.clip((s1 - s0) / .25, 0, 1)
    base = around / np.maximum(around.max(-1, keepdims=True), 1e-3) * v0[..., None]      # the same light in the colour around
    rgb = rgb + (base - rgb) * (over * shine)[..., None]
    h, s, v = hsv(rgb)
    for table in (house, hue or {}):
        turn, sat, val = 0, 1, 1
        for (lo, hi), (t, ks, kv) in table.items():
            w = window(h, lo, hi)
            w = w * np.clip((s - .25) / .45, 0, 1)            # pale parts (bone, steel, cloud) keep their light
            turn, sat, val = turn + w * t, sat * (1 + (ks - 1) * w), val * (1 + (kv - 1) * w)
        h, s, v = (h + turn) % 360, np.clip(s * sat, 0, 1), np.clip(v * val * (gain if table is not house else 1), 0, 1)
    rgb = back(h, s, v)
    dark = np.clip((.62 - v) / .45, 0, 1)[..., None] * warm
    rgb = rgb * (1 - dark) + np.array([.30, .14, .08]) * np.maximum(v, .18)[..., None] * 1.6 * dark
    return Image.fromarray(np.uint8(np.clip(np.dstack([rgb * 255, a[..., 3]]), 0, 255).round()), 'RGBA')


if __name__ == '__main__':
    from cut import art, objects
    pics = [p for j in sys.argv[2:] for p in objects(art(j))]
    o = Image.new('RGB', (len(pics) * 300, 620), (96, 120, 104))
    for i, p in enumerate(pics):
        for j, q in enumerate((p, tone(p))):
            k = 290 / max(q.size)
            q = q.resize((round(q.width * k), round(q.height * k)), Image.LANCZOS)
            o.paste(q, (i * 300 + 5, j * 310 + 5), q)
    o.save(sys.argv[1])
