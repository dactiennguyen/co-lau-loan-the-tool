"""Nhẫn Luyện Ngục theo tầng: đổi màu dải nhẫn của icon gốc i157 (tầng 1), không thêm số
(chủ game chọn: chỉ màu).

Giữ nguyên nét vẽ gốc (đầu lâu, nền thẻ, viền); chỉ điểm ảnh của dải nhẫn (hồng tím, bão hoà cao) được tô lại theo
bảng màu của tầng. i157 không bị sửa: mỗi tầng ghi ra một file mới.

    /usr/bin/python3 design/ring-ln/recolor.py OUT_DIR

Bảng màu tầng (docs/rules/luyen-nguc.md#icon-nhẫn-theo-tầng): 1 tím (ảnh gốc), 2 xanh lam, 3 đỏ, 4 vàng kim,
5 bạc, 6 đen ánh đỏ. Tầng sau thêm một dòng vào TIERS.
"""
import colorsys
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "games/Assets/GameAssets/items/i157.png"

# tầng: (bóng tối, giữa, sáng) của dải nhẫn
TIERS = {
    2: ((10, 28, 92), (30, 110, 235), (150, 215, 255)),
    3: ((80, 0, 8), (220, 24, 36), (255, 150, 120)),
    4: ((96, 50, 0), (235, 165, 20), (255, 240, 150)),
    5: ((44, 52, 70), (148, 162, 186), (240, 245, 252)),
    6: ((14, 4, 8), (70, 12, 22), (230, 40, 50)),
}


def ring_weight(r, g, b):
    """0..1: điểm này thuộc dải nhẫn hồng tím bao nhiêu (mép nhẫn pha với nền thì nửa vời)."""
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    deg = h * 360
    if not 290 <= deg <= 350:
        return 0.0
    return max(0.0, min(1.0, (s - 0.30) / 0.25))


def ramp(stops, t):
    t = max(0.0, min(1.0, t))
    a, b, c = stops
    if t < 0.5:
        k, p, q = t / 0.5, a, b
    else:
        k, p, q = (t - 0.5) / 0.5, b, c
    return tuple(p[i] + (q[i] - p[i]) * k for i in range(3))


def recolor(im, stops):
    out = im.copy()
    px = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            w = ring_weight(r, g, b)
            if w == 0 or a == 0:
                continue
            _, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            # độ sáng gốc → vị trí trên bảng màu; điểm nhạt (ánh sáng) đẩy về đầu sáng
            t = v * 0.85 + (1 - s) * 0.35
            nr, ng, nb = ramp(stops, t)
            px[x, y] = (round(r + (nr - r) * w), round(g + (ng - g) * w), round(b + (nb - b) * w), a)
    return out


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    src = Image.open(SRC).convert("RGBA")
    src.save(out / "tang1.png")
    for n, stops in TIERS.items():
        recolor(src, stops).save(out / f"tang{n}.png")


if __name__ == "__main__":
    main()
