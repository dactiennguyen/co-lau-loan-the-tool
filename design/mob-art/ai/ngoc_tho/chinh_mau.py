"""Ngọc Thố Thiên Tướng, chạy trước mob_job.py build, trên lưới Codex vừa trả (codex_battle.png, codex_walk.png): lông ở lưới ngả tím nên bị
coi là nền magenta, tai thành sọc. Kéo về hồng phấn của dáng đứng, giữ sáng tối. Chạy lại không đổi gì thêm."""
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent
for g in ('battle', 'walk'):
    f = D / f'codex_{g}.png'
    im = Image.open(f).convert('RGB')
    n, out = 0, []
    for p in im.getdata():
        r, v, b = p
        key = r > 170 and v < 110 and b > 170
        if not key and v > 60 and r > 130 and r > 1.12 * v and b > v + .22 * (r - v) and b < r:
            n += 1
            s = (r - v) / r
            if r > 200 and s > .38:                          # lòng tai rực hơn dáng đứng
                v = round(r * (1 - .38 - (s - .38) * .3))
            p = (r, v, round(v + .2 * (r - v)))
        out.append(p)
    im.putdata(out)
    im.save(f)
    print(g, 'về hồng phấn', n)
