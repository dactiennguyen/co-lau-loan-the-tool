#!/usr/bin/env python3.13
"""Bùa bảo vệ của bản làm lại: cùng hình với bùa 35–38, đổi tím của cao cấp (i37) sang màu khác. Giấy, viền nâu và thẻ giữ nguyên.

    python3.13 design/icon-art/charm_colour.py do OUT.png     # thần cấp (816)
    python3.13 design/icon-art/charm_colour.py cam OUT.png    # thánh cấp (829)
"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'games/Assets/GameAssets/items/i37.png'
PURPLE, SOFT = 290 / 360, 35 / 360     # sắc tím của cuộn và khiên; quá SOFT thì giảm dần tới hết ở 2 × SOFT
# màu: (sắc, nhân độ rực, nhân độ sáng)
COLOURS = {'do': (2, 1.18, 1.08), 'cam': (22, 1.3, 1.22)}


def main(colour, out):
    hue, rich, light = COLOURS[colour]
    im = Image.open(SRC).convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            k = max(0, min(1, 2 - abs(h - PURPLE) / SOFT)) * min(1, s / .25)
            if k <= 0:
                continue
            n = colorsys.hsv_to_rgb(hue / 360, min(1, s * rich), min(1, v * light))
            px[x, y] = tuple(round(255 * (c * (1 - k) + d * k)) for c, d in zip((r / 255, g / 255, b / 255), n)) + (a,)
    im.save(out)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
