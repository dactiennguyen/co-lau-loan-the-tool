"""Đưa tháp đã chốt (chot.png, nền hồng) vào game: tách nền, cắt 12 tầng + bệ, ghép trời với nền cỏ. Chạy: /usr/bin/python3 install.py
Mép cắt là mép trên của mái từng tầng; số đo ghi ở HudTrialsSpec.Tower."""
import sys
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter
D = Path(__file__).resolve().parent; R = D.parents[2]; GA = R / 'games/Assets/GameAssets'; OUT = GA / 'ui/tower'
sys.path.insert(0, str(R / 'design/map-art'))
from kitbash import CELL, load_bin, sheet, MAPS
X0, X1 = 120, 1416                      # bề ngang tháp trong tranh 1536×1280
CUT = [1137, 1047, 945, 848, 752, 650, 549, 448, 351, 249, 151, 0]   # mép trên tầng 1…12
BASE, END, K, LAP = 1237, 1280, .75, 32   # LAP: ảnh tầng 2…12 thò xuống dưới mép cắt
def key(im):
    im = im.convert('RGB'); r, g, b = im.split(); m = ImageChops.subtract(ImageChops.darker(r, b), g)
    a = m.point(lambda v: 255 if v < 60 else max(0, int(255 - (v - 60) * 255 / 150)))
    near = m.point(lambda v: 255 if v > 200 else 0).filter(ImageFilter.MaxFilter(7)); a = ImageChops.lighter(a, ImageChops.invert(near))
    cap = g.point(lambda v: min(255, v + 45)); im.paste(Image.merge('RGB', (ImageChops.darker(r, cap), g, ImageChops.darker(b, cap))), (0, 0), near); im.putalpha(a); return im
def small(im, k):
    """Thu nhỏ có nhân alpha để mép không ám hồng."""
    p = im.convert('RGBa'); return p.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS).convert('RGBA')
def ground(w, h):
    """Dải cỏ của M16 (ô gốc của game), rộng w."""
    b, ts, rows, cols = load_bin(MAPS / 'M16.bin'); sh = sheet(ts); per = sh.width // CELL; r, c, n = 13, 54, 9; im = Image.new('RGBA', (CELL * 24, CELL * 2))
    for x in range(24):
        for y in range(2):
            i = b[15 + (r + y) * cols + c + 2 + x % 5] - 1
            if i >= 0: im.alpha_composite(sh.crop(((i % per) * CELL, (i // per) * CELL, (i % per + 1) * CELL, (i // per + 1) * CELL)), (x * CELL, y * CELL))
    return small(im, .5).crop((0, 0, w, h))
def sky(w=973, h=814):
    near, far = [small(Image.open(GA / f'maps/{n}.png').convert('RGBA'), 1.15) for n in (10020, 10019)]; im = Image.new('RGBA', (w, h), far.getpixel((3, 3))[:3] + (255,))
    for x in range(0, w, far.width): im.alpha_composite(far, (x, 0))
    y = h - near.height + 190
    for x in range(0, w, near.width): im.alpha_composite(near.crop((0, max(0, -y), near.width, near.height)), (x, max(0, y)))
    im = Image.blend(im, Image.new('RGBA', im.size, (206, 232, 240, 255)), .25); im.alpha_composite(ground(w, 62), (0, h - 62)); return im.convert('RGB')
def shift(t):
    """Đầu mái cong nhô cao hơn thân mái: giữa hai mép cắt, phần nằm trong bề ngang tường là của tầng trên. Trả về, cho mỗi tầng, mặt nạ phần đó."""
    lum = t.convert('L').load(); a = t.getchannel('A').load(); out = []
    for top in CUT[:-1]:
        xs = [x for x in range(t.width) if a[x, top - 8] > 128]; l, r = xs[0], xs[-1]; m = Image.new('L', t.size, 0); d = ImageDraw.Draw(m)
        ys = {x: next((y for y in range(top - 4, top + 34) if lum[x, y] < 75), top) for x in range(l + 10, r - 9)}
        mid = sorted(ys.values())[len(ys) // 2]
        d.rectangle((l - 3, top, r + 3, mid - 1), fill=255)
        out.append(m)
    return out
if __name__ == '__main__':
    t = key(Image.open(D / 'chot.png')); up = shift(t) + [Image.new('L', t.size, 0)]; none = Image.new('RGBA', t.size)
    def part(n, top):  # thân tầng, bớt phần của tầng trên, thêm phần của mình nằm dưới mép cắt
        end = CUT[n - 2] if n > 1 else BASE; o = none.copy(); o.paste(t.crop((0, top, t.width, end)), (0, top)); o.paste(none, (0, 0), up[n - 1])
        if n > 1: o.paste(t, (0, 0), up[n - 2])
        return o.crop((X0, top, X1, end + LAP if n > 1 else end))
    for n, top in enumerate(CUT, 1): small(part(n, top), K).save(OUT / f'floor_{n}.png')
    small(t.crop((X0, BASE, X1, END)), K).save(OUT / 'base.png'); sky().save(OUT / 'sky.png')
