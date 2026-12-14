#!/usr/bin/env python3.13
"""Công tắc chọn và thanh kéo của Cài đặt / Cài đặt trận: rãnh xám nhạt, phần đang chọn vàng. Thanh tiến độ của Phúc lợi cùng bộ.

    python3.13 design/ui-art/settings/draw.py [OUT_DIR]

Mặc định ghi đè 7 ảnh cùng tên, cùng cỡ trong games/Assets/GameAssets (giữ .meta, giữ chỗ cắt 9 ô).
Mỗi hình là một viên thuốc tính bằng khoảng cách tới mép, dựng to gấp SS rồi thu nhỏ nên viền đều và thẳng.
"""
import os
import sys

import numpy as np
from PIL import Image

SS = 8
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../.."))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "games/Assets/GameAssets")

EDGE = "8a9bb0"      # màu điểm trong suốt ở mép
RIM = "93a6bd"       # viền rãnh: xám xanh, không tranh với màu nhấn


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


class Pill:
    """Viên thuốc w × h điểm ảnh cuối, cách mép ảnh `pad`."""

    def __init__(self, w, h, pad=0.5):
        self.w, self.h = w, h
        ys, xs = np.mgrid[0:h * SS, 0:w * SS]
        self.x, self.y = (xs + 0.5) / SS, (ys + 0.5) / SS
        r = h / 2 - pad
        cx = np.clip(self.x, pad + r, w - pad - r)
        self.d = r - np.hypot(self.x - cx, self.y - h / 2)      # > 0: bên trong, tính từ mép
        self.c = np.zeros((h * SS, w * SS, 3))
        self.a = (self.d > 0).astype(float)

    def fill(self, stops, inset=0.0):
        t = np.clip((self.y - inset) / (self.h - 2 * inset), 0, 1)
        pos = [p for p, _ in stops]
        col = np.stack([np.interp(t, pos, [rgb(h)[k] for _, h in stops]) for k in range(3)], -1)
        self.mix(col, (self.d > inset).astype(float))
        return self

    def mix(self, colour, alpha):
        colour = rgb(colour) if isinstance(colour, str) else colour
        self.c = self.c * (1 - alpha[..., None]) + colour * alpha[..., None]
        return self

    def band(self, colour, near, far, alpha, top=True):
        """Dải sáng / tối theo mép trong, đậm ở đỉnh (top) hay đáy rồi nhạt dần về giữa."""
        side = np.clip(1 - 2 * self.y / self.h, 0, 1) if top else np.clip(2 * self.y / self.h - 1, 0, 1)
        return self.mix(colour, ((self.d > near) & (self.d <= far)) * alpha * np.sqrt(side))

    def save(self, name):
        pre = np.dstack([self.c * self.a[..., None], self.a * 255])
        small = pre.reshape(self.h, SS, self.w, SS, 4).mean((1, 3))
        a = small[..., 3:] / 255
        colour = np.where(a > 0, small[..., :3] / np.maximum(a, 1e-6), rgb(EDGE))
        path = os.path.join(OUT, name)
        os.makedirs(os.path.dirname(path), exist_ok=True)
        Image.fromarray(np.dstack([colour, small[..., 3]]).round().clip(0, 255).astype("uint8"), "RGBA").save(path)


# màu nhấn, cùng tông tiêu đề mục nâu vàng: viền, chuyển màu trên → dưới, sắc tối ở đáy
ACCENT, BODY, LOW = "b8740f", [(0, "ffe08a"), (0.5, "fccb4d"), (1, "f5ae2a")], "e08d16"


def main():
    Pill(240, 68).fill([(0, RIM), (1, RIM)]).fill([(0, "d3dce7"), (0.25, "e2e8f0"), (1, "ebf0f6")], 2.5).save("unclassified/set_seg_track.png")
    Pill(200, 56).fill([(0, ACCENT), (1, ACCENT)]).fill(BODY, 2.5).band("ffffff", 2.5, 5.5, 0.6).band(LOW, 2.5, 5.5, 0.5, False).save("unclassified/set_seg_on.png")
    Pill(480, 32).fill([(0, RIM), (1, RIM)]).fill([(0, "ccd6e2"), (0.35, "dde5ee"), (1, "e8eef5")], 2.5).save("unclassified/set_slider_trough.png")
    Pill(464, 20).fill([(0, ACCENT), (1, ACCENT)]).fill(BODY, 1.5).band("ffffff", 1.5, 4, 0.5).save("unclassified/set_slider_fill.png")
    Pill(64, 64, 1).fill([(0, ACCENT), (1, ACCENT)]).fill([(0, "ffffff"), (0.45, "fbfcfe"), (1, "dde4ed")], 4.5).save("unclassified/set_slider_knob.png")
    Pill(600, 52).fill([(0, RIM), (1, RIM)]).fill([(0, "ccd6e2"), (0.35, "dde5ee"), (1, "e8eef5")], 3).save("ui/gift_bar_track.png")
    Pill(600, 40).fill([(0, ACCENT), (1, ACCENT)]).fill(BODY, 2.5).band("ffffff", 2.5, 6, 0.5).save("ui/gift_bar_fill.png")


if __name__ == "__main__":
    main()
