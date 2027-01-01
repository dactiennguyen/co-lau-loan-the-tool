"""Ngọc Sư Gác Cổng, chạy trước mob_job.py build, trên lưới Codex vừa trả (codex_walk.png): khăn lưng ở vài bước đi ngả hồng, kéo về đỏ
của dáng đứng, giữ nếp sáng tối. Chạy một lần."""
from pathlib import Path

from PIL import Image

f = Path(__file__).resolve().parent / 'codex_walk.png'
im = Image.open(f).convert('RGB')
n, out = 0, []
for r, g, b in im.getdata():
    if r > 150 and abs(g - b) < 34 and .3 * r < min(g, b) and max(g, b) < .68 * r:
        n += 1
        g, b = (round(r * (.27 + (c / r - .3) * .35)) for c in (g, b))
    out.append((r, g, b))
im.putdata(out)
im.save(f)
print('khăn về đỏ', n)
