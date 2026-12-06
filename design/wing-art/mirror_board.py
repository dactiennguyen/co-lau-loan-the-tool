"""Cắt vùng nhân vật trong các ảnh chụp bản sao Unity (mirror_check.sh) thành một bảng: python3 mirror_board.py <thư mục>
Tâm cắt theo loại màn (đo trên ảnh 2308×1080 của mock): bản đồ đứng/chạy/chém, đi trái/phải, trận vung/lao/trúng đòn/niệm."""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CENTRES = [  # (tiền tố tệp, nhãn, tâm x, y)
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130000.png', 'bản đồ đứng', 800, 880),
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130000_run-0', 'chạy trái', 790, 880),
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130000_run-1', 'chạy phải', 790, 880),
    ('attack_6_', 'chém t6', 800, 880),
    ('attack_10_', 'chém t10', 800, 880),
    ('move_20_l', 'đi trái', 640, 610),
    ('move_20_r', 'đi phải', 730, 610),
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130100.png', 'bản đồ đứng 130100', 800, 880),
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130100_run-0', 'chạy trái 130100', 790, 880),
    ('world_M1_cx-0_cy-604_x-240_y-672_gender-1_wing-130100_run-1', 'chạy phải 130100', 790, 880),
    ('battle-wing-attack_4', 'trận vung t4', 1680, 770),
    ('battle-wing-attack_8', 'trận t8', 1632, 770),
    ('battle-wing-attack_14', 'trận t14', 1624, 780),
    ('battle-wing-attack_22', 'trận t22', 1676, 780),
    ('battle-wing-hurt_12', 'trận trúng đòn', 556, 800),
    ('battle-wing-cast_6', 'trận niệm', 544, 800),
]
W, H = 400, 330
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 18)


def main(d):
    d = Path(d)
    cells = []
    for pre, label, cx, cy in CENTRES:
        fs = sorted(d.glob(pre + '*'))
        if fs:
            im = Image.open(fs[0]).convert('RGB')
            cells.append((label, im.crop((cx - W // 2, cy - H // 2 - 40, cx + W // 2, cy + H // 2 - 40))))
    cols = 4
    board = Image.new('RGB', (cols * (W + 6), ((len(cells) + cols - 1) // cols) * (H + 28)), (30, 30, 30))
    dr = ImageDraw.Draw(board)
    for i, (label, c) in enumerate(cells):
        x, y = (i % cols) * (W + 6), (i // cols) * (H + 28)
        board.paste(c, (x, y + 26))
        dr.text((x + 4, y + 3), label, fill=(255, 255, 255), font=FONT)
    board.save(d / 'board.png')
    print(d / 'board.png', board.size)


if __name__ == '__main__':
    main(sys.argv[1])
