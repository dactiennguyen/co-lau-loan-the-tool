"""Post-processing for Codex UI frames (numpy). Global per-pixel colour curves only (no rank mapping, no neighbourhood
colour changes except at the silhouette edge), so flat areas stay flat."""
import numpy as np
from PIL import Image
from common import x1

def arr(im): return np.asarray(im.convert('RGBA')).astype(np.float32)
def img(a): return Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8), 'RGBA')

def key(im):
    """magenta -> transparent; edge pixels mixed with magenta get alpha from the mix and their colour decontaminated."""
    a = arr(im); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = np.minimum(r, b) - g
    bg = (m > 150) & (r > 170) & (b > 170)
    near = np.zeros_like(bg)
    p = np.pad(bg, 3)
    H, W = bg.shape
    for dy in range(7):
        for dx in range(7): near |= p[dy:dy + H, dx:dx + W]
    al = np.full(bg.shape, 255.0)
    edge = near & ~bg & (m > 30)
    al[edge] = np.clip(255 * (1 - (m[edge] - 30) / 140), 0, 255)
    al[bg] = 0
    a[..., 3] = al
    return img(a)

def solid_fill(a, r=3):
    """for semi-transparent / edge pixels take the mean colour of fully solid neighbours (kills magenta fringe)."""
    al = a[..., 3]; solid = (al >= 250).astype(np.float32)
    H, W = al.shape
    acc = np.zeros((H, W, 3), np.float32); n = np.zeros((H, W), np.float32)
    pa = np.pad(a[..., :3] * solid[..., None], ((r, r), (r, r), (0, 0))); ps = np.pad(solid, r)
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            acc += pa[dy:dy + H, dx:dx + W]; n += ps[dy:dy + H, dx:dx + W]
    out = a.copy()
    fix = (al < 250) & (n > 0)
    out[fix, :3] = acc[fix] / n[fix, None]
    return out

def resize(im, size):
    """premultiplied LANCZOS resize."""
    a = arr(im); al = a[..., 3:4] / 255
    pm = np.concatenate([a[..., :3] * al, a[..., 3:4]], -1)
    ch = [Image.fromarray(pm[..., i].astype(np.float32), 'F').resize(size, Image.LANCZOS) for i in range(4)]
    o = np.stack([np.asarray(c) for c in ch], -1)
    o[..., 3] = np.clip(o[..., 3], 0, 255)
    alo = np.maximum(o[..., 3:4], 1e-3) / 255
    o[..., :3] = np.where(o[..., 3:4] > 0.5, o[..., :3] / alo, 0)
    return img(np.clip(o, 0, 255))

def crop(im, thr=128):
    a = arr(im); ys, xs = np.where(a[..., 3] >= thr)
    return im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))

def rgb2hsv(rgb):
    mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn
    s = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    dd = np.maximum(d, 1e-6)
    h = np.where(mx == r, ((g - b) / dd) % 6, np.where(mx == g, (b - r) / dd + 2, (r - g) / dd + 4)) / 6
    return np.where(d > 1e-6, h, 0), s, mx

def hsv2rgb(h, s, v):
    i = np.floor(h * 6) % 6; f = h * 6 - np.floor(h * 6)
    p = v * (1 - s); q = v * (1 - f * s); t = v * (1 - (1 - f) * s)
    conds = [i == k for k in range(6)]
    r = np.select(conds, [v, q, p, p, t, v]); g = np.select(conds, [t, v, v, q, p, p]); b = np.select(conds, [p, p, t, v, v, q])
    return np.stack([r, g, b], -1)

def curve(im, sat=1.0, gamma=1.0, hue_shift=0.0, floor=None, knee=None, pull=None):
    """one global curve: S*=sat, V**=gamma, optional hue shift (turns), optional dark-line lift V<knee -> [floor,knee]."""
    a = arr(im); h, s, v = rgb2hsv(a[..., :3] / 255)
    s = np.clip(s * sat, 0, 1); v = np.clip(v, 0, 1) ** gamma; h = (h + hue_shift) % 1
    if pull is not None:          # (centre deg, keep 0..1, lo, hi): hues in [lo, hi] squeezed toward the source's hue
        c, keep, lo, hi = pull; hd = h * 360; m = (hd >= lo) & (hd <= hi)
        h = np.where(m, (c + (hd - c) * keep) / 360, h)
    if floor is not None:
        lo = v < knee; v = np.where(lo, floor + v * (knee - floor) / knee, v)
    a[..., :3] = hsv2rgb(h, s, v) * 255
    return img(a)

def regularize(im, border, mirror=True, fade=6):
    """Make a clean 9-slice: middle of each edge band = copy of its centre line, centre = centre column (+ the same
    vertical delta on the inner parts of the side bands), corners kept; crossfade `fade` px; optional left->right mirror."""
    a = arr(im); H, W = a.shape[:2]; L, R, T, B = border
    out = a.copy()
    cx, cy = W // 2, H // 2
    # horizontal: columns L..W-R become the centre column
    col = a[:, cx:cx + 1, :].copy()
    if T + B > 0 and H - B - T > 8:             # interior part of the centre column: smooth Codex's +-1 level dither
        seg = col[T:H - B, 0]; k = np.exp(-0.5 * (np.arange(-9, 10) / 3.0) ** 2); k /= k.sum()
        pad = np.pad(seg, ((9, 9), (0, 0)), mode='edge')
        col[T:H - B, 0] = np.stack([np.convolve(pad[:, c], k, 'valid') for c in range(4)], -1)
    for x in range(L, W - R): out[:, x] = col[:, 0]
    for k in range(fade):                       # crossfade from corners into the replicated band
        w = (k + 1) / (fade + 1)
        for x in (L + k, W - R - 1 - k):
            if 0 <= x < W: out[:, x] = a[:, x] * (1 - w) + col[:, 0] * w
    if T + B > 0 and T < H - B:
        a2 = out.copy()
        row = a2[cy:cy + 1, :, :][0]
        cen = a2[:, cx, :]                      # centre column profile
        for y in range(T, H - B):
            # inner (interior-like) pixels of the row follow the centre column's vertical change
            d = cen[y] - cen[cy]
            sim = np.clip(1 - np.abs(row[:, :3] - cen[cy, :3]).sum(-1) / 60, 0, 1)[:, None]
            out[y] = row + np.concatenate([d[None, :3] * sim, np.zeros((W, 1))], -1)
        for k in range(fade):
            w = (k + 1) / (fade + 1)
            for y in (T + k, H - B - 1 - k):
                if 0 <= y < H: out[y] = a2[y] * (1 - w) + out[y] * w
    if mirror:
        out[:, W - (W // 2):] = out[:, :W // 2][:, ::-1]
    return img(out)

def snap_alpha(im, lo=16, hi=240):
    a = arr(im); al = a[..., 3]
    al[al < lo] = 0; al[al > hi] = 255
    return img(a)

# ---- colour maps learned from the ORIGINAL artist's own state pairs (same shape, different colour) ----
def _pairs(names):
    xs, ys = [], []
    for s, d in names:
        A, Bm = arr(x1(s)), arr(x1(d))
        m = (A[..., 3] > 230) & (Bm[..., 3] > 230)
        xs.append(A[m][:, :3]); ys.append(Bm[m][:, :3])
    return np.concatenate(xs), np.concatenate(ys)

def lum(rgb): return (0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]) / 255

def lut_from(pairs, bins=64, smooth=3):
    X, Y = _pairs(pairs); l = lum(X)
    idx = np.clip((l * (bins - 1)).round().astype(int), 0, bins - 1)
    tab = np.full((bins, 3), np.nan); cnt = np.bincount(idx, minlength=bins)
    for c in range(3):
        sm = np.bincount(idx, weights=Y[:, c], minlength=bins)
        tab[:, c] = np.where(cnt > 0, sm / np.maximum(cnt, 1), np.nan)
    known = np.where(cnt > 0)[0]
    for c in range(3): tab[:, c] = np.interp(np.arange(bins), known, tab[known, c])
    k = np.ones(2 * smooth + 1) / (2 * smooth + 1)
    tabp = np.pad(tab, ((smooth, smooth), (0, 0)), mode='edge')
    return np.stack([np.convolve(tabp[:, c], k, 'valid') for c in range(3)], -1)

def apply_lut(im, tab, amount=1.0):
    a = arr(im); l = lum(a[..., :3]); bins = len(tab)
    f = l * (bins - 1); i0 = np.clip(np.floor(f).astype(int), 0, bins - 1); i1 = np.clip(i0 + 1, 0, bins - 1); t = (f - i0)[..., None]
    new = tab[i0] * (1 - t) + tab[i1] * t
    a[..., :3] = a[..., :3] * (1 - amount) + new * amount
    return img(a)

def _dist(mask_bg, maxd):
    """chessboard distance of every pixel to the nearest bg pixel (0 on bg; outside the image counts as bg), capped."""
    H, W = mask_bg.shape; d = np.where(mask_bg, 0, maxd).astype(np.int32); cur = mask_bg.copy()
    for k in range(1, maxd):
        p = np.pad(cur, 1, constant_values=True)
        g = cur.copy()
        for dy in range(3):
            for dx in range(3): g |= p[dy:dy + H, dx:dx + W]
        d = np.where(g & ~cur, k, d); cur = g
    return d

def key2(im, band=2, inner=(3, 5), r=4):
    """magenta key with unmixing: pixels within `band` px of the background take the colour F of the nearby pixels
    `inner` px inside (the outline colour, not the interior) and alpha = projection of (P - M) onto (F - M)."""
    a = arr(im); r_, g_, b_ = a[..., 0], a[..., 1], a[..., 2]
    bg = ((np.minimum(r_, b_) - g_) > 150) & (r_ > 170) & (b_ > 170)
    d = _dist(bg, inner[1] + 2)
    src = (d >= inner[0]) & (d <= inner[1])
    H, W = bg.shape
    acc = np.zeros((H, W, 3), np.float32); n = np.zeros((H, W), np.float32)
    ps = np.pad(src.astype(np.float32), r); pa = np.pad(a[..., :3] * src[..., None], ((r, r), (r, r), (0, 0)))
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            acc += pa[dy:dy + H, dx:dx + W]; n += ps[dy:dy + H, dx:dx + W]
    edge = (d >= 1) & (d <= band) & (n > 0)
    F = acc[edge] / n[edge, None]; P = a[edge, :3]; M = np.array([255, 0, 255], np.float32)
    al = np.clip(((P - M) * (F - M)).sum(-1) / np.maximum(((F - M) ** 2).sum(-1), 1), 0, 1)
    a[..., 3] = np.where(bg, 0, 255)
    a[edge, :3] = F; a[edge, 3] = al * 255
    return img(a)

def outline(im, target_v, width=2, sat_boost=0.15, warm_hue=None):
    """Flash-style coloured outline: the outermost `width` px take a darker shade of their own colour so the band's
    median V hits `target_v` (the source asset's outline V). Per-pixel shade only, no texture."""
    a = arr(im); al = a[..., 3]
    d = _dist(al < 128, width + 1)
    band = (al > 0) & (d <= width)
    h, s, v = rgb2hsv(a[..., :3] / 255)
    cur = np.median(v[band & (al >= 128)]) if (band & (al >= 128)).any() else 1
    f = float(np.clip(target_v / max(cur, 1e-3), 0.3, 1.0))
    v2 = np.where(band, v * f, v); s2 = np.where(band, np.clip(s + sat_boost * (1 - f) * 2, 0, 1), s)
    if warm_hue is not None:      # darkened yellow reads olive; the original gold outlines are orange-brown (27-40 deg)
        hd = h * 360; yel = band & (hd > warm_hue) & (hd < 80)
        h = np.where(yel, warm_hue / 360, h); s2 = np.where(yel, np.maximum(s2, 0.85), s2)
    a[..., :3] = hsv2rgb(h, s2, v2) * 255
    return img(a), f

def gold_lut():
    """blue -> gold map of the original artist: tab -> tab_active for dark..mid tones, then a straight ramp to the
    row_card_selected cream for the near-white inner panels (the mid-light row_card edge pixels gave khaki)."""
    t = lut_from([('tab', 'tab_active')])
    bins = len(t); cut = int(0.66 * (bins - 1))
    A, Bm = arr(x1('row_card')), arr(x1('row_card_selected'))
    m = (A[..., 3] > 250) & (Bm[..., 3] > 250) & (lum(A[..., :3]) > 0.95)
    cream = np.median(Bm[m][:, :3], 0)
    for i in range(cut, bins):
        w = min(1.0, (i - cut) / max(1, int(0.96 * (bins - 1)) - cut))
        t[i] = t[cut] * (1 - w) + cream * w
    return t

def edge_hue(im, width=3, inner=(4, 7), r=4, max_diff=12):
    """Codex outlines drift to grey-violet next to the magenta ground; give the outermost `width` px the hue of the rim
    just inside them (mean colour of the pixels `inner` px in), keeping their own S and V."""
    a = arr(im); al = a[..., 3]
    d = _dist(al < 128, inner[1] + 2)
    src = (d >= inner[0]) & (d <= inner[1]) & (al >= 250)
    H, W = al.shape
    acc = np.zeros((H, W, 3), np.float32); n = np.zeros((H, W), np.float32)
    ps = np.pad(src.astype(np.float32), r); pa = np.pad(a[..., :3] * src[..., None], ((r, r), (r, r), (0, 0)))
    for dy in range(2 * r + 1):
        for dx in range(2 * r + 1):
            acc += pa[dy:dy + H, dx:dx + W]; n += ps[dy:dy + H, dx:dx + W]
    band = (al > 0) & (d <= width) & (n > 0)
    h, s, v = rgb2hsv(a[..., :3] / 255)
    hi, si, _ = rgb2hsv(acc / np.maximum(n, 1)[..., None] / 255)
    dh = np.abs(((h - hi + 0.5) % 1) - 0.5) * 360
    fix = band & (dh > max_diff) & (si > 0.15)
    h2 = np.where(fix, hi, h)
    a[..., :3] = hsv2rgb(h2, s, v) * 255
    return img(a)
