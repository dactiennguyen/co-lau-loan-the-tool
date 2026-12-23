#!/usr/bin/env python3
"""Icon túi i345 Kim Thiềm, dựng thẳng từ ảnh lớn đã duyệt (ai/kim_thiem/r5/d/draw/out.png), không cho Codex vẽ lại.

Viền và nét trong làm ở ảnh to như kim5.py rồi thu một lần, đặt lên khung tím chung của thú cưng (pet_icon.py frame).
Chủ game chọn 16/12: cả con, khung tím. docs/remake/pet-art.md mục 5c.

  /usr/bin/python3 kim5_icon.py     ghi ai/icons/i345.png, icon trong games/ và data/icons/i345.webp (cần cwebp)
"""
import shutil
import subprocess

from PIL import Image, ImageChops

import kim5 as K
import pet_art as A
import pet_icon as PI
import v2

RING = 13                  # viền ngoài ở ảnh to: 1,2 điểm icon
WIDTH, LEFT, MID = 80, 8, 50


def figure():
    part = A.P.key(Image.open(K.D / 'd' / 'draw' / 'out.png').convert('RGBA'), edges_only=True)
    A.B.fill_holes(part, 60, 400)
    part.putalpha(part.getchannel('A').point(lambda x: 0 if x < 60 else x))
    part = A.main_part(part)
    fig = K.big_lines(part.crop(v2.bbox(part, 128)), K.R2['line_v'], K.R2['line_grow'])
    fig = K.big_ring(fig, RING, K.R2['ring_col'])
    return fig.crop(v2.bbox(fig))


def icon():
    fig = figure()
    h = fig.height * WIDTH / fig.width
    small = v2.down(fig, (WIDTH, round(h)))
    layer = Image.new('RGBA', (96, 96), (0, 0, 0, 0))
    layer.paste(small, (LEFT, round(MID - h / 2)))
    layer.putalpha(ImageChops.multiply(layer.getchannel('A'), Image.open(PI.D / 'clip.png').convert('L')))
    out = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    out.alpha_composite(layer)
    return out


if __name__ == '__main__':
    src, game, webp = PI.D / 'i345.png', PI.ITEMS / 'i345.png', PI.ROOT / 'data' / 'icons' / 'i345.webp'
    icon().save(src)
    shutil.copyfile(src, game)
    subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(game), '-o', str(webp)], check=True)
    print(src, game, webp, sep='\n')
