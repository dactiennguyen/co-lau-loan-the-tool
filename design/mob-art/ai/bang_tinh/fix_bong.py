"""Băng Tinh, chạy sau khi dựng: vài khung lượn còn bóng của khuôn (đen, mép bậc thang) -> vẽ lại elip mềm đúng màu bóng."""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

SHADOW, N, HIGH = (35, 18, 28), 102230, 9
M.MOBS = D / 'out'
im, fx = M.load(N, False)
im = im.convert('RGBA')
done = 0
for x0, y0, w, h in fx['frames']:
    f = im.crop((x0, y0, x0 + w, y0 + h))
    p = f.load()
    dark = {(x, y) for y in range(h * 2 // 3, h) for x in range(w) if p[x, y][3] and max(p[x, y][:3]) < 34 and p[x, y][:3] != SHADOW}
    row = max((sum((x, y) in dark for x in range(w)) for y in range(h - 14, h)), default=0)
    if row < 40:
        continue                                            # bóng khung này đã đúng màu
    low = [q for q in dark if q[1] >= h - 14]
    a, b, bot = min(q[0] for q in low), max(q[0] for q in low) + 1, h
    for y in range(h - 14, h):                              # xoá bóng cũ kể cả mép mờ; thân bay cao hơn dải này
        for x in range(max(0, a - 3), min(w, b + 3)):
            if max(p[x, y][:3]) < 60:
                p[x, y] = (0, 0, 0, 0)
    m = Image.new('L', (w * 8, h * 8), 0)
    ImageDraw.Draw(m).ellipse((a * 8, (bot - HIGH) * 8, b * 8 - 1, bot * 8 - 1), fill=255)
    m = m.resize((w, h), Image.BOX)
    s = Image.new('RGBA', (w, h), (*SHADOW, 255))
    s.putalpha(m)
    im.paste(Image.alpha_composite(s, f), (x0, y0))
    done += 1
im.save(D / 'out' / f'{N}.png')
print('vẽ lại bóng', done, 'khung')
