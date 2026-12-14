#!/usr/bin/env python3.13
"""Nút tròn Donate trên HUD: vòng vàng, nền xanh của nút Chức năng, ở giữa là hình Codex vẽ (symbols.png, prompts/symbols.txt).

    python3.13 design/ui-art/donate/draw.py [Ô] [OUT_DIR]

Ô: số thứ tự 1–6 của hình trong symbols.png (mặc định PICK). Ghi ui/btn_donate.png (88 × 88) vào games/Assets/GameAssets, cùng cỡ với
btn_mail, btn_map.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../..")
ASSETS = os.path.join(ROOT, "games/Assets/GameAssets")
HERE = os.path.dirname(os.path.abspath(__file__))
N = 88
PICK = 1
WIDTH, HEIGHT = 56, 52      # hộp chứa hình trong lòng nút
BARS = (23, 22, 65, 62)     # vùng ba vạch của nút Chức năng: trái, trên, phải, dưới


def base():
    """Nút Chức năng bỏ ba vạch: mỗi cột nối màu từ điểm ngay trên tới điểm ngay dưới vùng vạch."""
    im = np.asarray(Image.open(os.path.join(ASSETS, "unclassified/iconmenu.png")).convert("RGBA")).astype(float).copy()
    x0, y0, x1, y1 = BARS
    k = np.linspace(0, 1, y1 - y0 + 2)[1:-1, None, None]
    v = im[y0 - 1:y0, x0:x1] * (1 - k) + im[y1:y1 + 1, x0:x1] * k
    # Hai mép trái phải hoà dần vào nền thật để không lộ vệt dọc.
    j = np.linspace(0, 1, x1 - x0 + 2)[None, 1:-1, None]
    side = im[y0:y1, x0 - 1:x0] * (1 - j) + im[y0:y1, x1:x1 + 1] * j
    w = np.clip(np.minimum(np.arange(x1 - x0), np.arange(x1 - x0)[::-1]) / 10, 0, 1)[None, :, None]
    im[y0:y1, x0:x1] = v * w + side * (1 - w)
    patch = Image.fromarray(im.round().astype("uint8"), "RGBA")
    soft = patch.filter(ImageFilter.GaussianBlur(1.5))
    mask = Image.new("L", (N, N), 0)
    ImageDraw.Draw(mask).rectangle((x0, y0, x1 - 1, y1 - 1), fill=255)
    return Image.composite(soft, patch, mask)


def symbol(path, cell):
    """Hình ở ô `cell` (1–6, lưới 3 × 2) tách khỏi nền xanh lá, cắt sát."""
    im = Image.open(path).convert("RGB")
    w, h = im.width // 3, im.height // 2
    x, y = (cell - 1) % 3 * w, (cell - 1) // 3 * h
    c = np.asarray(im.crop((x, y, x + w, y + h))).astype(float)
    other = np.maximum(c[..., 0], c[..., 2])
    alpha = 1 - np.clip((c[..., 1] - other) / 255, 0, 1)
    alpha = np.clip((alpha - 0.06) / 0.88, 0, 1)
    # Viền hình luôn tối: điểm lẫn nền lấy lại màu thật bằng cách bỏ phần xanh lá của nền.
    back = np.array([0, 255, 0])
    rgb = np.where(alpha[..., None] > 0, (c - back * (1 - alpha[..., None])) / np.maximum(alpha[..., None], 1e-3), 0)
    out = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), alpha * 255]).round().astype("uint8"), "RGBA")
    return out.crop(out.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())


def button(path, cell):
    s = symbol(path, cell)
    k = min(WIDTH / s.width, HEIGHT / s.height)
    s = s.resize((round(s.width * k), round(s.height * k)), Image.LANCZOS)
    out = base()
    out.alpha_composite(s, ((N - s.width) // 2, (N - s.height) // 2 - 1))
    return out


def main():
    cell = int(sys.argv[1]) if len(sys.argv) > 1 else PICK
    path = os.path.join(sys.argv[2] if len(sys.argv) > 2 else ASSETS, "ui/btn_donate.png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    button(os.path.join(HERE, "symbols.png"), cell).save(path)


if __name__ == "__main__":
    main()
