"""Bảng so tấm cũ và tấm làm nét lại (cùng .pet.bytes), từng khung ×3, kèm Slime 9302 khung 0, và số đo từng khung:
npc-art/lines.py (nét, đoạn, đoạn ngắn / 1000 điểm thân, biên), nhiễu (|L − trung vị 3×3| trong thân), viền ngoài (ink_stats).

  /usr/bin/python3 clean_board.py <png cũ> <png mới> <pet.bytes> <ảnh ra>"""
import colorsys
import json
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parents[0] / 'npc-art'))
import lines as Lm  # noqa: E402
import pet_art as A  # noqa: E402

FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 16)
Z = 3


def noise(img):
    img = img.crop(img.getbbox())
    a = img.getchannel('A').point(lambda v: 255 if v >= 250 else 0).filter(ImageFilter.MinFilter(7)).load()
    L = img.convert('L')
    m, l = L.filter(ImageFilter.MedianFilter(3)).load(), L.load()
    v = [abs(l[x, y] - m[x, y]) for y in range(img.height) for x in range(img.width) if a[x, y]]
    return sum(v) / len(v) if v else 0.0


def tone(f):
    """Màu thân như điều phối đo (06/12): điểm alpha ≥ 200, V > 0,35 -> V p25 / p50 / p75 và S trung vị."""
    vs, ss = [], []
    for r, g, b, a in f.getdata():
        if a >= 200:
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v > 0.35:
                vs.append(v)
                ss.append(s)
    vs.sort()
    q = lambda p: vs[min(len(vs) - 1, int(p * len(vs)))]
    return q(0.25), q(0.5), q(0.75), st.median(ss)


def stats(f):
    f = A.figure(f)
    r, i = Lm.line_stats(f), A.ink_stats(f)
    v25, v50, v75, s50 = tone(f)
    return dict(short=r['short'], segs=r['segs'], edge=r['edge'], noise=noise(f), v=i['v'], s=i['s'], px=i['px'],
                v25=v25, v50=v50, v75=v75, s50=s50)


def main(old_png, new_png, pet, out):
    d = json.load(open(pet))
    old, new = Image.open(old_png).convert('RGBA'), Image.open(new_png).convert('RGBA')
    k = old.width / d['size'][0]
    sd, sim, _ = A.load(9302)
    tiles = [('Slime 9302', A.frames_of_sheet(sd, sim, 0), None)]
    names = {}
    for s, v in d['states'].items():
        for j, i in enumerate(v['frames']):
            names.setdefault(i, f'{s} {j}')
    rows = []
    for i in range(len(d['frames'])):
        fo, fn = A.frames_of_sheet(d, old, i), A.frames_of_sheet(d, new, i)
        so, sn = stats(fo), stats(fn)
        rows.append((i, so, sn))
        tiles.append((f'{i} {names.get(i, "")} cũ', fo, None))
        tiles.append((f'{i} mới', fn, None))
    w = max(t[1].width for t in tiles) * Z + 10
    h = max(t[1].height for t in tiles) * Z + 30
    cols = 8
    n = len(tiles)
    img = Image.new('RGBA', (cols * w, ((n + cols - 1) // cols) * h), (200, 200, 200, 255))
    dr = ImageDraw.Draw(img)
    for j, (label, f, _) in enumerate(tiles):
        x, y = j % cols * w, j // cols * h
        img.alpha_composite(f.resize((f.width * Z, f.height * Z), Image.NEAREST), (x + 5, y + 26))
        dr.text((x + 5, y + 4), label, fill=(0, 0, 0, 255), font=FONT)
    img.save(out)
    sl = stats(A.frames_of_sheet(sd, sim, 0))
    print('khung   | ngắn cũ→mới | đoạn cũ→mới | biên % cũ→mới | nhiễu cũ→mới | viền V / S / px mới | '
          'thân V p25/p50/p75 cũ → mới | S p50 cũ → mới')
    print(f"Slime 0 | {sl['short']:.1f} | {sl['segs']:.1f} | {sl['edge'] * 100:.1f} | {sl['noise']:.2f} | "
          f"{sl['v']:.2f} / {sl['s']:.2f} / {sl['px']:.0f} | {sl['v25']:.2f}/{sl['v50']:.2f}/{sl['v75']:.2f} | "
          f"{sl['s50']:.2f}")
    for i, so, sn in rows:
        print(f"{i:5}   | {so['short']:5.1f} → {sn['short']:4.1f} | {so['segs']:5.1f} → {sn['segs']:4.1f} | "
              f"{so['edge'] * 100:4.1f} → {sn['edge'] * 100:4.1f} | {so['noise']:5.2f} → {sn['noise']:4.2f} | "
              f"{sn['v']:.2f} / {sn['s']:.2f} / {sn['px']:.0f} | "
              f"{so['v25']:.2f}/{so['v50']:.2f}/{so['v75']:.2f} → {sn['v25']:.2f}/{sn['v50']:.2f}/{sn['v75']:.2f} | "
              f"{so['s50']:.2f} → {sn['s50']:.2f}")
    dv = max(abs(r[1][k] - r[2][k]) for r in rows for k in ('v25', 'v50', 'v75', 's50'))
    print(f'lệch màu thân lớn nhất (V p25/p50/p75, S p50): {dv:.3f}')
    med = lambda key, j: st.median(r[j][key] for r in rows)
    print('trung vị cũ: ngắn %.1f đoạn %.1f biên %.1f%% nhiễu %.2f | mới: ngắn %.1f đoạn %.1f biên %.1f%% nhiễu %.2f' % (
        med('short', 1), med('segs', 1), med('edge', 1) * 100, med('noise', 1),
        med('short', 2), med('segs', 2), med('edge', 2) * 100, med('noise', 2)))
    print(out)


if __name__ == '__main__':
    main(*sys.argv[1:5])
