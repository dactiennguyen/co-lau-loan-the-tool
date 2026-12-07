"""Login/splash background drawn by code (design/ui-art/login, hướng A 07/12): flat vector, layered paper-cut style.
Hoa Lư at sunset: karst towers in 5 depth layers, river with reflections, reed plumes (cờ lau) in both lower corners,
watchtower with red banners, egrets. Every shape is a clean polygon rendered at 2x then downsampled (smooth edges,
no texture). Parametric in W, H so landscape and portrait come from the same code.
python3.13 vector.py [out_dir]  -> vec_land.png (1920x1080), vec_port.png (1080x1920)"""
import math, random, sys
import numpy as np
from PIL import Image, ImageDraw

SS = 2  # supersample

def hexc(s):
    s = s.lstrip('#'); return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)], float)

def mix(a, b, t):
    return a + (b - a) * t

class Canvas:
    def __init__(s, W, H):
        s.W, s.H = W * SS, H * SS
        s.img = np.zeros((s.H, s.W, 3), float)

    def vgrad(s, stops, y0=0, y1=None):
        """fill rows y0..y1 (2x px) with a vertical gradient through (t, colour) stops."""
        y1 = s.H if y1 is None else y1
        ys = np.linspace(0, 1, y1 - y0)
        col = np.zeros((len(ys), 3))
        for i in range(len(stops) - 1):
            (ta, ca), (tb, cb) = stops[i], stops[i + 1]
            m = (ys >= ta) & (ys <= tb)
            u = ((ys[m] - ta) / max(tb - ta, 1e-6))[:, None]
            u = u * u * (3 - 2 * u)  # smoothstep between stops
            col[m] = ca + (cb - ca) * u
        return col

    def mask(s, polys):
        m = Image.new('L', (s.W, s.H), 0)
        d = ImageDraw.Draw(m)
        for p in polys:
            d.polygon([(x * SS, y * SS) for x, y in p], fill=255)
        return np.asarray(m, float) / 255

    def ellipse_mask(s, items):
        m = Image.new('L', (s.W, s.H), 0)
        d = ImageDraw.Draw(m)
        for (cx, cy, rx, ry) in items:
            d.ellipse([(cx - rx) * SS, (cy - ry) * SS, (cx + rx) * SS, (cy + ry) * SS], fill=255)
        return np.asarray(m, float) / 255

    def paint(s, m, colour, alpha=1.0):
        """colour: (3,) or (H,3) per-row gradient or (H,W,3)."""
        c = np.asarray(colour, float)
        if c.ndim == 2: c = c[:, None, :]
        a = (m * alpha)[..., None]
        s.img = s.img * (1 - a) + c * a

    def rowgrad(s, top, bottom, ya, yb):
        """per-row colour array for the whole canvas: top colour at y=ya, bottom at y=yb (1x units), clamped."""
        ys = np.arange(s.H) / SS
        t = np.clip((ys - ya) / max(yb - ya, 1), 0, 1)[:, None]
        return top + (bottom - top) * t

    def save(s, path, W, H):
        im = Image.fromarray(np.clip(s.img, 0, 255).astype(np.uint8))
        im.resize((W, H), Image.LANCZOS).save(path)


def karst_profile(xs, towers, base):
    """height above base line for each x: union of rounded limestone towers."""
    h = np.zeros_like(xs)
    for (cx, wl, wr, ht, p) in towers:
        for (dx, sw, sh) in ((0, 1, 1), (0.45, 0.55, 0.78), (-0.5, 0.5, 0.66)):
            c0 = cx + dx * (wr if dx > 0 else wl)
            t = np.where(xs < c0, (xs - c0) / (wl * sw), (xs - c0) / (wr * sw))
            inside = np.abs(t) < 1
            v = np.zeros_like(xs)
            v[inside] = ht * sh * (1 - np.abs(t[inside]) ** p) ** 0.62
            h = np.maximum(h, v)
    return h + base


def cut(c, poly, fill, rim, shadow=True, rim_px=4):
    """paint a paper-cut layer: thin hard shadow on what is behind, the fill, a light rim along the top edge."""
    m = c.mask([poly])
    if shadow:
        sh = np.roll(m, 5 * SS, axis=0); sh = np.roll(sh, 3 * SS, axis=1); sh[:5 * SS] = 0; sh[:, :3 * SS] = 0
        c.paint(np.clip(sh - m, 0, 1), np.array([40, 20, 60.]), 0.22)
    c.paint(m, fill)
    below = np.roll(m, rim_px * SS, axis=0); below[:rim_px * SS] = m[:rim_px * SS]
    c.paint(np.clip(m - below, 0, 1), rim, 0.55)
    return m


def layer_poly(xs, ytop):
    pts = [(float(x), float(y)) for x, y in zip(xs, ytop)]
    return [(xs[0], 10_000)] + pts + [(xs[-1], 10_000)]


def towers_for(rng, W, n, hmin, hmax, wmin, wmax, avoid=None):
    out = []
    for i in range(n):
        cx = rng.uniform(-0.05, 1.05) * W
        if avoid and avoid[0] < cx < avoid[1] and rng.random() < 0.7:
            cx = rng.choice([rng.uniform(-0.05, avoid[0]), rng.uniform(avoid[1], 1.05)]) * 1 if False else cx
        w = rng.uniform(wmin, wmax)
        out.append((cx, w * rng.uniform(0.8, 1.2), w * rng.uniform(0.8, 1.2), rng.uniform(hmin, hmax), rng.uniform(2.2, 4.5)))
    return out


def reed(c, x0, y0, length, bend, plume, col_stem, col_plume, col_rim, lean=1):
    """one reed: curved stem (tapered polygon) that continues into a long feathery plume drooping with the wind."""
    n = 24
    pts = [(x0 + lean * bend * (i / n) ** 2, y0 - length * (i / n)) for i in range(n + 1)]
    wid = 2.6
    left = [(x - wid * (1 - 0.55 * i / n), y) for i, (x, y) in enumerate(pts)]
    right = [(x + wid * (1 - 0.55 * i / n), y) for i, (x, y) in enumerate(pts)]
    c.paint(c.mask([left + right[::-1]]), col_stem)
    tx, ty = pts[-1]
    a0 = math.atan2(pts[-1][1] - pts[-3][1], pts[-1][0] - pts[-3][0])
    m = 28
    cl, x, y = [], tx, ty
    for i in range(m + 1):
        u = i / m
        a = a0 + lean * 1.35 * u ** 1.3  # bends over toward the wind side and droops
        cl.append((x, y, a, u))
        x += plume / m * math.cos(a); y += plume / m * math.sin(a)
    def band(scale, shift):
        up, dn = [], []
        for (x, y, a, u) in cl:
            w = plume * 0.16 * scale * math.sin(math.pi * min(1, u ** 0.6)) + 0.6
            nx, ny = -math.sin(a), math.cos(a)
            up.append((x + nx * (w + shift), y + ny * (w + shift)))
            dn.append((x - nx * (w - shift), y - ny * (w - shift)))
        return up + dn[::-1]
    c.paint(c.mask([band(1.0, 0)]), col_rim)
    c.paint(c.mask([band(0.72, -plume * 0.025)]), col_plume)


def banner(c, x, y, h, w, phase, col, dark):
    pole = [(x - 3, y), (x + 3, y), (x + 3, y + h), (x - 3, y + h)]
    c.paint(c.mask([pole]), dark)
    top, n = [], 20
    for i in range(n + 1):
        t = i / n
        top.append((x + 3 + w * t, y + 8 + 10 * math.sin(phase + t * 4) * t))
    bot = [(x + 3 + w * t * 0.92, y + 8 + w * 0.55 + 12 * math.sin(phase + 0.8 + t * 4) * t) for t in [i / n for i in range(n, -1, -1)]]
    flag = top + bot
    c.paint(c.mask([flag]), col)
    trim = [(px, py + 4) for px, py in top[:-1]] + [(px, py) for px, py in top[::-1][1:]]
    c.paint(c.mask([[(px, py) for px, py in top] + [(px, py + 7) for px, py in top[::-1]]]), hexc('#ffcf5a'))


def tower(c, x, ybase, s, dark, roof):
    """little watchtower: stilts, cabin, curved tiled roof with upturned eaves."""
    legs = [[(x - 34 * s, ybase), (x - 28 * s, ybase), (x - 22 * s, ybase - 70 * s), (x - 28 * s, ybase - 70 * s)],
            [(x + 28 * s, ybase), (x + 34 * s, ybase), (x + 28 * s, ybase - 70 * s), (x + 22 * s, ybase - 70 * s)],
            [(x - 30 * s, ybase - 34 * s), (x + 30 * s, ybase - 34 * s), (x + 30 * s, ybase - 28 * s), (x - 30 * s, ybase - 28 * s)]]
    cabin = [(x - 32 * s, ybase - 70 * s), (x + 32 * s, ybase - 70 * s), (x + 30 * s, ybase - 108 * s), (x - 30 * s, ybase - 108 * s)]
    rf = []
    for i in range(21):
        t = i / 20
        xx = x + (t - 0.5) * 110 * s
        sag = -6 * s * math.cos((t - 0.5) * math.pi)  # curved ridge line
        rf.append((xx, ybase - 108 * s + sag - (18 * s if t in (0, 1) else 0)))
    roof_poly = [(x - 62 * s, ybase - 120 * s)] + rf[1:-1] + [(x + 62 * s, ybase - 120 * s), (x + 26 * s, ybase - 150 * s), (x - 26 * s, ybase - 150 * s)]
    c.paint(c.mask(legs + [cabin]), dark)
    c.paint(c.mask([roof_poly]), roof)
    win = [(x - 16 * s, ybase - 80 * s), (x + 16 * s, ybase - 80 * s), (x + 16 * s, ybase - 98 * s), (x - 16 * s, ybase - 98 * s)]
    c.paint(c.mask([win]), hexc('#ffb547'))


def bird(c, x, y, s, col, flap):
    pts = []
    for side in (-1, 1):
        for i in range(9):
            t = i / 8
            pts.append((x + side * 22 * s * t, y - 9 * s * math.sin(t * math.pi) * flap + 6 * s * t * t))
    left = pts[:9]; right = pts[9:]
    shape = left[::-1] + [(x, y + 3 * s)] + right + [(px, py + 3.5 * s * (1 - abs(px - x) / (22 * s))) for px, py in right[::-1]] + \
        [(x, y + 6 * s)] + [(px, py + 3.5 * s * (1 - abs(px - x) / (22 * s))) for px, py in left]
    c.paint(c.mask([shape]), col)


def scene(W, H, seed=7):
    rng = random.Random(seed)
    c = Canvas(W, H)
    port = H > W
    hz = H * (0.60 if not port else 0.58)  # horizon / water line
    # --- palette (sunset, plum karsts) ---
    sky = [(0.0, hexc('#3d2c74')), (0.30, hexc('#8b4a8e')), (0.52, hexc('#e0697a')), (0.72, hexc('#f7a15a')), (1.0, hexc('#ffe1a0'))]
    col = c.vgrad(sky, 0, int(hz * SS))
    c.img[:int(hz * SS)] = col[:, None, :]
    # sun + halo rings (flat translucent discs)
    sx, sy, sr = W * (0.62 if not port else 0.5), hz - H * (0.10 if not port else 0.07), min(W, H) * 0.13
    for k, a in ((2.1, 0.10), (1.6, 0.16), (1.25, 0.25)):
        c.paint(c.ellipse_mask([(sx, sy, sr * k, sr * k)]), hexc('#ffe9b0'), a)
    c.paint(c.ellipse_mask([(sx, sy, sr, sr)]), hexc('#fff4cf'))
    # long flat clouds (stacked capsules, flat bottom)
    for (cx, cy, L, th) in ([(0.16, 0.16, 0.22, 0.030), (0.84, 0.10, 0.26, 0.028), (0.30, 0.34, 0.16, 0.022), (0.80, 0.36, 0.18, 0.024)]
                            if not port else [(0.22, 0.12, 0.42, 0.018), (0.80, 0.22, 0.40, 0.016), (0.30, 0.40, 0.30, 0.014)]):
        X, Y, Lx, T = cx * W, cy * H, L * W, th * H
        polys = []
        for j, (dx, dw, dy) in enumerate([(0, 1.0, 0), (-0.18, 0.55, -1), (0.12, 0.45, -2)]):
            x0 = X - Lx * dw / 2 + dx * Lx; y0 = Y + dy * T * 0.9
            polys.append((x0, y0, Lx * dw, T))
        m = Image.new('L', (c.W, c.H), 0); d = ImageDraw.Draw(m)
        for (x0, y0, lw, t) in polys:
            d.rounded_rectangle([x0 * SS, (y0 - t / 2) * SS, (x0 + lw) * SS, (y0 + t / 2) * SS], radius=t / 2 * SS, fill=255)
        cy_col = c.vgrad(sky, 0, int(hz * SS))[min(int(Y * SS), int(hz * SS) - 1)]
        c.paint(np.asarray(m, float) / 255, mix(cy_col, hexc('#ffe6c4'), 0.55))
    xs = np.linspace(-20, W + 20, 700)
    # --- karst layers, far -> near (only far ones reach the middle) ---
    layers = [  # (n towers, hmin, hmax, wmin, wmax, base offset above horizon, colour, mist)
        (16, 0.12, 0.22, 0.022, 0.045, 0.000, '#c98aa6', '#f3b98e'),
        (12, 0.17, 0.32, 0.026, 0.052, -0.005, '#a2668f', '#e79a86'),
        (9, 0.24, 0.42, 0.030, 0.060, -0.010, '#78497a', '#c77887'),
    ]
    sc = H if not port else H * 0.62
    refl = []
    for li, (n, h0, h1, w0, w1, off, colr, mist) in enumerate(layers):
        tw = []
        for i in range(n):
            cx = (i + rng.uniform(0.1, 0.9)) / n * W * 1.1 - W * 0.05
            w = rng.uniform(w0, w1) * (W if not port else W * 1.5)
            centre = abs(cx - W / 2) < W * 0.18
            ht = rng.uniform(h0, h1) * sc * (0.6 if centre and li == 2 else 1)
            tw.append((cx, w * rng.uniform(0.8, 1.25), w * rng.uniform(0.8, 1.25), ht, rng.uniform(2.4, 4.6)))
        prof = karst_profile(xs, tw, 0)
        ytop = hz + off * H - prof
        rows = c.rowgrad(hexc(colr), hexc(mist), hz - max(prof) * 0.9, hz + 2)
        cut(c, layer_poly(xs, ytop), rows, hexc('#ffd9a8'), shadow=li > 0, rim_px=3)
        refl.append((ytop, colr))
    # --- water ---
    wy0 = int(hz * SS)
    water = c.vgrad([(0, hexc('#f2a978')), (0.25, hexc('#c86f87')), (1, hexc('#4a3375'))], wy0, c.H)
    c.img[wy0:] = water[:, None, :]
    for ytop, colr in refl:  # mirrored karst silhouettes, faint
        ym = 2 * hz - ytop
        poly = [(xs[0], hz)] + [(float(x), float(min(y, hz + H))) for x, y in zip(xs, ym)] + [(xs[-1], hz)]
        c.paint(c.mask([poly]), hexc(colr), 0.28)
    # sun reflection strokes
    for i in range(9):
        y = hz + 10 + i * (H * 0.022) * (1 + i * 0.25)
        L = sr * (1.5 - i * 0.12) * rng.uniform(0.7, 1.1)
        if L < 10: break
        x0 = sx - L / 2 + rng.uniform(-sr * 0.25, sr * 0.25)
        m = Image.new('L', (c.W, c.H), 0); d = ImageDraw.Draw(m)
        t = max(3, 9 - i * 0.6)
        d.rounded_rectangle([x0 * SS, (y - t / 2) * SS, (x0 + L) * SS, (y + t / 2) * SS], radius=t / 2 * SS, fill=255)
        c.paint(np.asarray(m, float) / 255, hexc('#ffe4a8'), 0.85 - i * 0.06)
    # sampan
    bx, by, bs = W * (0.42 if not port else 0.36), hz + H * (0.10 if not port else 0.07), (1.0 if not port else 0.9)
    hull = [(bx - 70 * bs, by - 8 * bs), (bx + 80 * bs, by - 12 * bs), (bx + 60 * bs, by + 6 * bs), (bx - 55 * bs, by + 6 * bs)]
    roofb = []
    for i in range(17):
        t = i / 16; roofb.append((bx - 30 * bs + 60 * bs * t, by - 12 * bs - 22 * bs * math.sin(t * math.pi)))
    c.paint(c.mask([hull, roofb]), hexc('#3a2350'))
    pole = [(bx + 70 * bs, by - 10 * bs), (bx + 73 * bs, by - 10 * bs), (bx + 40 * bs, by - 80 * bs), (bx + 37 * bs, by - 80 * bs)]
    c.paint(c.mask([pole]), hexc('#3a2350'))
    for i in range(3):
        m = Image.new('L', (c.W, c.H), 0); d = ImageDraw.Draw(m)
        y = by + 14 * bs + i * 9; L = (150 - i * 30) * bs
        d.rounded_rectangle([(bx - L / 2) * SS, (y - 2) * SS, (bx + L / 2) * SS, (y + 2) * SS], radius=2 * SS, fill=255)
        c.paint(np.asarray(m, float) / 255, hexc('#f7b98a'), 0.6)
    # --- near karst banks left and right (frame the panel) ---
    def bank(side, towers, colr, mist, base):
        prof = karst_profile(xs, towers, 0)
        ytop = base - prof
        keep = prof > 0.5
        idx = np.where(keep)[0]
        poly = [(float(xs[idx[0]]), base)] + [(float(xs[i]), float(ytop[i])) for i in idx] + [(float(xs[idx[-1]]), base)]
        top = base - max(prof)
        cut(c, poly, c.rowgrad(hexc(colr), hexc(mist), top, base + 20), hexc('#ff9f7a'), rim_px=4)
        # reflection
        rpoly = [(x, 2 * base - y) for x, y in poly]
        c.paint(c.mask([rpoly]), hexc(colr), 0.35)
        return ytop
    if not port:
        L1 = [(W * 0.02, W * 0.10, W * 0.07, H * 0.55, 3.0), (W * 0.13, W * 0.06, W * 0.06, H * 0.44, 3.6), (W * 0.22, W * 0.05, W * 0.05, H * 0.20, 2.6)]
        R1 = [(W * 0.97, W * 0.08, W * 0.10, H * 0.50, 3.2), (W * 0.87, W * 0.06, W * 0.05, H * 0.40, 3.8), (W * 0.77, W * 0.05, W * 0.05, H * 0.22, 2.6)]
    else:
        L1 = [(W * 0.02, W * 0.16, W * 0.12, H * 0.46, 3.0), (W * 0.20, W * 0.08, W * 0.08, H * 0.26, 3.4)]
        R1 = [(W * 0.98, W * 0.14, W * 0.16, H * 0.50, 3.2), (W * 0.80, W * 0.08, W * 0.08, H * 0.30, 3.6)]
    base = hz + H * 0.015
    bank(-1, L1, '#4d2c63', '#8c4f78', base)
    ytopR = bank(1, R1, '#4d2c63', '#8c4f78', base)
    # watchtower on the right karst + banners
    tx = W * (0.86 if not port else 0.80)
    i = int(np.argmin(np.abs(xs - tx)))
    ty = float(ytopR[i]) + 6
    tower(c, tx, ty, (1.0 if not port else 0.9), hexc('#2e1a45'), hexc('#3b2152'))
    banner(c, tx - 70, ty - 230, 230, 70, 0.4, hexc('#d8323f'), hexc('#2e1a45'))
    banner(c, tx + 70, ty - 200, 200, 60, 1.6, hexc('#d8323f'), hexc('#2e1a45'))
    # --- foreground ground + reeds in both lower corners ---
    gy = H * (0.86 if not port else 0.88)
    for side in (-1, 1):
        pts = []
        for i in range(41):
            t = i / 40
            x = (t * W * 0.42) if side < 0 else (W - t * W * 0.42)
            y = gy - H * 0.05 * math.cos(t * math.pi / 2) + H * 0.16 * (1 - math.cos(t * math.pi / 2)) ** 1.6
            pts.append((x, y))
        poly = pts + [(pts[-1][0], H + 10), (0 if side < 0 else W, H + 10)]
        c.paint(c.mask([poly]), hexc('#2b1840'))
    stem, plume, rim = hexc('#3a2350'), hexc('#ffe9c2'), hexc('#f59b5a')
    for side in (-1, 1):
        for k in range(24 if not port else 18):
            t = rng.random() ** 1.4
            x = (t * W * 0.36) if side < 0 else (W - t * W * 0.36)
            y = gy + H * 0.12 * rng.random()
            Ls = H * (0.30 if not port else 0.20) * (1 - t * 0.65) * rng.uniform(0.7, 1.15)
            reed(c, x, y, Ls, Ls * rng.uniform(0.12, 0.30), Ls * rng.uniform(0.40, 0.55), stem, plume, rim, lean=1)
    # birds
    for (bx_, by_, s, fl) in ([(0.24, 0.20, 1.0, 1.0), (0.28, 0.24, 0.85, 0.7), (0.20, 0.25, 0.8, 0.9), (0.32, 0.28, 0.7, 1.0), (0.17, 0.30, 0.65, 0.6)]
                              if not port else [(0.20, 0.30, 1.0, 1.0), (0.27, 0.33, 0.85, 0.7), (0.14, 0.34, 0.8, 0.9)]):
        bird(c, bx_ * W, by_ * H, s * (1.3 if not port else 1.4), hexc('#fff0dc'), fl)
    return c


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'
    scene(1920, 1080).save(out + '/vec_land.png', 1920, 1080)
    scene(1080, 1920).save(out + '/vec_port.png', 1080, 1920)
    print('ok')
