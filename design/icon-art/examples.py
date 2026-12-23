"""examples.png: every family, 4 originals next to the 3 trial icons of jobs/thu_*.json (best run), at 2x without smoothing.
python3.13 examples.py   (needs out/thu_*, so run prep, run.sh and cut for those jobs first)"""
from PIL import Image, ImageDraw
from families import F
from icon import FONT, HERE, original
from title import badge

OUT = HERE / 'out'
TITLES = [('lua', ['SÁT', 'THẦN']), ('vang', ['ĐỆ NHẤT', 'KIẾM']), ('bac', ['THỢ', 'RÈN'])]
B = Image.new('RGB', (2 * 7 * 200 + 60, 9 * 226 + 10), (70, 92, 84))
dr = ImageDraw.Draw(B)
for k, f in enumerate(F):
    runs = sorted(p.name for p in (OUT / f'thu_{f}').glob('[0-9]_1.png'))
    new = [Image.open(OUT / f'thu_{f}' / f'{runs[-1][0]}_{i}.png').convert('RGBA') for i in (1, 2, 3)]
    if f == 'danhhieu':     # the emblems with their words, as they go into the game
        new = [badge(c, w, e).convert('RGBA') for e, (c, w) in zip(new, TITLES)]
    x0, y0 = k % 2 * 1430 + 10, k // 2 * 226 + 4
    dr.text((x0, y0), f'{f}: 4 gốc | 3 mới', fill=(255, 224, 140), font=FONT(18))
    for i, im in enumerate([original(r) for r in F[f]['refs'][:4]] + new):
        z = max(1, 192 // max(im.size))
        im = im.resize((im.width * z, im.height * z), Image.NEAREST)
        B.paste(im, (x0 + i * 200 + (192 - im.width) // 2 + (14 if i > 3 else 0), y0 + 26 + (192 - im.height) // 2), im)
B.save(HERE / 'examples.png', dpi=(144, 144))
