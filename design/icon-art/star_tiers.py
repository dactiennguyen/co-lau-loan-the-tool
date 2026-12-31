"""Ngôi sao ở góc ô trang bị theo bậc màu: đổi màu lòng sao đỏ (gem_star_red) sang lục, lam, tím, cam; giữ nguyên viền vàng và nét viền.

    python3.13 star_tiers.py            # ghi gem_star_green / _blue / _violet / _orange.png vào games/Assets/GameAssets/ui
"""
import colorsys
from pathlib import Path

from PIL import Image

UI = Path(__file__).resolve().parents[2] / "games/Assets/GameAssets/ui"

# Tối -> sáng, cùng bảng màu với icon gốc.
RAMPS = {
    "green": ("0F3D1E", "2E8A3C", "57BE4B", "B6EE92"),
    "blue": ("142C63", "2D66BE", "4E9FE6", "BCE4FA"),
    "violet": ("35155C", "7440B4", "A56BDD", "E3C6F8"),
    "orange": ("7A2A04", "DE6A12", "F9962A", "FFDC9A"),
}

# Độ sáng của nét viền ngoài.
INK = 22


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def ramp(stops, t):
    t = min(max(t, 0), 1) * (len(stops) - 1)
    i = min(int(t), len(stops) - 2)
    return tuple(a + (b - a) * (t - i) for a, b in zip(stops[i], stops[i + 1]))


def redness(r, g, b):
    """1 = lòng sao đỏ, 0 = viền vàng; ở giữa là mép pha hai màu."""
    h, s, _ = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    deg = (h * 360 + 180) % 360 - 180
    if s < 0.12:
        return 0
    return min(max((22 - deg) / 14, 0), 1)


def lum(p):
    return 0.299 * p[0] + 0.587 * p[1] + 0.114 * p[2]


def main():
    src = Image.open(UI / "gem_star_red.png").convert("RGBA")
    px = list(src.getdata())
    lums = sorted(lum(p) for p in px if p[3] > 250 and redness(*p[:3]) == 1)
    lo, hi = lums[len(lums) // 50], lums[-len(lums) // 50]
    for name, hexes in RAMPS.items():
        stops = [rgb(h) for h in hexes]
        out = []
        for p in px:
            # Tối hơn lòng sao là nét viền: để nguyên.
            w = redness(*p[:3]) * min(max((lum(p) - INK) / INK, 0), 1) if p[3] else 0
            c = ramp(stops, (lum(p) - lo) / (hi - lo))
            out.append(tuple(round(a + (b - a) * w) for a, b in zip(p[:3], c)) + (p[3],))
        img = Image.new("RGBA", src.size)
        img.putdata(out)
        img.save(UI / f"gem_star_{name}.png")


if __name__ == "__main__":
    main()
