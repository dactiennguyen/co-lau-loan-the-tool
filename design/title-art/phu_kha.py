"""phu_kha.py: PHÚ KHẢ ĐỊCH QUỐC, 76 ticks of 40 ms. The turtle-lid chest rattles and bursts open in a fan of light; five gems leap up and fly
one round around it, coins gush, then the gems drop back and the lid shuts."""
from pack import Title
from parts import *

N, CX, FOOT = 76, 150, 119
KEN = H.parents[1] / 'design/ui-art/ken/out/ken_01.png'


def build():
    t = Title((300, 212))
    g = Stage(t)
    things = objects(art('phu_kha_b'))
    chest = max(things, key=lambda p: p.width)
    gems = [p for p in things if p is not chest]
    half, full = objects(art('pk_open2'))
    WIDE = 118
    chest, half, full = (fit(p, width=WIDE, scale=S) for p in (chest, half, full))
    SQ = {'rest': (1, 1), 'in': (1.01, .985), 'low': (1.05, .93), 'up': (.96, 1.06)}
    shut = {n: g.put(chest, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    ajar = g.put(half, CX, FOOT, 'bottom')
    wide = {n: g.put(full, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}

    fans = [light(f) for f in objects(art('pk_rays2'), 6000)]                  # the two fans, without the loose sparkles
    fans = sorted(fans, key=lambda p: -p.width * p.height)[:2]
    foot = 80
    rays = {}
    for i, f in enumerate(fans):
        for n, (w, sq) in {'s': (150, .9), 'm': (232, .86), 'l': (286, .8), 'l2': (274, .86)}.items():
            rays[i, n] = g.put(fit(f, width=w, scale=S), CX, foot, 'bottom', .92, (1, sq))
    fade = [g.put(fit(fans[0], width=270, scale=S), CX, foot, 'bottom', a, (1, .84)) for a in (.6, .3)]

    PLACE = [(31, 119), (61, 110), (CX, 0), (239, 110), (269, 119)]
    lid = FOOT - chest.height / S
    PLACE[2] = (CX, lid - 9)
    order = [0, 1, 4, 2, 3]
    gems[2] = tone(gems[2], {(170, 250): (-168, 1.05, 1.15)}, house={})     # sapphire -> topaz and amethyst -> ruby: three stone colours, the same on both sides
    gems[3] = tone(gems[3], {(250, 320): (78, 1.1, 1.05)}, house={})
    stones = [[g.put(fit(gems[i], height=h, scale=S), CX, 100) for h in (27, 23, 25, 29, 31)] for i in order]
    ken = Image.open(KEN).convert('RGBA')
    small = [g.put(coin(ken, 16, a * 22.5, .34), CX, 100) for a in range(8)]
    tw = [g.put(twinkle(q), CX, 100) for q in (8, 14, 20, 13, 7)]

    big = Hopping(g.word('ĐỊCH QUỐC', 33, 'ngoc', CX, 190))
    low = Hopping(g.word('PHÚ KHẢ', 21, 'vang', CX, 133))
    LEVELS = (.25, .5, .75, 1)
    gold = [lv for _, lv in big.word.letters('nong', LEVELS)]
    HEAT = [4, 4, 4, 3, 3, 3, 2, 2, 2, 1, 1, 1]
    shine, shine2 = big.word.sweep(12), low.word.sweep(8, 20)

    UP, DOWN = 35, 63                                        # the gems fly between these ticks: exactly one round
    G = 1.0
    GUSH = [(36, -3.4, 10.5, 0), (36, 3.6, 10.2, 3), (38, -1.8, 11.6, 5), (38, 2.0, 11.4, 1), (40, -4.4, 9.8, 2), (41, 4.2, 10, 6),
            (43, -2.6, 11, 4), (44, 2.9, 10.8, 0), (46, -3.9, 9.6, 7), (47, 1.4, 11.2, 2)]

    for k in range(N):
        back, mid, front = [], [], []
        on = 36 <= k < 60
        if on:
            i = (k // 3) % 2
            n = {36: 's', 37: 'm'}.get(k, 'l' if k % 6 < 3 else 'l2')
            back.append(rays[i, n])
        elif k in (60, 61):
            back.append(fade[k - 60])
        for s, vx, v, ph in GUSH:
            age = k - s
            if 0 <= age and (y := 76 - v * age + G / 2 * age * age) < 150:
                back.append((small[(ph + age) % 8], vx * age, y - 100))
        if k < 26:
            box, dx, dy = shut['in' if 8 <= k < 18 else 'rest'], 0, 0
        elif k < 35:
            box = ajar if k in (28, 31, 32, 34) else shut['low' if k in (26, 33) else 'rest']
            dx, dy = (0, 1, -1, 2, -1, 1, -2, 0, 1)[k - 26], (0, -2, 0, 0, -3, 0, 0, 1, -3)[k - 26]
        elif k < 61:
            box = wide[{35: 'up', 36: 'up', 37: 'low', 38: 'low', 39: 'up'}.get(k, 'in' if k // 6 % 2 else 'rest')]
            dx, dy = 0, {35: -5, 36: -3}.get(k, 0)
        else:
            box = {61: ajar, 62: shut['low'], 63: shut['low'], 64: shut['up']}.get(k, shut['rest'])
            dx, dy = 0, {62: 2, 63: 1, 64: -2}.get(k, 0)
        body = (box, dx, dy)
        behind, before = [], []
        for j, ((x, y), st) in enumerate(zip(PLACE, stones)):
            start, land = UP + (0 if j == 2 else 1), DOWN + (j % 3)
            if k < start or k >= land:
                a = k - land
                h = {0: 0, 1: -5, 2: -7, 3: -5, 4: 0, 5: -2}.get(a, 0) if k >= land else 0
                if k < start:                                # they tremble with the chest
                    h = -(k % 2) * 2 if 29 <= k and j != 2 else dy if j == 2 else round(2.6 * math.sin(2 * math.pi * (k / 24 + j * .2))) if k < 24 else 0
                elif j == 2:
                    h += dy
                before.append((st[0], x - CX + (dx if j == 2 and k < start else 0), y - 100 + h))
                continue
            u = (k - start) / (land - start)
            th = math.pi * (1.15 - .425 * j) - 2 * math.pi * u
            ox, oy = CX + 120 * math.cos(th), 60 + 27 * math.sin(th)
            e = min(1, (k - start + 1) / 5, (land - k) / 5)
            e = e * e * (3 - 2 * e)
            px, py = x + (ox - x) * e, y + (oy - y) * e - 26 * math.sin(math.pi * e) * (1 if u < .5 else .3)
            near = math.sin(th) * e
            size = 1 if near < -.5 else 2 if near < 0 else 0 if near < .4 else 3 if near < .8 else 4
            (before if near > 0 or j == 2 and e < .9 else behind).append((st[size], px - CX, py - 100))
        mid += [*behind, body, *before]
        wave_ = lambda i, x: hop(k, 36 + round(abs(x - CX) / 26), (-2, -5, -4, -1, 2, 1, 0))
        heat = lambda i, x: [gold[i][HEAT[a] - 1]] if 0 <= (a := k - 37 - round(abs(x - CX) / 14)) < len(HEAT) else []
        front += big.draw(stir(k, 1, wave_), heat)
        front += low.draw(stir(k, 7, lambda i, x: hop(k, 36 + round(abs(x - CX) / 30), (-1, -3, -2, 1, 0))))
        if 58 <= k < 70:
            front.append(shine[k - 58])
        if 52 <= k < 60:
            front.append(shine2[k - 52])
        for x0, y0, s0 in ((36, 112, 2), (236, 104, 9), (CX, lid + 22, 15), (264, 113, 20), (108, 96, 69)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(13)
    return t


if __name__ == '__main__':
    run(build(), 'Phú Khả Địch Quốc', 9405)
