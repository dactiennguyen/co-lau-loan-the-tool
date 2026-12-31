"""chinh_mau.py: kéo lưới trận và lưới đi về màu dáng đứng (giáp bớt tím than, da bớt hồng, mũi giày be -> thép).
Chạy một lần trên codex_battle.png / codex_walk.png Codex vừa trả (sau match_stand, trước mob_job build)."""
import colorsys
import json
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent


def ramp(v, a, b):
    return min(1.0, max(0.0, (v - a) / (b - a)))


def fix(name, blue_s, skin_h, skin_s, toes):
    path = HERE / f'codex_{name}.png'
    im = Image.open(path).convert('RGB')
    w, px, memo = im.width, im.load(), {}
    for y in range(im.height):
        for x in range(w):
            p = px[x, y]
            if p[0] > 200 and p[2] > 200 and p[1] < 60:
                continue
            toe = any(abs(x - cx) < 85 and -42 < y - cy < 12 for cx, cy in toes)
            if (p, toe) not in memo:
                h, s, v = colorsys.rgb_to_hsv(*[c / 255 for c in p])
                h *= 360
                if 200 < h < 262:
                    k = (1 - ramp(v, .68, .8)) * (1 - ramp(s, .62, .72))
                    h, s = h + (212 - h) * .7 * k, s * (1 - (1 - blue_s) * k)
                elif (h < 60 or h > 335) and toe and v > .4:
                    k = 1 - ramp(s, .28, .4)
                    h, s, v = (211 if k > .5 else h), s * (1 - .3 * k), v * (1 - .3 * k)
                elif 4 < h < 40 and v > .6:
                    k = ramp(s, .05, .12) * (1 - ramp(s, .42, .55))
                    h, s = h + skin_h * k, s * (1 + (skin_s - 1) * k)
                memo[p, toe] = tuple(round(c * 255) for c in colorsys.hsv_to_rgb((h % 360) / 360, min(1, s), min(1, v)))
            px[x, y] = memo[p, toe]
    im.save(path)


spans = json.load(open(HERE / 'shadow_span.json'))
fix('battle', .8, 9, 1.15, [])
fix('walk', .85, 4, 1.2, [v[:2] for v in spans['walk'].values()])
