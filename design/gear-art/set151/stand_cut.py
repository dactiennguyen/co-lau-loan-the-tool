"""Cắt bản Codex của dáng đứng, đặt lại đúng chỗ khung 0, ghép vũ khí thật lên, dựng bảng so và đo màu.

  /usr/bin/python3 set151/stand_cut.py <lần> <bộ> [<bộ> ...]
  -> <stand>/<lần>_<nam|nu>.png (cỡ lớn, nền trong), <stand>/<lần>_<nam|nu>_f.png (khung game 288 × 282),
     ai/<thư mục bộ đầu>/stand/board_<lần>.png (mỗi bộ một hàng: 101 khuôn | mới cỡ lớn | cỡ game ×2 cầm vũ khí)
  /usr/bin/python3 set151/stand_cut.py tier <bộ>=<lần> [...]   -> ai/tier151_stand.png: các bộ đứng cạnh nhau ở cỡ game
     ×1 và ×3, hàng trên là 4 bộ 101; in hue chính của từng bộ.
"""
import colorsys
import json
import sys

from PIL import Image, ImageDraw, ImageFont

import common as K
import stand_grid as G
from common import C, GA, S

BG = (86, 92, 110, 255)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Unicode.ttf', 20)
T101 = {'Tiên': (94000, 74000, 98000, 78000, 89100), 'Ma': (94100, 74100, 98100, 78100, 89000),
        'Tử Thần': (94200, 74200, 98200, 78200, 89200), 'Thần Long': (94300, 74300, 98300, 78300, 89300)}


def cut(k, run):
    """-> {giới: (ảnh lớn đã bỏ nền, ảnh khung game 288 × 282)} hoặc None khi chưa có bản Codex."""
    d = S.stand_dir(k)
    f = d / f'codex_{run}.png'
    if not f.exists():
        return None
    cx = Image.open(f).convert('RGBA')
    s = cx.width / G.SIZE[0]
    lay = json.loads((d / 'grid_lay.json').read_text())
    out = {}
    for g in ('nam', 'nu'):
        L = lay[g]
        x0, x1 = G.CELL[g]
        box = (round(x0 * s), 0, round(x1 * s), cx.height)
        big = GA.big_parts(K.key(k, cx.crop(box)))
        bb = big.getbbox()
        big.crop(bb).save(d / f'{run}_{g}.png')
        z = 1 / (G.Z * s)                    # về khung game: điểm (L.x, L.y) của lưới là góc bbox khuôn
        small = big.resize((round(big.width * z), round(big.height * z)), Image.LANCZOS)
        fr = Image.new('RGBA', (168 + 2 * C.M, 162 + 2 * C.M))
        ox = L['bbox'][0] + round((x0 - L['x']) / G.Z)
        oy = L['bbox'][1] + round((0 - L['y']) / G.Z)
        lay2 = Image.new('RGBA', fr.size)
        lay2.paste(small, (ox, oy))
        fr.alpha_composite(lay2)
        fr.save(d / f'{run}_{g}_f.png')
        out[g] = (big.crop(bb), fr)
    return out


def fit(im, h):
    z = h / im.height
    return im.resize((max(1, round(im.width * z)), h), Image.LANCZOS)


def armed(fr, weapon):
    fr = fr.copy()
    fr.alpha_composite(C.compose([weapon], 0, 0))
    return fr.crop(fr.getbbox())


def board(run, keys):
    rows = []
    for k in keys:
        r = cut(k, run)
        if r is None:
            print('chưa có', S.stand_dir(k) / f'codex_{run}.png')
            continue
        cells = []
        for g in ('nam', 'nu'):
            b = G.base(k, g)
            cells.append(fit(b.crop(b.getbbox()), 420))
        for g in ('nam', 'nu'):
            cells.append(fit(r[g][0], 560))
        for g in ('nam', 'nu'):
            a = armed(r[g][1], S.SET151[k]['weapon'])
            cells.append(a.resize((a.width * 2, a.height * 2), Image.LANCZOS))
        w = sum(c.width for c in cells) + 30 * (len(cells) + 1)
        row = Image.new('RGBA', (w, 620), BG)
        x = 30
        for c in cells:
            row.alpha_composite(c, (x, 600 - c.height))
            x += c.width + 30
        ImageDraw.Draw(row).text((12, 8), f"{S.SET151[k]['name']} (lần {run}): 101 khuôn | mới cỡ lớn | cỡ game ×2 cầm vũ khí",
                                 font=FONT, fill=(255, 255, 255, 255))
        rows.append(row)
    if not rows:
        return
    B = Image.new('RGBA', (max(r.width for r in rows), sum(r.height for r in rows)), BG)
    y = 0
    for r in rows:
        B.alpha_composite(r, (0, y))
        y += r.height
    out = S.root151(keys[0]) / 'stand' / f'board_{run}.png'
    B.save(out)
    print(out, B.size)


def hue(imgs):
    """Màu chính: đỉnh biểu đồ hue (ô 10°) của điểm ảnh S ≥ 0,5, V ≥ 0,25, bỏ dải 20–60° (vàng kim, đồng, da).
    -> (độ ở giữa ô đỉnh, % điểm ảnh của ô đỉnh, % điểm ảnh lam / xanh băng 180–250°)."""
    H = [0] * 36
    tot = blue = 0
    for im in imgs:
        for r, g, b, a in im.getdata():
            if a < 200:
                continue
            tot += 1
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.5 or v < 0.25:
                continue
            d = h * 360
            if 180 <= d <= 250:
                blue += 1
            H[int(d // 10) % 36] += 1
    i = max((i for i in range(36) if not 2 <= i <= 5), key=lambda i: H[i])
    return i * 10 + 5, round(100 * H[i] / max(1, tot)), round(100 * blue / max(1, tot))


def tier(pairs):
    """Bảng cả bậc: hàng 1 = 4 bộ 101 (×2), hàng 2 = các bộ 151 cỡ game ×1, hàng 3 = ×3. Mỗi bộ nam + nữ cầm vũ khí."""
    def pair_img(frames, z):
        ims = [f.resize((f.width * z, f.height * z), Image.LANCZOS) if z > 1 else f for f in frames]
        w, h = sum(i.width for i in ims) + 10, max(i.height for i in ims)
        P = Image.new('RGBA', (w, h))
        x = 0
        for i in ims:
            P.alpha_composite(i, (x, h - i.height))
            x += i.width + 10
        return P

    old = []
    for name, (hm, am, hf, af, wp) in T101.items():
        fr = [C.compose([99000, 60300, hm, am, wp], 0, 0), C.compose([99000, 60100, hf, af, wp], 0, 0)]
        old.append((name + ' (101)', pair_img([f.crop(f.getbbox()) for f in fr], 2)))
    new1, new3 = [], []
    for k, run in pairs:
        d = S.stand_dir(k)
        fr = [Image.open(d / f'{run}_{g}_f.png').convert('RGBA') for g in ('nam', 'nu')]
        h, pct, blue = hue(fr)
        print(f"{S.SET151[k]['name']}: hue chính {h}° ({pct} % điểm ảnh tính), lam 180–250°: {blue} %")
        fr = [armed(f, S.SET151[k]['weapon']) for f in fr]
        label = f"{S.SET151[k]['name']} · hue {h}°"
        new1.append((label, pair_img(fr, 1)))
        new3.append((label, pair_img(fr, 3)))
    rows = [old, new1, new3]
    gap = 50
    W = max(sum(i.width for _, i in r) + gap * (len(r) + 1) for r in rows)
    H = sum(max(i.height for _, i in r) + 60 for r in rows)
    B = Image.new('RGBA', (W, H), BG)
    dr = ImageDraw.Draw(B)
    y = 0
    for r in rows:
        rh = max(i.height for _, i in r)
        x = gap
        for label, im in r:
            dr.text((x, y + 6), label, font=FONT, fill=(255, 255, 255, 255))
            B.alpha_composite(im, (x, y + 40 + rh - im.height))
            x += im.width + gap
        y += rh + 60
    out = S.AI / 'tier151_stand.png'
    B.save(out)
    print(out, B.size)


if __name__ == '__main__':
    if sys.argv[1] == 'tier':
        tier([a.split('=') for a in sys.argv[2:]])
    else:
        board(sys.argv[1], sys.argv[2:])
