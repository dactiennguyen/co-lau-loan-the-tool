"""Hậu kỳ ảnh Codex: tách nền magenta, thu về cỡ game, khớp phân bố S/V với ảnh gốc, nét tối thành nét màu.
python3 fix.py out.png ref.png result.png [scale] [strength]"""
import sys, colorsys, bisect
from PIL import Image, ImageFilter

def key(im):
    im = im.convert('RGBA'); px = im.load(); W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            m = min(r, b) - g                    # mức "magenta"
            if m > 150 and r > 180 and b > 180: px[x, y] = (0, 0, 0, 0); continue
            if m > 40:                           # viền lẫn magenta: giảm alpha + khử ám
                al = max(0, min(255, int(255 * (1 - (m - 40) / 140))))
                r2 = min(r, g + (r - min(r, b)) + 30); b2 = min(b, g + 30)
                px[x, y] = (r2 if r > b else r, g, b2, al)
    return im

def hsv_list(im):
    out = []
    for r, g, b, a in im.getdata():
        if a > 200: out.append(colorsys.rgb_to_hsv(r / 255, g / 255, b / 255))
    return out

def stats(im):
    l = hsv_list(im); s = sorted(p[1] for p in l); v = sorted(p[2] for p in l)
    dark = sorted(l, key=lambda p: p[2])[:max(1, len(l) // 20)]
    q = lambda a, f: a[int(f * (len(a) - 1))]
    return dict(S_med=round(q(s, .5), 2), S_p90=round(q(s, .9), 2), V_med=round(q(v, .5), 2),
                dark_V=round(sum(p[2] for p in dark) / len(dark), 2), dark_S=round(sum(p[1] for p in dark) / len(dark), 2))

def match(im, ref, strength):
    rs = hsv_list(ref); S = sorted(p[1] for p in rs); V = sorted(p[2] for p in rs)
    me = hsv_list(im); mS = sorted(p[1] for p in me); mV = sorted(p[2] for p in me)
    def tr(val, mine, theirs):
        f = bisect.bisect_left(mine, val) / max(1, len(mine) - 1)
        return theirs[min(len(theirs) - 1, int(f * (len(theirs) - 1)))]
    px = im.load(); W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a == 0: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            s2 = s + (tr(s, mS, S) - s) * strength; v2 = v + (tr(v, mV, V) - v) * strength
            rr, gg, bb = colorsys.hsv_to_rgb(h, s2, v2)
            px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return im

def colour_lines(im, vmax=0.33, smin=0.62):
    """Nét tối lấy hue của vùng sáng gần nhất (nét theo màu vật), saturation tối thiểu như gốc."""
    W, H = im.size; src = im.copy().load(); px = im.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = src[x, y]
            if a < 128: continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v > vmax: continue
            best = None
            for d in (2, 3, 5):
                for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H:
                        r2, g2, b2, a2 = src[xx, yy]
                        if a2 > 200:
                            hh, ss, vv = colorsys.rgb_to_hsv(r2 / 255, g2 / 255, b2 / 255)
                            if vv > 0.42 and ss > 0.25 and (best is None or ss > best[1]): best = (hh, ss)
                if best: break
            if best:
                rr, gg, bb = colorsys.hsv_to_rgb(best[0], max(s, smin), v)
                px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return im

if __name__ == '__main__':
    src, ref, dst = sys.argv[1:4]
    scale = float(sys.argv[4]) if len(sys.argv) > 4 else 0.5
    strength = float(sys.argv[5]) if len(sys.argv) > 5 else 0.8
    refim = Image.open(ref).convert('RGBA')
    im = key(Image.open(src))
    print('codex raw', stats(im))
    im = im.resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)
    im = match(im, refim, strength)
    im = colour_lines(im)
    im.save(dst)
    print('ref     ', stats(refim)); print('result  ', stats(im))

def defringe(im, r=3):
    """Pixel mép (alpha chưa đủ hoặc sát nền trong suốt) lấy màu trung bình của pixel đặc bên trong gần đó: hết viền hồng."""
    W, H = im.size; src = im.copy().load(); px = im.load()
    def solid(x, y):
        c = src[x, y]; return c[3] == 255 and not (min(c[0], c[2]) - c[1] > 25)
    for y in range(H):
        for x in range(W):
            c = src[x, y]
            if c[3] == 0: continue
            edge = c[3] < 255 or min(c[0], c[2]) - c[1] > 25 or any(
                0 <= x + dx < W and 0 <= y + dy < H and src[x + dx, y + dy][3] == 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if not edge: continue
            acc = [0, 0, 0]; n = 0
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and solid(xx, yy):
                        q = src[xx, yy]; acc[0] += q[0]; acc[1] += q[1]; acc[2] += q[2]; n += 1
            if n: px[x, y] = (acc[0] // n, acc[1] // n, acc[2] // n, c[3])
    return im
