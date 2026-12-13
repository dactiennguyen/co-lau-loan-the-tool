"""anim.py <key> <new_id>: GIF 10 động tác (gốc trên, mới dưới) + bảng 27 khung, theo nhịp tick 40 ms."""
import sys
from PIL import Image, ImageDraw
from cmeta import *
from post import TPL
import os
SUB = os.environ.get('SUB', 'sheet')
key, nid = sys.argv[1], int(sys.argv[2])
sheet, _ = TPL[key]
mo = meta(sheet); io_ = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
mn = meta(nid, f'ai/{key}/{SUB}/out/{nid + 99}.meta.bytes'); in_ = Image.open(f'ai/{key}/{SUB}/out/{nid}.png').convert('RGBA')
def P(im, m, a, s, OX=50, OY=90):
    fi, dx, dy = m['acts'][a][s]; c = Image.new('RGBA', (CWW, CHH))
    if m['frames'][fi][2]: c.alpha_composite(frame_img(im, m['frames'][fi]), (dx + OX, dy + OY))
    return c
CWW, CHH = 290, 280
TICKS = 3  # 3 tick mỗi bước cho dễ xem
N = 36; frames = []
for t in range(N):
    b = Image.new('RGBA', (CWW * 10, CHH * 2), (70, 74, 88, 255)); d = ImageDraw.Draw(b)
    for a in range(10):
        s = (t // TICKS) % len(mo['acts'][a])
        b.alpha_composite(P(io_, mo, a, s), (a * CWW, 0))
        b.alpha_composite(P(in_, mn, a, s), (a * CWW, CHH))
        d.text((a * CWW + 4, 4), f'act {a}', fill='white')
    frames.append(b.convert('RGB'))
frames[0].save(f'ai/{key}/{SUB}/anim.gif', save_all=True, append_images=frames[1:], duration=120, loop=0)
# bảng khung: hàng gốc / mới, x2
cols = 27; b = Image.new('RGBA', (cols * 150, 2 * 230), (70, 74, 88, 255))
for i in range(cols):
    for r, (m, im) in enumerate(((mo, io_), (mn, in_))):
        f = frame_img(im, m['frames'][i]); b.alpha_composite(f, (i * 150 + (150 - f.width) // 2, r * 230 + 10))
b.save(f'ai/{key}/{SUB}/frames.png')
