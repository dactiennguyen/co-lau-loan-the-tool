"""gripcheck.py <out.png> [vũ khí]: phóng to chỗ nắm tay của mọi động tác (cải trang gốc 140200 | 3 bộ mới, vũ khí vẽ đè như trong game)
và in % màu da nằm trong vòng 7 điểm quanh tâm khe cán. Bộ mới thấp hơn hẳn gốc = tay không nắm cán: vẽ lại bằng redo_pose.py."""
import sys
sys.path.insert(0, '../gear-art')
from PIL import Image, ImageDraw
from cmeta import meta, SRC, frame_img
from redo_pose import TARGET, RUN_GRIP
import compose as C
GRIP = {0: (122, 124), 1: (122, 120), 9: (41, 130), **{f: t['grip'] for f, t in TARGET.items()}, **RUN_GRIP}
L = [(140200, None), (140700, 'pirate'), (140800, 'ninja'), (140900, 'samurai')]
def ld(n, k):
    d = f'ai/{k}_c_s/pose/out' if k else None
    return meta(n, f'{d}/{n + 99}.meta.bytes' if d else None), Image.open(f'{d}/{n}.png' if d else SRC / f'{n}.dat.png').convert('RGBA')
def skin(p): return p[3] > 200 and p[0] > 215 and 140 < p[1] < 235 and 100 < p[2] < 215 and p[0] - p[2] > 25
D = [ld(*x) for x in L]; wf, wa, wi, _ = C.meta(int(sys.argv[2]) if len(sys.argv) > 2 else 89900)
steps = [(a, s) for a in range(10) if a != 5 for s in range(len(D[0][0]['acts'][a]))]
Z, R, COLS = 4, 26, 12; rows = -(-len(steps) // COLS); T = 2 * R * Z
b = Image.new('RGB', (COLS * T, rows * 4 * T), (70, 74, 88)); dr = ImageDraw.Draw(b)
for i, (a, s) in enumerate(steps):
    v = []
    for r, (m, im) in enumerate(D):
        fi, dx, dy = m['acts'][a][s]; gx, gy = GRIP[fi]; t = Image.new('RGBA', (400, 400))
        t.alpha_composite(frame_img(im, m['frames'][fi]), (dx + 110, dy + 110))
        px = t.load(); n = k = 0
        for u in range(-7, 8):
            for w in range(-7, 8):
                if u * u + w * w <= 49: n += 1; k += skin(px[round(gx) + 110 + u, round(gy) + 110 + w])
        v.append(round(100 * k / n))
        st = wa[a][min(s, len(wa[a]) - 1)]; x, y, w, h = wf[st[0]]
        if w: t.alpha_composite(wi.crop((x, y, x + w, y + h)), (st[1] + 110, st[2] + 110))
        c = Image.new('RGBA', (2 * R, 2 * R), (70, 74, 88, 255)); c.alpha_composite(t.crop((round(gx) + 110 - R, round(gy) + 110 - R, round(gx) + 110 + R, round(gy) + 110 + R)))
        b.paste(c.convert('RGB').resize((T, T), 0), (i % COLS * T, (i // COLS * 4 + r) * T))
    dr.text((i % COLS * T + 4, i // COLS * 4 * T + 2), f'{a}.{s} {v}', fill='white'); print(f'{a}.{s} fi{fi} goc {v[0]:3d} | hai tac {v[1]:3d} ninja {v[2]:3d} samurai {v[3]:3d}')
b.save(sys.argv[1])
