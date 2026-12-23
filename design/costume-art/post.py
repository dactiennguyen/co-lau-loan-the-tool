"""post.py <key> <n>...: tách nền Codex, khớp vào khung 0 của tấm mẫu -> ai/<key>/f0_<n>.png."""
import sys
from PIL import Image, ImageFilter
from cmeta import *
TPL = {r[0]: (int(r[1]), (0, 255, 0) if r[2:] == ['g'] else (255, 0, 255)) for r in (l.split() for l in open('ai/templates.txt'))}

def key(im, bg, t0=60, t1=150):
    im = im.convert('RGBA'); px = im.load(); w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            d = ((r - bg[0]) ** 2 + (g - bg[1]) ** 2 + (b - bg[2]) ** 2) ** .5
            if d < t0: px[x, y] = (0, 0, 0, 0)
            elif d < t1:
                k = (d - t0) / (t1 - t0)
                # bỏ ánh nền ở viền: kéo màu về phía ngược nền
                if bg == (255, 0, 255): g2 = g; r = min(r, g2 + 40); b = min(b, g2 + 40)
                else: g = min(g, max(r, b) + 30)
                px[x, y] = (r, g, b, int(255 * k))
    return im

def biggest(im):
    """giữ mảng lớn nhất (bỏ đốm)"""
    a = im.getchannel('A').point(lambda v: 255 if v > 20 else 0)
    bb = a.getbbox(); return im.crop(bb)

def fit(key_, n):
    sheet, bg = TPL[key_]
    m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    f0 = frame_img(img, m['frames'][0]); tb = f0.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
    raw = key(Image.open(f'ai/{key_}/codex_{n}.png'), bg)
    raw.save(f'ai/{key_}/key_{n}.png')
    nb = raw.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
    cut = raw.crop(nb)
    th = tb[3] - tb[1]; s = th / cut.height
    small = cut.resize((max(1, round(cut.width * s)), th), Image.LANCZOS)
    pad = max(0, (small.width + 8 - f0.width + 1) // 2)  # mũ rộng hơn khung gốc: nới khung hai bên
    out = Image.new('RGBA', (f0.width + 2 * pad, f0.height))
    cx = (tb[0] + tb[2]) / 2 + pad
    out.alpha_composite(small, (round(cx - small.width / 2), tb[1]))
    out.save(f'ai/{key_}/f0_{n}.png')
    return f0, out

if __name__ == '__main__':
    k = sys.argv[1]
    for n in sys.argv[2:]: fit(k, n)
