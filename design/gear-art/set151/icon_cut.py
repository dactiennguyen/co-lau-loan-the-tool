"""Cắt 8 icon từ lưới Codex, đặt lên khung nền gốc theo loại.

  /usr/bin/python3 set151/icon_cut.py <bộ> <lần> [<món>=<lần khác> ...]      (bộ = khoá sets.SET151)
  -> <thư mục icon của bộ>/out/<món>.png (96 × 96) + <thư mục icon>/board.png (101 | mới, ×3 và ×1)

16/12: 8 icon Long Khải trong game do ../icons151_soft.py dựng (hết răng cưa viền).

Món mới thu về cỡ hình món của icon 101 làm khuôn (cạnh dài nhất, tối đa 84 px), tâm đặt đúng tâm món cũ.
"""
import json
import sys

from PIL import Image, ImageDraw

import common as K
from common import GA, S
from icon_grid import SLOTS  # noqa: E402

MAXD = 84


def clean_frame(group):
    """Khung nền trống của gear_art còn vài đốm ở viền (chỗ nhiều icon gốc có món đè lên viền). Đoạn viền thẳng (cách góc
    ≥ 14 px, dày 8 px) có màu chỉ đổi theo khoảng cách tới mép: lấy trung vị dọc theo mép trong ±5 điểm để xoá đốm."""
    src = GA.frame(group)
    out = src.copy()
    sp, op = src.load(), out.load()
    med = lambda ps: tuple(sorted(p[i] for p in ps)[len(ps) // 2] for i in range(4))
    for a in range(14, 82):
        for b in list(range(8)) + list(range(88, 96)):
            op[a, b] = med([sp[a + k, b] for k in range(-5, 6)])   # mép trên / dưới
            op[b, a] = med([sp[b, a + k] for k in range(-5, 6)])   # mép trái / phải
    return out


def cut(v, run, slot, group):
    d = S.icon_dir(v)
    base = dict(zip(S.SLOTS151, S.SET151[v]['icon_base']))
    out = Image.open(d / f'codex_{run}.png').convert('RGBA')
    x0, y0, c = json.loads((d / 'grid_lay.json').read_text())[slot]
    k = out.width / 1536
    cell = out.crop((round(x0 * k), round(y0 * k), round((x0 + c) * k), round((y0 + c) * k)))
    keyed = GA.big_parts(K.key(v, cell))
    part = keyed.crop(keyed.getchannel('A').point(lambda a: 255 if a > 128 else 0).getbbox())
    _, om = GA.content(base[slot], group)
    ob = om.getbbox()
    side = min(MAXD, max(ob[2] - ob[0], ob[3] - ob[1], 72))
    s = side / max(part.size)
    w, h = max(1, round(part.width * s)), max(1, round(part.height * s))
    small = GA.W.clean_edge(part.convert('RGBa').resize((w, h), Image.LANCZOS).convert('RGBA'), blur=0.5, lo=40, hi=220)
    ic = clean_frame(group)
    mx, my = (ob[0] + ob[2]) / 2, (ob[1] + ob[3]) / 2
    px = min(max(round(mx - w / 2), 5), 91 - w)
    py = min(max(round(my - h / 2), 5), 91 - h)
    ic.alpha_composite(small, (px, py))
    return ic


def main(v, run, over):
    od = S.icon_dir(v) / 'out'
    base = dict(zip(S.SLOTS151, S.SET151[v]['icon_base']))
    od.mkdir(exist_ok=True)
    B = Image.new('RGBA', (8 * 300, 2 * 300 + 120), (70, 74, 88, 255))
    dr = ImageDraw.Draw(B)
    for i, (slot, group) in enumerate(SLOTS):
        ic = cut(v, over.get(slot, run), slot, group)
        ic.save(od / f'{slot}.png')
        old = Image.open(GA.ITEMS / f'i{base[slot]}.png').convert('RGBA')
        for r, t in enumerate((old, ic)):
            B.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300 + 6, r * 300 + 6))
            B.alpha_composite(t, (i * 300 + 6 + r * 110, 610))
        dr.text((i * 300 + 8, 8), f'{slot} (101: i{base[slot]})', fill=(255, 255, 0, 255))
    B.save(S.icon_dir(v) / 'board.png')
    print(S.icon_dir(v) / 'board.png')


if __name__ == '__main__':
    a = sys.argv[1:]
    main(a[0], a[1], dict(x.split('=') for x in a[2:]))
