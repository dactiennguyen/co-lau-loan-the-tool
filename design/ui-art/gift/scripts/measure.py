"""Anti-AI numbers for a frame PNG vs its ui/x1 source.
measure(img, unit) -> dict; unit = PNG px per game unit (2 for our outputs, 1/s for a 9-sliced source)."""
import numpy as np
from PIL import Image

def hsv(a):
    rgb = a[..., :3].astype(np.float32) / 255
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    h = np.zeros_like(mx)
    m = d > 1e-6
    hr = ((g - b) / np.maximum(d, 1e-6)) % 6; hg = (b - r) / np.maximum(d, 1e-6) + 2; hb = (r - g) / np.maximum(d, 1e-6) + 4
    h = np.where(mx == r, hr, np.where(mx == g, hg, hb)) * 60
    h = np.where(m, h, 0)
    return h, s, mx

def dist_to_transparent(alpha, maxd=12):
    """chessboard distance (px) of each pixel to the nearest pixel with alpha < 128, capped."""
    solid = alpha >= 128
    d = np.where(solid, maxd, 0).astype(np.int32)
    cur = ~solid
    for k in range(1, maxd):
        p = np.pad(cur, 1, constant_values=True)
        grow = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:] | p[:-2, :-2] | p[:-2, 2:] | p[2:, :-2] | p[2:, 2:]
        newly = grow & ~cur
        d = np.where(newly & solid, k, d)
        cur = grow
    return d

def local_std(lum, r=2):
    p = np.pad(lum, r, mode='edge'); H, W = lum.shape
    acc = np.zeros_like(lum); acc2 = np.zeros_like(lum); n = 0
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            v = p[dy:dy + H, dx:dx + W]; acc += v; acc2 += v * v; n += 1
    m = acc / n
    return np.sqrt(np.maximum(acc2 / n - m * m, 0))

def measure(im, unit):
    a = np.asarray(im.convert('RGBA')).astype(np.float32)
    al = a[..., 3]; h, s, v = hsv(a)
    op = al > 200
    d = dist_to_transparent(al)
    band = op & (d <= max(1, round(1.0 * unit)))           # outermost ~1 game unit = the outline
    lum = (0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]) / 255
    ls = local_std(lum, max(1, round(unit)))
    # grain = |Laplacian| (smooth gradients and bevels give ~0, speckle/grain gives a lot)
    p = np.pad(lum, 1, mode='edge')
    lap = np.abs(4 * lum - p[:-2, 1:-1] - p[2:, 1:-1] - p[1:-1, :-2] - p[1:-1, 2:])
    rad = max(2, min(10, int(0.25 * min(al.shape))))
    d = dist_to_transparent(al, max(12, rad + 1))
    interior = op & (d >= rad)
    # flat = interior pixels whose 5x5 neighbourhood is not an edge (exclude strongest 30% std = real lines)
    flat_std = ls[interior]
    thr = np.percentile(flat_std, 70) if flat_std.size else 0
    flat = flat_std[flat_std <= thr] if flat_std.size else flat_std
    sat = op & (s > 0.25)
    vv = np.sort(v[op]); dark = vv[:max(1, len(vv) // 20)]
    # outline width (game units): along the middle row from the left edge, run of pixels darker than 0.85 * interior median V
    Hh, Ww = al.shape; row = Hh // 2
    vm = np.median(v[interior]) if interior.any() else np.median(v[op])
    xs = np.where(al[row] > 128)[0]
    w = 0
    if xs.size:
        x = xs[0]
        while x < Ww and al[row, x] > 128 and v[row, x] < 0.85 * vm: w += 1; x += 1
    mir = np.abs(a - a[:, ::-1]).mean() if True else 0
    return dict(
        outline_V_min=round(float(v[band].min()), 2) if band.any() else None,
        outline_V_med=round(float(np.median(v[band])), 2) if band.any() else None,
        dark5_V=round(float(dark.mean()), 2),
        grain_lap_med=round(float(np.median(lap[interior])) * 1000, 1) if interior.any() else None,
        grain_lap_p90=round(float(np.percentile(lap[interior], 90)) * 1000, 1) if interior.any() else None,
        noise_flat_med=round(float(np.median(flat)) * 1000, 1) if flat.size else None,   # x1000 luminance std
        noise_flat_p90=round(float(np.percentile(flat, 90)) * 1000, 1) if flat.size else None,
        hue_p10=round(float(np.percentile((h[sat] + 30) % 360, 10)) - 30) if sat.any() else None,   # reds shown as -30..330
        hue_p90=round(float(np.percentile((h[sat] + 30) % 360, 90)) - 30) if sat.any() else None,
        S_med=round(float(np.median(s[op])), 2), S_p90=round(float(np.percentile(s[op], 90)), 2),
        V_med=round(float(np.median(v[op])), 2),
        rim_dark_px=round(w / unit, 2),
        mirror_diff=round(float(mir), 2),
    )

if __name__ == '__main__':
    import sys, json
    print(json.dumps(measure(Image.open(sys.argv[1]), float(sys.argv[2]) if len(sys.argv) > 2 else 1)))
