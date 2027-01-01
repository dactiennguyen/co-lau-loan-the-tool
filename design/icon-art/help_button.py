"""Nút "?" từng tầng của Vượt Tháp: cắt từ tấm Codex vẽ (jobs/tang_hoi.txt) thành ảnh tròn nền trong suốt.
python: /usr/bin/python3 help_button.py TẤM Ô(1-6) RA.png [CỠ]"""
import sys
from PIL import Image, ImageChops, ImageDraw


def cut(sheet, cell, size=88):
    m = Image.open(sheet).convert('RGB')
    w, h = m.width // 3, m.height // 2
    x, y = (cell - 1) % 3 * w, (cell - 1) // 3 * h
    m = m.crop((x, y, x + w, y + h))
    r, g, b = m.split()
    body = ImageChops.subtract(ImageChops.darker(r, b), g).point(lambda v: 0 if v > 90 else 255)
    l, t, r, b = body.getbbox()
    k, pad = 4, 3                                                   # bỏ vài điểm mép dính màu nền
    mask = Image.new('L', (w * k, h * k))
    ImageDraw.Draw(mask).ellipse([(l + pad) * k, (t + pad) * k, (r - pad) * k, (b - pad) * k], fill=255)
    m.putalpha(mask.resize((w, h), Image.LANCZOS))
    return m.crop((l + pad, t + pad, r - pad, b - pad)).resize((size, size), Image.LANCZOS)


if __name__ == '__main__':
    cut(sys.argv[1], int(sys.argv[2]), int(sys.argv[4]) if len(sys.argv) > 4 else 88).save(sys.argv[3], optimize=True)
