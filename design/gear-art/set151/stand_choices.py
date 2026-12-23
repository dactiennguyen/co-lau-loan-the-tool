"""Bảng chọn phương án dáng đứng: mỗi bộ một hàng, mỗi phương án nam + nữ cầm vũ khí ở cỡ game ×2,5, kèm hue chính.

  /usr/bin/python3 set151/stand_choices.py <bộ>=<lần>,<lần> [...]   -> ai/stand151_choices.png
"""
import sys

from PIL import Image, ImageDraw

import stand_cut as SC
from common import S


def main(rows):
    cells = []
    for k, runs in rows:
        r = []
        for run in runs:
            raw = [Image.open(S.stand_dir(k) / f'{run}_{g}_f.png').convert('RGBA') for g in ('nam', 'nu')]
            h, _, _ = SC.hue(raw)
            fr = [SC.armed(f, S.SET151[k]['weapon']) for f in raw]
            fr = [f.resize((round(f.width * 2.5), round(f.height * 2.5)), Image.LANCZOS) for f in fr]
            r.append((f"{S.SET151[k]['name']} – phương án {run}  (hue {h}°)", fr))
        cells.append(r)
    cw = max(sum(f.width for f in fr) + 20 for row in cells for _, fr in row)
    ch = max(max(f.height for f in fr) for row in cells for _, fr in row) + 50
    ncol = max(len(r) for r in cells)
    B = Image.new('RGBA', (ncol * (cw + 20) + 20, len(cells) * ch), SC.BG)
    d = ImageDraw.Draw(B)
    for y, row in enumerate(cells):
        for x, (label, fr) in enumerate(row):
            ox, oy = 20 + x * (cw + 20), y * ch
            d.text((ox, oy + 8), label, font=SC.FONT, fill=(255, 255, 255, 255))
            px = ox
            for f in fr:
                B.alpha_composite(f, (px, oy + ch - f.height - 5))
                px += f.width + 20
    out = S.AI / 'stand151_choices.png'
    B.save(out)
    print(out, B.size)


if __name__ == '__main__':
    main([(a.split('=')[0], a.split('=')[1].split(',')) for a in sys.argv[1:]])
