"""Bảng dáng đứng quái Luyện Ngục 5/6 (ai/ln56.py): hàng trên 6 con mới (ai/<khoá>/stand.png sau `mob_job.py standcut`),
hàng dưới quái M31 đã duyệt để so cỡ và mức chi tiết; cỡ tấm ×1 (cỡ trong game ×2), chân trên một vạch đất.
Chạy: /usr/bin/python3 design/mob-art/ai/ln56_stands.py <ảnh ra> [phóng]"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
from ai.ln56 import SPECS  # noqa: E402

BG = (215, 215, 215, 255)
M31 = ('hoa_ho', 'nham_thach', 'hac_diem_binh', 'hoa_mon_ve', 'hac_viem_ma', 'dung_nham_te')


def tight(p):
    im = Image.open(p).convert('RGBA')
    return im.crop(im.getbbox())


def main(out_name, zoom=1):
    rows = [[(SPECS[k]['name'], tight(HERE / k / 'stand.png')) for k in SPECS],
            [('M31 ' + k, tight(HERE / k / 'stand.png')) for k in M31]]
    hs = [max(im.height for _, im in r) for r in rows]
    W = max(sum(im.width + 24 for _, im in r) for r in rows) + 24
    out = Image.new('RGBA', (W, sum(hs) + 40 * len(rows) + 24), BG)
    d = ImageDraw.Draw(out)
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 13)    # có dấu tiếng Việt
    y = 12
    for r, h in zip(rows, hs):
        x = 24
        for name, im in r:
            out.alpha_composite(im, (x, y + h - im.height))
            d.text((x, y + h + 6), name, fill=(0, 0, 0, 255), font=font)
            x += im.width + 24
        d.line((12, y + h, W - 12, y + h), fill=(150, 150, 150, 255))
        y += h + 40
    if zoom != 1:
        out = out.resize((out.width * zoom, out.height * zoom), Image.LANCZOS)
    out.convert('RGB').save(out_name)


if __name__ == '__main__':
    main(sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 1)
