"""Sửa tileset 23 (Luyện Ngục 6), 21/12:
- pha lê (40–44, 88–93) và nấm (45, 46) vỡ lấm tấm vì Codex vẽ màu tím trên nền hồng, bước lấp màu nền (cells.skin) ăn vào thân:
  dựng lại từ đúng các ô đó của tileset 22 (cùng dáng, còn nguyên nét), đổi theo thang sáng sang tím khói.
- dây leo, nấm hang, chùm gai (18, 19, 29, 37–39) và dây quấn thang (3, 9, 34) tím xanh quá rực so với đá lục trầm: hạ độ rực.
Chạy: python3.13 crystals_2112.py <23.png gốc>  → ghi ai/ln56/23.png"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parents[1]
CRYSTAL = [40, 41, 42, 43, 44, 88, 89, 90, 91, 92, 93]
SHROOM = [45, 46]
CALM = [3, 9, 18, 19, 29, 34, 37, 38, 39]
VIOLET = [(0, (26, 20, 44)), (60, (48, 39, 80)), (110, (83, 71, 128)), (150, (116, 102, 162)), (195, (156, 142, 194)), (255, (206, 198, 226))]
TEAL = [(0, (8, 34, 34)), (90, (24, 84, 78)), (170, (62, 140, 126)), (255, (150, 206, 192))]
STEM = [(0, (40, 44, 52)), (110, (112, 118, 124)), (190, (180, 184, 180)), (255, (222, 222, 212))]


def ramp(v, table):
    return np.dstack([np.interp(v, [k for k, _ in table], [c[i] for _, c in table]) for i in range(3)])


def cell(im, n):
    x, y = (n - 1) % 10 * 96, (n - 1) // 10 * 96
    return (x, y), np.asarray(im.crop((x, y, x + 96, y + 96))).astype(float)


def light(a):
    # đỏ cam thuần có luma thấp nhưng nhìn sáng: pha với kênh lớn nhất
    v = a[..., :3].max(-1) * .45 + (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) * .55
    return np.clip((v - 45) / (215 - 45) * 235, 0, 255)


src = Image.open(HERE / '22.png').convert('RGBA')
dst = Image.open(sys.argv[1]).convert('RGBA')
for n in CRYSTAL + SHROOM:
    at, a = cell(src, n)
    v = light(a)
    rgb = ramp(v, VIOLET)
    if n in SHROOM:
        sat = 1 - a[..., :3].min(-1) / np.maximum(a[..., :3].max(-1), 1)
        k = np.clip((sat - .42) / .14, 0, 1)[..., None]      # 1 = mũ nấm đỏ / lá đỏ, 0 = thân và đốm kem
        leaf = np.clip((np.arange(96) - 74) / 4, 0, 1)[:, None, None]
        rgb = k * ((1 - leaf) * rgb + leaf * ramp(v, TEAL)) + (1 - k) * ramp(v, STEM)
    dst.paste(Image.fromarray(np.dstack([rgb, a[..., 3]]).round().astype('uint8'), 'RGBA'), at)
for n in CALM:
    at, a = cell(dst, n)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    k = np.clip((np.minimum(b - g, b - r * .9) - 12) / 24, 0, 1)[..., None]      # chỉ chỗ ngả tím / chàm, chừa lục ngọc
    grey = (r * .3 + g * .59 + b * .11)[..., None]
    rgb = grey + (a[..., :3] - grey) * .62 + np.array([4, -1, -3])
    a[..., :3] = np.clip(a[..., :3] * (1 - k) + rgb * k, 0, 255)
    dst.paste(Image.fromarray(a.round().astype('uint8'), 'RGBA'), at)
dst.save(HERE / '23.png', optimize=True)
