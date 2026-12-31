"""Tuyết Hồ, chạy trên lưới Codex đã khớp màu, trước khi dựng: tai trong ở lưới trận xanh -> kem như dáng đứng; ánh tím ở vệt chém,
chân sau -> xanh."""
import colorsys
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent


def key(p):
    return p[0] > 170 and p[1] < 110 and p[2] > 170


def blobs(pts, least):
    """chỉ giữ mảng liền từ `least` điểm: viền chân, viền đuôi có vài điểm cùng màu với tai"""
    left, keep = set(pts), []
    while left:
        todo = [left.pop()]
        comp = list(todo)
        while todo:
            x, y = todo.pop()
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q in left:
                    left.remove(q)
                    todo.append(q)
                    comp.append(q)
        keep += comp if len(comp) >= least else []
    return keep


for name in ('battle', 'walk'):
    im = Image.open(D / f'codex_{name}.png').convert('RGB')
    px, ear, violet = im.load(), {}, 0
    stand = im.width // 3, im.height // 2                   # ô 1 là dáng đứng, tai đã đúng
    for y in range(im.height):
        for x in range(im.width):
            p = px[x, y]
            if key(p):
                continue
            h, s, v = colorsys.rgb_to_hsv(*(c / 255 for c in p))
            if name == 'battle' and not (x < stand[0] and y < stand[1]) and .53 < h < .592 and s > .66 and .4 < v < .92:
                ear[x, y] = v
            elif .615 < h < .78 and s > .1:
                px[x, y] = tuple(round(c * 255) for c in colorsys.hsv_to_rgb(.615 + (h - .615) * .12, s, v))
                violet += 1
    done = blobs(ear, 120)
    for q in done:
        t = min(1, max(0, (ear[q] - .5) / .35))
        px[q] = tuple(round(a + (b - a) * t) for a, b in zip((205, 172, 150), (255, 240, 214)))
    im.save(D / f'codex_{name}.png')
    print(name, 'tai', len(done), 'tím', violet)
