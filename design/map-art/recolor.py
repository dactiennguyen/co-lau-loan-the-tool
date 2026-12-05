"""Region-masked hue/sat/value recolour, the way the original 14->15->16 tilesets were made.
Rule: (rects, hue_lo, hue_hi, cond, op). rects in 96-px cells (c0,r0,c1,r1) inclusive-exclusive or pixel boxes.
op: ('rot', dh, s_mul, v_mul, v_add) or ('tint', h, s_mul, s_add, v_mul, v_add).
First matching rule wins; hue edges blend over 10 degrees."""
import colorsys
from PIL import Image

def in_rects(x, y, rects):
    for c0, r0, c1, r1 in rects:
        if c0 * 96 <= x < c1 * 96 and r0 * 96 <= y < r1 * 96:
            return True
    return False

def hue_w(h, lo, hi, soft=10):
    if lo is None:
        return 1.0
    if lo <= hi:
        d = 0 if lo <= h <= hi else min(abs(h - lo), abs(h - hi), 360 - abs(h - lo), 360 - abs(h - hi))
    else:  # wraps 360
        d = 0 if (h >= lo or h <= hi) else min(abs(h - lo), abs(h - hi))
    return max(0.0, 1 - d / soft)

def apply(h, s, v, op):
    if op[0] == 'rot':
        _, dh, sm, vm, va = op
        return (h + dh) % 360, min(1, s * sm), min(1, max(0, v * vm + va))
    _, th, sm, sa, vm, va = op
    return th, min(1, s * sm + sa), min(1, max(0, v * vm + va))

def recolor(src, rules, out):
    im = recolor_im(Image.open(src).convert('RGBA'), rules)
    im.save(out)
    return im

def recolor_im(im, rules):
    """Recolour an RGBA image in place and return it."""
    p = im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = p[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            h *= 360
            rem = 1.0
            r0, g0, b0 = r, g, b
            acc = [0.0, 0.0, 0.0]
            for rects, lo, hi, cond, op in rules:
                if rects and not in_rects(x, y, rects):
                    continue
                if cond and not cond(h, s, v):
                    continue
                w = 1.0 if (op[0] == 'tint' and lo is None) else hue_w(h, lo, hi)
                if s < 0.08 and op[0] == 'rot':
                    w = 0  # greys have no meaningful hue
                if w <= 0:
                    continue
                h2, s2, v2 = apply(h, s, v, op)
                r2, g2, b2 = colorsys.hsv_to_rgb(h2 / 360, s2, v2)
                w *= rem
                acc[0] += r2 * 255 * w; acc[1] += g2 * 255 * w; acc[2] += b2 * 255 * w
                rem -= w
                if rem <= 1e-6:
                    break
            r = round(acc[0] + r0 * rem); g = round(acc[1] + g0 * rem); b = round(acc[2] + b0 * rem)
            p[x, y] = (r, g, b, a)
    return im
