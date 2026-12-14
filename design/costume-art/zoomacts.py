"""zoomacts.py <key> <id> <act[.step],...> <out> [x]: các khung đã đặt đúng chỗ (dx/dy của meta) cạnh nhau, phóng x lần NEAREST."""
import sys
from PIL import Image, ImageDraw
from cmeta import *
key, n, sel, out = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4]; Z = int(sys.argv[5]) if len(sys.argv) > 5 else 3
m = meta(n, f'ai/{key}/pose/out/{n + 99}.meta.bytes'); im = Image.open(f'ai/{key}/pose/out/{n}.png').convert('RGBA')
L = []
for t in sel.split(','):
    a, *s = t.split('.'); a = int(a)
    for s_ in ([int(s[0])] if s else range(len(m['acts'][a]))): L.append((a, s_))
CW, CH, OX, OY = 220, 250, 50, 70
b = Image.new('RGBA', (CW * len(L), CH), (70, 74, 88, 255)); d = ImageDraw.Draw(b)
for i, (a, s) in enumerate(L):
    fi, dx, dy = m['acts'][a][s]; b.alpha_composite(frame_img(im, m['frames'][fi]), (i * CW + OX + dx, OY + dy))
    d.text((i * CW + 3, 3), f'{a}.{s}', fill='white')
d.line((0, OY + 162, b.width, OY + 162), fill=(255, 255, 0, 255))
b.resize((b.width * Z, b.height * Z), Image.NEAREST).save(out)
