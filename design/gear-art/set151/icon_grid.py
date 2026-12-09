"""Lưới Codex cho 8 icon của một bộ 151 (nón, áo, giày nam / nữ, nhẫn, dây chuyền).

  /usr/bin/python3 set151/icon_grid.py <bộ>      (bộ = khoá sets.SET151)
  -> <thư mục icon của bộ>/{grid_in.png, grid_lay.json, grid_prompt.txt}

Lưới 1536 × 1024 nền magenta: cột trái 512 = dáng đứng đã duyệt (nam trên, nữ dưới; lần `stand_pick`, mặc định 1) làm
mẫu thiết kế + màu; bên phải 3 × 3 ô 341: hình món của icon 101 `icon_base` (bỏ khung nền) phóng ×3 làm khuôn bố cục,
ô 9 trống. Mô tả 8 món viết tay sau khi duyệt dáng đứng: <thư mục icon>/items.json {món: câu tiếng Anh}.
"""
import json
import sys

from PIL import Image

import common as K
from common import GA, S

CELL = 1024 / 3
Z = 3
SLOTS = (('non_nam', 'nam'), ('non_nu', 'nu'), ('ao_nam', 'nam'), ('ao_nu', 'nu'), ('giay_nam', 'nam'), ('giay_nu', 'nu'),
         ('nhan', 'nhan'), ('day_chuyen', 'day'))
KIND = dict(
    non_nam="men's headpiece", non_nu="women's headpiece", ao_nam="men's armour", ao_nu="women's armour",
    giay_nam="men's boots", giay_nu="women's boots", nhan='ring', day_chuyen='necklace')


def fit(im, box):
    k = min(box[0] / im.width, box[1] / im.height)
    return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)


def main(v):
    s = S.SET151[v]
    d = S.icon_dir(v)
    d.mkdir(parents=True, exist_ok=True)
    base = dict(zip(S.SLOTS151, s['icon_base']))
    items_of = json.loads((d / 'items.json').read_text())
    g = Image.new('RGBA', (1536, 1024), K.MAG)
    for r, gd in enumerate(('nam', 'nu')):
        f = fit(Image.open(S.stand_dir(v) / f"{s.get('stand_pick', 1)}_{gd}.png").convert('RGBA'), (470, 480))
        g.alpha_composite(f, ((512 - f.width) // 2, r * 512 + (512 - f.height) // 2))
    lay = {}
    for i, (slot, group) in enumerate(SLOTS):
        ic, m = GA.content(base[slot], group)
        c = Image.new('RGBA', (96, 96), K.MAG)
        c.paste(ic, (0, 0), m)
        c = c.resize((96 * Z, 96 * Z), Image.LANCZOS)
        x0, y0 = 512 + round((i % 3) * CELL), round((i // 3) * CELL)
        g.paste(c, (x0 + round((CELL - 96 * Z) / 2), y0 + round((CELL - 96 * Z) / 2)))
        lay[slot] = [x0, y0, round(CELL)]
    g.save(d / 'grid_in.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    items = '\n'.join(f'{i + 1}. {KIND[slot]}: {items_of[slot]}' for i, (slot, _) in enumerate(SLOTS))
    style = (K.GEAR.parents[1] / '.claude' / 'skills' / 'art-style' / 'style_prompt.txt').read_text().strip()
    pr = (K.HERE / 'prompts' / 'icon.txt').read_text().replace('{name}', f"{s['name']} ({s['en']})") \
        .replace('{items}', items).replace('{style}', style)
    (d / 'grid_prompt.txt').write_text(pr)
    print(d / 'grid_in.png')


if __name__ == '__main__':
    main(sys.argv[1])
