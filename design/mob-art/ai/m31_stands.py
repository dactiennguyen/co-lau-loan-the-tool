"""Bảng dáng đứng M31 theo từng bản: mỗi hàng một bản (cũ trên, mới dưới), mỗi cột một con, cỡ tấm ×1 (cỡ trong game),
chân trên một vạch đất; hàng cuối = bản hiện tại (ai/<khoá>/stand.png sau `mob_job.py standcut`), bên phải là Tuyết Hồ /
Gấu Băng / Tuyết Nhân (M30 đã duyệt) để so mức chi tiết.
Bản 1 (chủ game chê "hơi AI": xoắn vàng khắp thân, huy hiệu vô nghĩa, Hắc Viêm Ma tối đục khói mờ), bản 2 (ít mảng to,
"đúng hướng nhưng hơi trơn"), bản 3 (bản 2 + lượt thêm chi tiết `mob_job.py detail`). Bản cũ không giữ trong repo:
truyền thư mục chứa <khoá>/stand.png của từng bản cũ.
Chạy: /usr/bin/python3 design/mob-art/ai/m31_stands.py <tên ảnh ra> <thư mục bản 1> [<thư mục bản 2> ...]
  ví dụ m31_stands_v2.png <v1>; m31_stands_v3.png <v1> <v2>"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from m31 import SPECS  # noqa: E402

BG = (215, 215, 215, 255)
M30 = ('tuyet_ho', 'gau_bang', 'tuyet_nhan')


def tight(p):
    im = Image.open(p).convert('RGBA')
    bb = im.getbbox()
    return im.crop(bb) if bb else im


def main(name, old_dirs):
    n = len(old_dirs) + 1
    cols = [(k, [tight(Path(d) / k / 'stand.png') for d in old_dirs] + [tight(HERE / k / 'stand.png')]) for k in SPECS]
    cols += [(k, [None] * (n - 1) + [tight(HERE / k / 'stand.png')]) for k in M30]
    h = max(im.height for _, ims in cols for im in ims if im)
    W = sum(max(im.width for im in ims if im) + 24 for _, ims in cols) + 24
    out = Image.new('RGBA', (W, n * (h + 40) + 40), BG)
    d = ImageDraw.Draw(out)
    d.text((8, 6), f'rows: M31 v1 .. v{n} (last = current)   right: M30 approved', fill=(0, 0, 0, 255))
    x = 24
    for k, ims in cols:
        w = max(im.width for im in ims if im)
        for row, im in enumerate(ims):
            if im is None:
                continue
            y0 = 24 + row * (h + 40)
            out.alpha_composite(im, (x + (w - im.width) // 2, y0 + h - im.height))
            tag = f'v{row + 1} ' if k in SPECS else 'M30 '
            d.text((x, y0 + h + 6), tag + k, fill=(0, 0, 0, 255))
        x += w + 24
    out.convert('RGB').save(HERE / name, dpi=(144, 144))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
