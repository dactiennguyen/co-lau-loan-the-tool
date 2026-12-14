"""Every draft so far with a number and a name. python3.13 gallery.py LAND.png OUT.png"""
import sys
from PIL import Image, ImageDraw, ImageFont
from preview_big import BOX, put, scene
JOBS = [('v1/dragon', 'Rồng bóng'), ('v2/dragon', 'Rồng mực'), ('ridge', 'Rồng to bờm ngọc'), ('coil', 'Rồng to khoanh tròn'),
        ('ly', 'Rồng Lý'), ('noble', 'Rồng chầu ngọc'), ('hug_ring', 'Rồng ôm vòng'), ('hug_frame', 'Rồng làm khung'),
        ('wind_a', 'Rồng cuốn gọn'), ('wind_b', 'Rồng cuốn lớn'), ('v1/roof', 'Mái ngói bóng'), ('v2/roof', 'Mái ngói hai tầng')]
F = lambda s: ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', s)
L = scene(sys.argv[1], 1080 / 500, 28)
W, H, N = 640, 560, 4
B = Image.new('RGB', (W * N, H * -(-len(JOBS) // N)), (30, 30, 34))
d = ImageDraw.Draw(B)
for i, (j, n) in enumerate(JOBS):
    BOX.setdefault(j, BOX['old'])
    im, c = put(*L, j), int(L[2][0])
    x, y = i % N * W, i // N * H
    d.text((x + 14, y + 8), f'{i + 1}. {n}', fill=(255, 214, 120), font=F(38))
    B.paste(im.crop((c - 170, 0, c + 170, 260)).resize((626, 479), Image.LANCZOS).convert('RGB'), (x + 7, y + 64))
B.save(sys.argv[2], dpi=(144, 144))
