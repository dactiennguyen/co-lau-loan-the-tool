"""handboard.py <weapon> <out> [zoom]: mỗi bước của 10 động tác: cải trang gốc 140200 + vũ khí | 3 bộ mới + vũ khí (vũ khí vẽ sau, như ô 4 của sqbh.a)."""
import sys
sys.path.insert(0, '../gear-art')
from PIL import Image, ImageDraw
from cmeta import meta as cmeta, SRC
import compose as C
W = int(sys.argv[1]); out = sys.argv[2]; Z = int(sys.argv[3]) if len(sys.argv) > 3 else 1
SETS = [(140200, None, None), (140700, 'ai/pirate_c_s/pose/out', 'p'), (140800, 'ai/ninja_c_s/pose/out', 'n'), (140900, 'ai/samurai_c_s/pose/out', 's')]
def load(n, d):
    m = cmeta(n, f'{d}/{n + 99}.meta.bytes' if d else None)
    im = Image.open(f'{d}/{n}.png' if d else SRC / f'{n}.dat.png').convert('RGBA'); return m, im
L = [load(n, d) for n, d, _ in SETS]
wf, wa, wimg, _ = C.meta(W)
M = 70; CWd, CHd = 168 + 2 * M, 162 + 2 * M
steps = [(a, s) for a in range(10) for s in range(len(L[0][0]['acts'][a]))]
board = Image.new('RGBA', (CWd * len(steps), CHd * len(SETS)), (70, 74, 88, 255))
d = ImageDraw.Draw(board)
for c, (a, s) in enumerate(steps):
    for r, (m, im) in enumerate(L):
        cell = Image.new('RGBA', (CWd, CHd))
        fi, dx, dy = m['acts'][a][s]; x, y, w, h = m['frames'][fi]
        if w: cell.alpha_composite(im.crop((x, y, x + w, y + h)), (dx + M, dy + M))
        st = wa[a][min(s, len(wa[a]) - 1)]; x, y, w, h = wf[st[0]]
        if w: cell.alpha_composite(wimg.crop((x, y, x + w, y + h)), (st[1] + M, st[2] + M))
        board.alpha_composite(cell, (c * CWd, r * CHd))
    d.text((c * CWd + 4, 2), f'{a}.{s}', fill='white')
board = board.resize((board.width // 2 * Z, board.height // 2 * Z), Image.LANCZOS if Z == 1 else Image.NEAREST)
board.save(out, dpi=(144, 144)); print(board.size)
