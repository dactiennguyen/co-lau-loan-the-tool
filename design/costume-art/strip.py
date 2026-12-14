"""strip.py <key> <id>: mỗi động tác một hàng, các bước chồng nét mờ lên nhau + từng bước cạnh nhau (soi giật/lệch)."""
import sys
from PIL import Image, ImageDraw
from cmeta import *
from post import TPL
import os
SUB = os.environ.get('SUB', 'sheet')
key, nid = sys.argv[1], int(sys.argv[2]); sheet, _ = TPL[key]
mo = meta(sheet); io_ = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
mn = meta(nid, f'ai/{key}/{SUB}/out/{nid + 99}.meta.bytes'); in_ = Image.open(f'ai/{key}/{SUB}/out/{nid}.png').convert('RGBA')
CW, CH, OX, OY = 270, 270, 60, 90
def P(im, m, a, s):
    fi, dx, dy = m['acts'][a][s]; c = Image.new('RGBA', (CW, CH))
    c.alpha_composite(frame_img(im, m['frames'][fi]), (dx + OX, dy + OY)); return c
b = Image.new('RGBA', (CW * 13, CH * 10), (70, 74, 88, 255)); d = ImageDraw.Draw(b)
for a in range(10):
    for s in range(len(mo['acts'][a])):
        b.alpha_composite(P(io_, mo, a, s), (s * CW, a * CH)); b.alpha_composite(P(in_, mn, a, s), ((7 + s) * CW - 90, a * CH))
    d.line((0, a * CH + OY + 162 - 50, CW * 13, a * CH + OY + 162 - 50), fill=(255, 255, 0, 120))
    d.text((4, a * CH + 4), f'act {a}', fill='white')
b.save(f'ai/{key}/{SUB}/strip.png')
