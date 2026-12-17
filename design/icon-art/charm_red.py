#!/usr/bin/env python3.13
"""Bùa bảo vệ thần cấp (816): cùng hình với bùa 35–38, đổi tím của cao cấp (i37) sang đỏ. Giấy, viền nâu và thẻ giữ nguyên.

    python3.13 design/icon-art/charm_red.py OUT.png
"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'games/Assets/GameAssets/items/i37.png'
PURPLE, SOFT = 290 / 360, 35 / 360     # sắc tím của cuộn và khiên; quá SOFT thì giảm dần tới hết ở 2 × SOFT
RED = 2 / 360


def main(out):
    im = Image.open(SRC).convert('RGBA')
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            k = max(0, min(1, 2 - abs(h - PURPLE) / SOFT)) * min(1, s / .25)
            if k <= 0:
                continue
            n = colorsys.hsv_to_rgb(RED, min(1, s * 1.18), min(1, v * 1.08))
            px[x, y] = tuple(round(255 * (c * (1 - k) + d * k)) for c, d in zip((r / 255, g / 255, b / 255), n)) + (a,)
    im.save(out)


if __name__ == '__main__':
    main(sys.argv[1])
