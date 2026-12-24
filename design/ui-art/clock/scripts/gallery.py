"""Drafts on the battle screen with a number and a name. python3.13 gallery.py LAND.png OUT.png [job:Tên ...]
Without jobs: the first batch (JOBS)."""
import sys
from PIL import Image, ImageDraw, ImageFont
from preview_big import put, scene
JOBS = [('form_plaque', 'Bảng xanh viền vàng'), ('form_swords', 'Khiên song kiếm'), ('form_gong', 'Chiêng đồng'),
        ('form_drum', 'Trống đồng cánh chim'), ('form_lotus', 'Đài sen'), ('form_moon', 'Trăng và mây')]
if len(sys.argv) > 3: JOBS = [tuple(a.split(':', 1)) for a in sys.argv[3:]]
F = lambda s: ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', s)
L = scene(sys.argv[1], 1080 / 500, 28)
W, H, N = 640, 560, 3
B = Image.new('RGB', (W * N, H * -(-len(JOBS) // N)), (30, 30, 34))
d = ImageDraw.Draw(B)
for i, (j, n) in enumerate(JOBS):
    im, c = put(*L, j), int(L[2][0])
    x, y = i % N * W, i // N * H
    d.text((x + 14, y + 8), f'{i + 1}. {n}', fill=(255, 214, 120), font=F(38))
    B.paste(im.crop((c - 170, 0, c + 170, 260)).resize((626, 479), Image.LANCZOS).convert('RGB'), (x + 7, y + 64))
B.save(sys.argv[2], dpi=(144, 144))
