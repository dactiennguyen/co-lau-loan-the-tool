"""Hắc Viêm Ma: khung trận 3, 6, 7, 8 còn chấm đinh mờ trên viền mũ vàng, và vệt kiếm khung 7 ngả hồng ở mũi do nền magenta lẫn vào
khi tách. Lấp chấm bằng màu vàng quanh nó, đổi hồng sang xanh nhạt. Chạy lại sau mỗi lần `mob_job.py build m31 hac_viem_ma`."""
import colorsys
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_sheets as M                                 # noqa: E402

OUT = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / 'out'
SHEET = OUT / '102340.png'
R = 4                                                   # bán kính vòng so quanh một chấm
PAIRS = ((4, 0), (0, 4), (3, 3), (3, -3))

im = Image.open(SHEET).convert('RGBA')
src = im.copy().load()
px = im.load()
studs = pink = 0


def hsv(p):
    h, s, v = colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)
    return h * 360, s, v


def gold(p):
    h, s, v = hsv(p)
    return p[3] > 200 and 30 <= h <= 56 and s > 0.35 and v > 0.55


for f in (3, 6, 7, 8):
    x0, y0, w, h = M.parse(OUT / '102349.fx.bytes')['frames'][f]
    for y in range(y0 + R, y0 + h - R):
        for x in range(x0 + R, x0 + w - R):
            p = src[x, y]
            hh, s, v = hsv(p)
            if f == 7 and p[3] and 262 <= hh <= 345 and s > 0.04 and v > 0.75:
                k = sum(p[:3]) / 765
                px[x, y] = (round(205 * k), round(222 * k), min(255, round(262 * k)), p[3])
                pink += 1
            if y - y0 > h * 0.5 or not (p[3] > 200 and 18 <= hh <= 56 and s > 0.35):
                continue
            # chấm lõm: có hai điểm vàng đối nhau qua nó đều sáng hơn; mảng chuyển màu (sừng) thì luôn có một bên tối hơn
            pairs = [(src[x + a, y + b], src[x - a, y - b]) for a, b in PAIRS]
            pairs = [q for q in pairs if gold(q[0]) and gold(q[1]) and min(sum(q[0]), sum(q[1])) - sum(p) > 20]
            if pairs:
                q = min(pairs, key=lambda q: abs(sum(q[0]) - sum(q[1])))
                px[x, y] = (*((u + v) // 2 for u, v in zip(q[0][:3], q[1][:3])), p[3])
                studs += 1
im.save(SHEET)
print(SHEET.name, 'lấp', studs, 'điểm chấm đinh, đổi', pink, 'điểm hồng')
