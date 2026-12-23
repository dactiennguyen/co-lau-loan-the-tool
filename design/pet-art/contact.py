"""Tấm so cỡ: nhân vật + thú khuôn + thú mới cùng tỉ lệ (tấm ×2), cùng một mặt đất. docs/remake/pet-art.md.

/usr/bin/python3 contact.py [<thư mục bản trước> <nhãn>]   -> ai/contact_pets.png (+ _1x)
Có thư mục bản trước (chứa <khoá>/out/pet_<mã>.*): mỗi con xếp khuôn, bản trước, bản mới.
Thú bay vẽ ở chân chủ − 20 đơn vị (docs/remake/wing-pet-art.md); khi ngủ đậu xuống đất. Chỉ đọc games/.
"""
import json
import struct
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import pet_art as PA
from pets import SPECS

ROOT = Path('/Volumes/D/TEST/co-lau-loan-the')
CH = ROOT / 'games/Assets/GameAssets/characters'
HERE = Path(__file__).resolve().parent
GREY = (205, 205, 205, 255)
FLY_UP = 20     # đơn vị ×1
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 14)


def parse_meta(path):
    b = Path(path).read_bytes()
    o = 0

    def r(fmt):
        nonlocal o
        v = struct.unpack_from('>' + fmt, b, o)
        o += struct.calcsize('>' + fmt)
        return v
    _ver, _sid, _w, _h, _kind, n = r('BIHHBH')
    frames = [r('HHHH') for _ in range(n)]
    (na,) = r('B')
    acts = []
    for _ in range(na):
        _order, _cw, _ch, k = r('BHHB')
        acts.append([r('Hhh') for _ in range(k)])
    return dict(frames=frames, acts=acts)


def hero(sheets=(99000, 78000, 60000, 50000, 89900)):
    M = 60
    c = Image.new('RGBA', (168 + 2 * M, 162 + 2 * M), (0, 0, 0, 0))
    for s in sheets:
        im = Image.open(CH / f'{s}.png').convert('RGBA')
        meta = parse_meta(CH / f'{s + 99}.meta.bytes')
        fi, dx, dy = meta['acts'][0][0]
        x, y, w, h = meta['frames'][fi]
        if w and h:
            c.alpha_composite(im.crop((x, y, x + w, y + h)), (M + dx, M + dy))
    return c.crop(c.getbbox())


def pet(n, key=None, root=None):
    if key:
        base = (root or HERE / 'ai') / key / 'out'
        d = json.loads((base / f'pet_{n}.pet.bytes').read_text())
        im = Image.open(base / f'pet_{n}.png').convert('RGBA')
        return d, im, im.width / d['size'][0]
    return PA.load(n)


def frame(d, im, k, i):
    f = d['frames'][i]
    fr = im.crop((round(f['x'] * k), round(f['y'] * k), round((f['x'] + f['w']) * k), round((f['y'] + f['h']) * k)))
    return fr, round(f['ax'] * k), round(f['ay'] * k)


def main(prev=None, prev_label=''):
    G = 210
    items = []
    for key, s in SPECS.items():
        rows = [(s['base'], None, None, f"{s['base']} (khuôn)")]
        if prev:
            rows.append((s['id'], key, Path(prev), f"{s['id']} {prev_label}"))
        rows.append((s['id'], key, None, f"{s['id']} {s['name']}" + (' (mới)' if prev else '')))
        for n, kk, root, label in rows:
            d, im, k = pet(n, kk, root)
            up = FLY_UP * k if d['type'] == 'fly' else 0
            items.append((label, [(frame(d, im, k, d['states']['stand0']['frames'][0]), up),
                                  (frame(d, im, k, d['states']['move']['frames'][1]), up),
                                  (frame(d, im, k, d['states'][('sleep' if 'sleep' in d['states'] else 'rest0')]['frames'][0]), 0)]))
    h = hero()
    W = 40 + h.width + sum(sum(f[0][0].width + 24 for f in fs) + 40 for _, fs in items)
    c = Image.new('RGBA', (W, G + 60), GREY)
    dr = ImageDraw.Draw(c)
    dr.line((0, G, W, G), fill=(120, 120, 120, 255))
    c.alpha_composite(h, (20, G - h.height))
    dr.text((20, G + 8), 'nhân vật', fill=(0, 0, 0, 255), font=FONT)
    x = 40 + h.width
    for label, fs in items:
        x0 = x
        for (fr, ax, ay), up in fs:
            c.alpha_composite(fr, (x, G - round(up) - ay))
            x += fr.width + 24
        dr.text((x0, G + 8), label, fill=(0, 0, 0, 255), font=FONT)
        dr.text((x0, G + 24), 'đứng · bay/đi · ngủ', fill=(60, 60, 60, 255), font=FONT)
        x += 40
    dr.text((8, 8), 'Cùng tỉ lệ tấm ×2, đường xám = mặt đất; thú bay ở chân − 20 đơn vị, ngủ thì đậu đất', fill=(0, 0, 0, 255), font=FONT)
    out = HERE / 'ai' / 'contact_pets.png'
    c.save(out)
    # cỡ trong game: tấm ×2 vẽ ở 0,5 (1 điểm tấm = nửa điểm màn), rồi phóng ×2 không nội suy để nhìn rõ từng điểm
    g = c.resize((c.width // 2, c.height // 2), Image.LANCZOS).resize((c.width // 2 * 2, c.height // 2 * 2), Image.NEAREST)
    g.save(HERE / 'ai' / 'contact_pets_1x.png')
    print('đã ghi', out, c.size, '+ contact_pets_1x.png')


if __name__ == '__main__':
    import sys
    main(*sys.argv[1:3])
