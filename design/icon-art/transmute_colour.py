#!/usr/bin/env python3.13
"""Chuyển hoá trang bị siêu cấp (830): cùng hình với cao cấp 618 (i244), thân vàng thành đỏ, ngọc, mũi tên và tua tím thành vàng.
Thẻ, viền đen và hai ngôi sao giữ nguyên.

    python3.13 design/icon-art/transmute_colour.py OUT.png
"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

SRC = Path(__file__).resolve().parents[2] / 'games/Assets/GameAssets/items/i244.png'
DARK = 95           # kênh màu sáng nhất dưới mức này là viền đen: chặn vùng thẻ
RED, GOLD, AMBER = 358 / 360, 46 / 360, 28 / 360
CENTRE, REACH, TASSEL = (48, 40.5), 21, 66     # ngọc và mũi tên nằm trong vòng REACH quanh CENTRE; từ hàng TASSEL là tua


def card(px, size):
    """Các điểm của thẻ: loang từ góc trong của thẻ, dừng ở viền đen của món."""
    w, h = size
    seen, todo = set(), [(12, 12)]
    while todo:
        x, y = todo.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h) or max(px[x, y][:3]) < DARK:
            continue
        seen.add((x, y))
        todo += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return seen


def main(out):
    im = Image.open(SRC).convert('RGBA')
    px = im.load()
    skip = card(px, im.size)
    for y in range(8, im.height - 8):
        for x in range(8, im.width - 8):
            if (x, y) in skip:
                continue
            r, g, b, a = px[x, y]
            _, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v == 0:
                continue
            # 0 là thân vàng, 1 là phần tím; điểm chuyển giữa hai màu ngả xám nên lấy độ rực tối thiểu theo phần pha.
            inner = y >= TASSEL or (x - CENTRE[0]) ** 2 + (y - CENTRE[1]) ** 2 <= REACH ** 2
            k = max(0, min(1, ((b - g) / max(r, g, b) + .3) / .45)) if inner else 0
            mid = 4 * k * (1 - k)
            s = max(s, .62 * mid)
            red = colorsys.hsv_to_rgb(RED, min(1, s * 1.08), v * .86)
            warm = max(0, min(1, (v - .35) / .4))     # vàng tối mà giữ sắc 46 thì ngả xanh rêu
            gold = colorsys.hsv_to_rgb(AMBER + (GOLD - AMBER) * warm, min(1, s * 1.15), min(1, v * 1.25))
            px[x, y] = tuple(round(255 * (p * (1 - k) + q * k)) for p, q in zip(red, gold)) + (a,)
    im.save(out)


if __name__ == '__main__':
    main(sys.argv[1])
