"""real_gif.py: GIF cỡ thật trên ảnh điện thoại, 3 cải trang mới + bản gốc, lần lượt 10 động tác (1 điểm tấm = 1,08 điểm màn hình)."""
from PIL import Image, ImageDraw
from cmeta import *
P79 = '/Volumes/D/TEST/co-lau-loan-the/captures/arena-2026-12-05/p79.png'
SETS = [('goc', 140200, None), ('goc', 140300, None), ('pirate', 140700, 'ai/pirate_c_s/pose/out/'), ('ninja', 140800, 'ai/ninja_c_s/pose/out/'), ('samurai', 140900, 'ai/samurai_c_s/pose/out/')]
L = []
for lab, n, d in SETS:
    m = meta(n, d and f'{d}{n + 99}.meta.bytes'); im = Image.open(f'{d}{n}.png' if d else SRC / f'{n}.dat.png').convert('RGBA'); L.append((lab, m, im))
bg = Image.open(P79).convert('RGBA').crop((640, 380, 1840, 760)); GY = 675 - 380
NAMES = ['dung', 'chay', 'chem', 'act3', 'act4', 'act5', 'act6', 'act7', 'act8', 'act9']
out = []
for a in range(10):
    k = len(L[0][1]['acts'][a]); ticks = 18 if a in (0,) else max(k * 3, 9)
    for t in range(0, 2 * ticks, 2):
        b = bg.copy(); d = ImageDraw.Draw(b); x = 60
        for lab, m, im in L:
            s = (t // 3) % k if a else (0 if t % 18 < 10 else 1)
            fi, dx, dy = m['acts'][a][s]
            c = Image.new('RGBA', (300, 330)); c.alpha_composite(frame_img(im, m['frames'][fi]), (dx + 60, dy + 120))
            c = c.resize((round(300 * 1.08), round(330 * 1.08)), Image.LANCZOS)
            # chân động tác đứng ở y = 120 + 162 - ~10 trong khung chung
            b.alpha_composite(c, (x, GY - round(272 * 1.08))); d.text((x + 120, GY + 10), lab, fill='yellow'); x += 185
        d.text((10, 10), f'act {a} {NAMES[a]}', fill='white')
        out.append(b.convert('RGB'))
out[0].save('real.gif', save_all=True, append_images=out[1:], duration=80, loop=0)
print(len(out))
