"""M17 bản 2: lớp nền gần 10060 (núi sương, rừng thông, đào) vẽ cho bản 1 có xanh bạc hà/ngọc và hồng gắt, lệch tông đất
nâu đỏ + cỏ tranh khô. Một đường cong màu theo hue (không nhìn hàng xóm, mảng phẳng vẫn phẳng, mép hue chuyển mềm 12°):
xanh lá -> ô liu trầm, xanh ngọc -> xám xanh sương, hồng giảm bão hòa. Ghi đè 10060.png, bản trước giữ ở 10060_v1.png.
python3 scripts/bgtone2.py   (chạy trong design/map-art/ai/m17)"""
import colorsys
import os

from PIL import Image

# (hue đầu, hue cuối, dời hue (độ), nhân S, nhân V)
RULES = [(80, 165, -28, 0.62, 0.97), (165, 205, 22, 0.55, 1.0), (300, 360, 0, 0.72, 0.98)]
SOFT = 12


def weight(deg, lo, hi):
    if deg < lo - SOFT or deg > hi + SOFT:
        return 0.0
    return max(0.0, min(1.0, (deg - (lo - SOFT)) / SOFT, ((hi + SOFT) - deg) / SOFT))


def main():
    if not os.path.exists('10060_v1.png'):
        os.rename('10060.png', '10060_v1.png')
    im = Image.open('10060_v1.png').convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            deg = h * 360
            for lo, hi, dh, ks, kv in RULES:
                w = weight(deg, lo, hi)
                if w:
                    deg2 = deg + dh * w
                    h, s, v = (deg2 % 360) / 360, s * (1 + (ks - 1) * w), v * (1 + (kv - 1) * w)
                    break
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1, s), min(1, v))
            px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    im.save('10060.png')
    print('10060.png', im.size)


if __name__ == '__main__':
    main()
