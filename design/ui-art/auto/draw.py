#!/usr/bin/env python3.13
"""Thanh Tự động trên HUD: nền kem viền nâu, vòng loading, hai nút nhỏ Dừng / Tiếp tục.

    python3.13 design/ui-art/auto/draw.py [OUT_DIR]

Ghi 4 ảnh vào games/Assets/GameAssets (2 điểm ảnh = 1 đơn vị sân khấu). Game xoay cả ảnh vòng loading.
"""
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../settings"))
from draw import OUT, SS, Pill, rgb  # noqa: E402

RING = 48


def ring(name, track, light):
    """Vòng loading: rãnh mờ tròn kín, vệt sáng 3/4 vòng đầu tròn, nhạt dần về đuôi (chạy theo chiều kim đồng hồ)."""
    n, r, half, sweep = RING * SS, 17.5, 3.6, 280.0
    ys, xs = np.mgrid[0:n, 0:n]
    x, y = (xs + 0.5 - n / 2) / SS, (ys + 0.5 - n / 2) / SS
    on = np.abs(np.hypot(x, y) - r) <= half
    back = (-np.degrees(np.arctan2(y, x)) - 90) % 360           # số độ lùi lại từ đầu vệt (đỉnh vòng)
    k = np.clip(1 - back / sweep, 0, 1) * on
    cap = np.hypot(x, y + r) <= half
    k = np.where(cap, 1, k)[..., None]
    k = np.clip(k * 1.9, 0, 1)
    a = np.where(on | cap, track + (1 - track) * k[..., 0], 0)
    c = (rgb("8a6234") * track * (1 - k) + rgb(light) * k) / np.maximum(track * (1 - k) + k, 1e-6)
    pre = np.dstack([c * a[..., None], a * 255]).reshape(RING, SS, RING, SS, 4).mean((1, 3))
    al = pre[..., 3:] / 255
    out = np.where(al > 0, pre[..., :3] / np.maximum(al, 1e-6), rgb(light))
    path = os.path.join(OUT, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(np.dstack([out, pre[..., 3]]).round().clip(0, 255).astype("uint8"), "RGBA").save(path)


def button(name, rim, body):
    Pill(88, 44).fill([(0, rim), (1, rim)]).fill(body, 2).save(name)


def main():
    Pill(120, 60).fill([(0, "8a6234"), (1, "8a6234")]).fill([(0, "fffaea"), (1, "f8ebc8")], 2.6).save("ui/auto_bar.png")
    button("ui/auto_btn_stop.png", "c9792a", [(0, "ffc46b"), (1, "f39a35")])
    button("ui/auto_btn_go.png", "3f9e4c", [(0, "9fe391"), (1, "5cc765")])
    ring("ui/auto_ring.png", 0.22, "ee8420")


if __name__ == "__main__":
    main()
