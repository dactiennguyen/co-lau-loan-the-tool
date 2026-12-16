"""dai_gia.py: ĐẠI GIA ANH HÙNG, 72 ticks of 40 ms. The golden dragon holds the Ken coin; the coin spins up, coins gush out from behind,
rain down behind the words and make the letters hop, then the coin stops with a flash."""
from pack import Title
from parts import *

N = 72
KEN = H.parents[1] / 'design/ui-art/ken/out/ken_01.png'


def build():
    t = Title((300, 206))
    g = Stage(t)
    ring, heap = objects(art('dai_gia_b'))
    ken = Image.open(KEN).convert('RGBA')
    ring = fit(ring, height=120, scale=S)
    CX, FOOT = 150, 130
    cy = FOOT - 120 * (1 - .588)                             # the middle of the hole
    body = {n: g.put(ring, CX, FOOT, 'bottom', squash=q) for n, q in
            {'rest': (1, 1), 'in': (1.012, .985), 'low': (1.03, .955), 'up': (.975, 1.035)}.items()}
    pale = lambda r, g_, b: (r > 235) & (g_ > 220) & (b > 150)
    eye = [None] + eyes(g, ring, CX, FOOT, 'bottom', pale, (.38, .19, .62, .28), (255, 120, 20), [(.5, .9), (.8, 1.8), (1, 2.8)])
    turns = [g.put(coin(ken, 57, a * 15), CX, cy) for a in range(12)]
    white = [g.put(tint(coin(ken, 57, 0), (255, 255, 235), v), CX, cy) for v in (.75, .4)]
    heaps = [g.put(fit(p, width=66, scale=S), x, 127, 'bottom') for p, x in ((heap, 56), (ImageOps.mirror(heap), 244))]
    small = [[g.put(coin(ken, z, a * 22.5, .34), 150, 100) for a in range(8)] for z in (19, 15)]
    tw = [g.put(twinkle(z), 150, 100) for z in (8, 14, 19, 13, 7)]

    big = Hopping(g.word('ĐẠI GIA', 34, 'vang', 150, 154))
    low = Hopping(g.word('ANH HÙNG', 21, 'do', 150, 191))
    shine, shine2 = big.word.sweep(12), low.word.sweep(9, 20)

    # coins: start tick, speed sideways and up, size, start phase
    G = .95
    GUSH = [(31, -2.2, 11.2, 0, 0), (31, 3.1, 10.8, 1, 3), (32, -4.2, 10.2, 1, 5), (33, 4.6, 10.4, 0, 1), (33, -1.3, 12, 1, 2), (34, 1.7, 11.8, 0, 6),
            (35, -3.3, 11.2, 0, 4), (36, 3.7, 11, 1, 0), (37, -4.7, 10, 0, 2), (37, 2.5, 11.6, 1, 7), (38, -1.8, 11.4, 1, 1), (38, 4.3, 10.4, 0, 5),
            (39, -3.8, 10.2, 1, 3), (39, 1.2, 10.8, 0, 6)]
    LAND = [(s + round((v + math.sqrt(v * v + 2 * G * 56)) / G), 150 + vx * (v + math.sqrt(v * v + 2 * G * 56)) / G) for s, vx, v, _, _ in GUSH]

    # spin of the coin: twelve pictures of 15 degrees make half a turn, and both faces look alike
    speed = [0] * 22 + [.2, .5, .8, 1.2, 1.6, 2, 2.4, 2.8, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 2.8, 2.6, 2.4, 2.1, 1.8, 1.5, 1.2, .9, .7, .5, .3]
    total = sum(speed)
    k_ = 12 * round(total / 12) / total                      # whole half turns: it stops facing the viewer
    place = [sum(speed[:i]) * k_ for i in range(N + 1)]

    for k in range(N):
        back, front = [], []
        bob = round(1.2 * math.sin(2 * math.pi * k / 36))
        pose, dy = 'rest' if bob < 1 else 'in', 0
        if 24 <= k < 31:
            pose, dy = 'low', 0
        elif 31 <= k < 35:
            pose, dy = 'up', (-4, -5, -4, -2)[k - 31]
        elif 35 <= k < 46:
            pose, dy = ('rest', 'up')[k // 2 % 2], -1
        for s, vx, v, z, ph in GUSH:
            age = k - s
            if 0 <= age and (y := cy - v * age + G / 2 * age * age) < 146 and math.hypot(vx * age, y - cy) > 38:   # not through the hole of the ring
                back.append((small[z][(ph + age) % 8], vx * age, y - 100))
        lv = 3 if 31 <= k < 44 else 2 if 24 <= k < 50 else 1 if 10 <= k < 54 else 0
        mid = [(turns[round(place[k]) % 12], 0, dy), (body[pose], 0, dy), eye[lv] and (eye[lv], 0, dy + (-3 if pose == 'up' else 3 if pose == 'low' else 0))]
        stop = 51
        if k in (stop, stop + 1):
            mid.insert(1, (white[k - stop], 0, dy))
        jump = [hop(k, s, (-2, -4, -3, -1, 1, 0)) if 31 <= k < 48 else 0 for s in (33, 35)]
        back += [(heaps[0], 0, jump[0]), (heaps[1], 0, jump[1])]
        for x0, y0, s in ((128, cy - 20, 4), (64, 100, 14), (236, 104, 20), (172, cy + 16, 52), (126, cy - 22, 54), (62, 96, 58), (240, 98, 61)):
            if 0 <= k - s < 5:
                mid.append((tw[k - s], x0 - 150, y0 - 100))
        hits = lambda i, x: min([hop(k, s + 1, (-2, -4, -3, -1, 1, 0)) for s, lx in LAND if abs(lx - x) < 17] or [0], key=lambda v: -abs(v))
        front += big.draw(stir(k, 1, hits))
        if 53 <= k < 65:
            front.append(shine[k - 53])
        front += low.draw(stir(k, 6, lambda i, x: hop(k, 33 + i, (-1, -3, -2, 0, 1, 0))))
        if 60 <= k < 69:
            front.append(shine2[k - 60])
        t.tick(*back, *mid, *front)
    t.headroom(10)
    return t


if __name__ == '__main__':
    run(build(), 'Đại Gia Anh Hùng', 9404)
