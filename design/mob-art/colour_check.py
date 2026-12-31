"""So màu dáng đứng của quái mới với 20 quái cấp thấp của game gốc (kiểu cách điệu chủ game chọn 31/12).

    colour_check.py [tấm trận ...]      số đo từng con, `!` = ngoài khoảng gốc; kèm sáng / giữa / tối của mảng chính
    colour_check.py                     chỉ in khoảng của quái gốc
"""
import colorsys
import statistics as st
import sys

from PIL import Image, ImageFilter

import mob_sheets as M

ORIG = (100000, 100010, 100020, 100030, 100070, 100040, 100050, 100060, 101050, 100660,
        100080, 100090, 100100, 100110, 100480, 100120, 100140, 100440, 100560, 100490)
GREY = 'trắng/xám'
# cột -> (tên in ra, chỉ báo khi thấp hơn / cao hơn khoảng gốc)
COLS = {
    'flat': ('phẳng', 'hi'),          # tỉ lệ điểm trong mảng không đổi sáng so với điểm cách 2 px
    'accent': ('rực nhất', 'lo'),     # S p90 của thân
    'range': ('sáng-tối', 'lo'),      # V p90 − p10 trong mảng màu chính
    'deepen': ('tối rực thêm', 'lo'),  # S vùng tối − S vùng sáng của mảng chính
    'mass': ('mảng đậm', 'lo'),       # phần thân (không tính nét) có V < 0,72 × độ sáng của chính màu đó
    'deep': ('rất đậm', 'lo'),        # như trên, V < 0,5 ×
}


def quantile(values, f):
    values = sorted(values)
    return values[int(f * (len(values) - 1))] if values else 0.0


def measure(sheet):
    im, fx = M.load(sheet)
    pose = M.pose(im, fx, 0, 0)
    pose = pose.crop(pose.getbbox())
    px = pose.load()
    fill = {}
    for y in range(int(pose.height * 0.88)):                     # bỏ bóng dưới chân
        for x in range(pose.width):
            r, g, b, a = px[x, y]
            hsv = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if a >= 250 and hsv[2] > 0.42:                       # bỏ nét
                fill[(x, y)] = hsv
    mass, deep = dark_mass(pose)
    families = {}
    for h, s, v in fill.values():
        families.setdefault(GREY if s < 0.16 else int((h * 360 + 15) % 360 // 30), []).append((h, s, v))
    coloured = max((f for k, f in families.items() if k != GREY), key=len)
    vs = [v for _, _, v in coloured]
    v10, v20, v40, v60, v80, v90 = (quantile(vs, f) for f in (0.1, 0.2, 0.4, 0.6, 0.8, 0.9))
    light = [t for t in coloured if t[2] >= v80]
    dark = [t for t in coloured if t[2] <= v20]
    mid = [t for t in coloured if v40 <= t[2] <= v60]
    flat = total = 0
    for (x, y), (_, _, v) in fill.items():
        near = [fill.get(p) for p in ((x + 2, y), (x - 2, y), (x, y + 2), (x, y - 2))]
        if None in near:
            continue
        step = max(abs(n[2] - v) for n in near)
        if step < 0.12:                                          # không phải mép mảng
            total += 1
            flat += step < 0.012
    return {'flat': flat / max(1, total), 'accent': quantile([s for _, s, _ in fill.values()], 0.9),
            'range': v90 - v10, 'mass': mass, 'deep': deep,
            'deepen': st.mean(t[1] for t in dark) - st.mean(t[1] for t in light),
            'ramp': ' '.join(_hex(part) for part in (light, mid, dark))}


def dark_mass(pose):
    """(phần đậm, phần rất đậm) của thân. Nét là điểm tối biến mất khi "đóng" 5×5 (mảng tối dày thì còn); mỗi họ sắc 60° so với
    chỗ sáng (p90) của chính nó, nên một con áo chàm không bị tính là đậm chỉ vì màu áo."""
    pose = pose.crop((0, 0, pose.width, int(pose.height * 0.88)))
    px = pose.load()
    value = Image.new('L', pose.size)
    value.putdata([max(p[:3]) if p[3] >= 250 else 255 for p in pose.getdata()])
    closed = value.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)).load()
    value = value.load()
    families, total = {}, 0
    for y in range(pose.height):
        for x in range(pose.width):
            if px[x, y][3] < 250 or closed[x, y] > value[x, y] + 30:
                continue
            h, s, v = colorsys.rgb_to_hsv(*(c / 255 for c in px[x, y][:3]))
            total += 1
            families.setdefault(GREY if s < 0.16 else int((h * 360 + 30) % 360 // 60), []).append(v)
    mass = deep = 0
    for vs in families.values():
        if len(vs) >= total * 0.03:
            top = quantile(vs, 0.9)
            mass += sum(v < 0.72 * top for v in vs)
            deep += sum(v < 0.5 * top for v in vs)
    return mass / total, deep / total


def _hex(part):
    rgb = [colorsys.hsv_to_rgb(*t) for t in part]
    return '#' + ''.join(f'{round(255 * st.median(c[i] for c in rgb)):02X}' for i in range(3))


def main(sheets):
    orig = [measure(n) for n in ORIG]
    band = {c: (quantile([o[c] for o in orig], 0.25), quantile([o[c] for o in orig], 0.75)) for c in COLS}
    print('tấm     ' + '  '.join(f'{name:>13}' for name, _ in COLS.values()) + '   sáng / giữa / tối')
    print('gốc     ' + '  '.join(f'{lo:6.2f}–{hi:.2f}'.rjust(13) for lo, hi in band.values()))
    for n in sheets or ():
        m = measure(n)
        cells = []
        for c, (_, side) in COLS.items():
            bad = m[c] > band[c][1] if side == 'hi' else m[c] < band[c][0]
            cells.append(f'{m[c]:.2f}{"!" if bad else " "}'.rjust(13))
        print(f'{n}  ' + '  '.join(cells) + '   ' + m['ramp'])


if __name__ == '__main__':
    main([int(a) for a in sys.argv[1:]])
