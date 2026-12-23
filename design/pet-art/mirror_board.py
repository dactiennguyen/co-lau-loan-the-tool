"""Bảng ảnh chụp bản sao Unity của mirror_check.sh: mỗi thú một tấm board_<mã>.png (đứng / ngủ / bay-đi / nhảy / fix08b /
chạy theo các tick), cắt quanh nhân vật, kèm bảng icon (smith-spirit-*). /usr/bin/python3 mirror_board.py <thư mục ra>"""
import glob
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 18)
STAND = (420, 660, 1120, 1060)     # y=672: nhân vật ~ (800, 900)
JUMP = (420, 520, 1120, 920)     # nhảy: thú và nhân vật ở trên cao
RUN = (150, 380, 1050, 720)        # y=600: nhân vật chạy ~ (750, 540), thú sau lưng


def tile(items, cols, scale):
    w = max(i.width for _, i in items) * scale
    h = max(i.height for _, i in items) * scale
    rows = (len(items) + cols - 1) // cols
    out = Image.new('RGB', (int(cols * w), int(rows * (h + 26))), 'white')
    d = ImageDraw.Draw(out)
    for k, (label, im) in enumerate(items):
        x, y = int(k % cols * w), int(k // cols * (h + 26))
        out.paste(im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS), (x, y + 26))
        d.text((x + 4, y + 4), label, fill='black', font=FONT)
    return out


def main(d):
    d = Path(d)
    for n in (9310, 9311, 9312):
        items = []
        for suffix, label in (('', 'đứng'), ('_petmode-5', 'petmode 5'), ('_petmode-2', 'petmode 2'), ('_petjump-20', 'nhảy')):
            f = d / f'world_M1_cx-0_cy-604_x-240_y-672_gender-1_pet-{n}{suffix}.png'
            if f.exists():
                items.append((label, Image.open(f).convert('RGB').crop(JUMP if 'jump' in suffix else STAND)))
        for f in sorted(glob.glob(str(d / f'world_M1_cx-0_cy-604_x-240_y-600_gender-1_pet-{n}_petticks-*_petdir-1.png')),
                        key=lambda p: int(p.split('petticks-')[1].split('_')[0])):
            items.append(('chạy tick ' + f.split('petticks-')[1].split('_')[0], Image.open(f).convert('RGB').crop(RUN)))
        f = d / f'fix08b_pet_{n}.png'
        if f.exists():
            im = Image.open(f).convert('RGB')
            items.append(('fix08b', im.resize((im.width * 400 // im.height, 400))))
        if not items:                   # lần chạy chỉ chụp một thú (mirror_check.sh <thư mục> 9312)
            continue
        tile(items, 4, 0.6).save(d / f'board_{n}.png')
        print(d / f'board_{n}.png')
    shots = [(f.stem, Image.open(f).convert('RGB').crop((440, 120, 1640, 820))) for f in
             (d / 'smith-spirit-info.png', d / 'smith-spirit-open.png', d / 'smith-spirit-wash.png') if f.exists()]
    if shots:
        tile(shots, 3, 0.6).save(d / 'board_icons.png')
        print(d / 'board_icons.png')


if __name__ == '__main__':
    main(sys.argv[1])
