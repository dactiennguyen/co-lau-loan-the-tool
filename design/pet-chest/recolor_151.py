"""Icon Bảo rương đồ cấp 151 (825–828, project đặt 18/12): đổi màu mảng đỏ của Xích Long Bảo Rương i327, giữ nguyên nét,
viền vàng, sừng và thẻ của icon gốc (cùng món khác bậc, như design/ring-ln/recolor.py). i327 không bị sửa.

    /opt/homebrew/bin/python3.13 design/pet-chest/recolor_151.py            -> ai/<rương>/recolor.png + ai/board_151.png

Mỗi rương một bảng (bóng tối, giữa, sáng) cho mảng đỏ; điểm đỏ tô lại theo độ sáng của nó, mép pha với vàng thì pha theo
`red_weight`.
"""
import colorsys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
SRC = ITEMS / 'i327.png'

# rương: (mã món, bóng tối, giữa, sáng)
CHESTS = {
    'ngan_phuong': (825, (52, 62, 82), (160, 174, 194), (246, 249, 252)),   # bạc trắng
    'hoang_kim': (826, (78, 30, 6), (176, 84, 18), (238, 160, 60)),        # hổ phách sẫm (viền vàng vẫn nổi)
    'huyen_loi': (827, (14, 16, 52), (44, 62, 158), (120, 170, 245)),       # lam đêm ánh sét (khác tím Tử Kim)
    'thien_long': (828, (8, 58, 44), (38, 156, 110), (150, 235, 190)),      # ngọc bích
}


def red_weight(r, g, b):
    """0..1: điểm này thuộc mảng đỏ bao nhiêu (đỏ thẫm tới hồng cam; không lấy vàng)."""
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    deg = h * 360
    if not (deg >= 335 or deg <= 18):
        return 0.0
    if v < 0.12:
        return 0.0
    return max(0.0, min(1.0, (s - 0.30) / 0.25))


def ramp(stops, t):
    lo, mid, hi = stops
    if t < 0.5:
        a, b, u = lo, mid, t / 0.5
    else:
        a, b, u = mid, hi, (t - 0.5) / 0.5
    return tuple(round(a[i] + (b[i] - a[i]) * u) for i in range(3))


def recolor(src, stops):
    im = src.copy()
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            w = red_weight(r, g, b)
            if w <= 0 or a == 0:
                continue
            # độ sáng của mảng đỏ gốc: đỏ thẫm ~0,3, đỏ tươi ~0,8, hồng sáng ~1
            t = max(0.0, min(1.0, (max(r, g, b) / 255 - 0.25) / 0.75 + (min(r, g, b) / 255) * 0.5))
            nr, ng, nb = ramp(stops, t)
            px[x, y] = (round(r + (nr - r) * w), round(g + (ng - g) * w), round(b + (nb - b) * w), a)
    return im


def main():
    src = Image.open(SRC).convert('RGBA')
    refs = [Image.open(ITEMS / f'i{n}.png').convert('RGBA') for n in (325, 326, 327)]
    outs = []
    for key, (_, *stops) in CHESTS.items():
        im = recolor(src, stops)
        d = HERE / 'ai' / key
        d.mkdir(parents=True, exist_ok=True)
        im.save(d / 'recolor.png')
        outs.append((key, im))
    row = [(f'goc i{n}', x) for n, x in zip((325, 326, 327), refs)] + outs
    B = Image.new('RGBA', (len(row) * 300 + 20, 460), (255, 255, 255, 255))
    dr = ImageDraw.Draw(B)
    for c, (label, t) in enumerate(row):
        B.alpha_composite(t.resize((288, 288), Image.NEAREST), (c * 300, 24))
        dr.text((c * 300 + 4, 4), label, fill=(0, 0, 0, 255))
        B.alpha_composite(t, (c * 300 + 96, 340))
    out = HERE / 'ai' / 'board_151.png'
    B.save(out, dpi=(144, 144))
    print(out)


if __name__ == '__main__':
    main()
