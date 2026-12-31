"""Tuyết Nhân, chạy sau khi dựng: tư thế cào Codex vẽ bóng nâu đỏ nên cắt ra mép vụn -> bỏ bóng đó, đặt elip mềm cỡ bằng bóng của
tư thế lao ngay trước nó ra sau hình. Viền chân ngả lam nên không đụng tới."""
import sys
from collections import Counter
from pathlib import Path

from PIL import Image, ImageDraw

D = Path(__file__).resolve().parent
sys.path.insert(0, str(D.parents[1]))
import mob_sheets as M  # noqa: E402

SHADOW, N, DASH, CLAW = (35, 18, 28), 102220, 3, 4
M.MOBS = D / 'out'
im, fx = M.load(N, False)
im = im.convert('RGBA')


def frame(i):
    x, y, w, h = fx['frames'][i]
    f = im.crop((x, y, x + w, y + h))
    p = f.load()
    zone = [(u, v) for v in range(h * 8 // 10, h) for u in range(w) if p[u, v][3]]
    return f, p, [q for q in zone if p[q][:3] == SHADOW], zone


_, _, ink, _ = frame(DASH)
wide, high = max(q[0] for q in ink) - min(q[0] for q in ink) + 1, max(q[1] for q in ink) - min(q[1] for q in ink) + 1
f, p, ink, zone = frame(CLAW)
right, bottom = max(q[0] for q in ink) + 1, max(q[1] for q in ink) + 1
rows = Counter(q[1] for q in ink)
top = min(y for y, n in rows.items() if n > 30) - 3         # trên mức này là viền vàng của vạt khăn, không phải bóng
for q in zone:
    r, g, b, a = p[q]
    if q[1] < top:
        continue
    if (r, g, b) == SHADOW or max(r, g, b) < 100 and r > b + 3 and r > g + 10:
        p[q] = (0, 0, 0, 0)
m = Image.new('L', (f.width * 8, f.height * 8), 0)
ImageDraw.Draw(m).ellipse(((right - wide) * 8, (bottom - high) * 8, right * 8 - 1, bottom * 8 - 1), fill=255)
s = Image.new('RGBA', f.size, (*SHADOW, 255))
s.putalpha(m.resize(f.size, Image.BOX))
im.paste(Image.alpha_composite(s, f), fx['frames'][CLAW][:2])
im.save(D / 'out' / f'{N}.png')
print('đặt lại bóng tư thế cào', wide, high)
