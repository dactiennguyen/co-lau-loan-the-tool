"""board.py: bảng ×3 (mẫu | các bản) + bảng cỡ thật trên ảnh điện thoại."""
import glob, re, sys
from PIL import Image, ImageDraw
from cmeta import *
from post import TPL
KEYS = sys.argv[1:] or list(TPL)
P79 = '/Volumes/D/TEST/co-lau-loan-the/captures/arena-2026-12-05/p79.png'
rows = []
for k in KEYS:
    sheet = TPL[k][0]
    m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    cells = [('goc', frame_img(img, m['frames'][0]))]
    for f in sorted(glob.glob(f'ai/{k}/f0_*.png')):
        cells.append((k + ' ' + re.findall(r'f0_(\w+)', f)[0], Image.open(f)))
    rows.append(cells)
S = 3; CW = 150 * S; RH = 215 * S
b = Image.new('RGBA', (CW * max(len(r) for r in rows), RH * len(rows)), (58, 60, 72, 255)); d = ImageDraw.Draw(b)
for j, r in enumerate(rows):
    for i, (lab, c) in enumerate(r):
        c2 = c.resize((c.width * S, c.height * S), Image.LANCZOS)
        b.alpha_composite(c2, (i * CW + (CW - c2.width) // 2, j * RH + 20)); d.text((i * CW + 8, j * RH + 4), lab, fill='white')
b.save('board_x3.png', dpi=(144, 144))
# cỡ thật: 1 điểm tấm = 1,08 điểm màn hình (tấm x2, sân khấu 500 cao trên 1080)
ph = Image.open(P79).convert('RGBA'); GY = 675; x = 120
items = []
for n in (140200, 140300):
    m = meta(n); img = Image.open(SRC / f'{n}.dat.png').convert('RGBA'); items.append(('g', frame_img(img, m['frames'][0])))
for k in KEYS:
    for f in sorted(glob.glob(f'ai/{k}/f0_*.png')): items.append((k[:2] + k[-1] + f[-5], Image.open(f)))
d = ImageDraw.Draw(ph)
for lab, c in items:
    c = c.resize((round(c.width * 1.08), round(c.height * 1.08)), Image.LANCZOS)
    bb = c.getbbox(); ph.alpha_composite(c, (x, GY - bb[3])); d.text((x + 40, GY + 8), lab, fill='yellow'); x += 135
ph.crop((80, 300, 2400, 760)).save('board_real.png', dpi=(144, 144))
