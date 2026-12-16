"""minh_chu.py: MINH CHỦ VÕ LÂM, 72 ticks of 40 ms. The dragon seal rises, hangs in the air and is stamped down on the words: violet waves roll out,
the crossed swords jump, the letters glow like fresh seal gold from the middle outwards and cool down."""
from pack import Title
from parts import *

N, CX, FOOT = 72, 150, 122


def build():
    t = Title((300, 206))
    g = Stage(t)
    things = objects(art('minh_chu_a'))
    seal = max(things, key=lambda p: p.width)
    sword, silk = sorted((p for p in things if p is not seal), key=lambda p: p.width)
    seal = fit(seal, width=86, scale=S)
    SQ = {'rest': (1, 1), 'in': (1.012, .988), 'flat': (1.09, .88), 'up': (.96, 1.045), 'long': (.95, 1.06)}
    body = {n: g.put(seal, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    white = g.put(tint(seal, (255, 240, 170), .55), CX, FOOT, 'bottom', squash=SQ['flat'])
    ghosts = [g.put(seal, CX, FOOT, 'bottom', alpha=a, squash=SQ['long']) for a in (.4, .2)]
    violet = lambda r, g_, b: (b > 120) & (g_ < 110) & (r > 70)
    gem = [None] + eyes(g, seal, CX, FOOT, 'bottom', violet, (.3, .5, .7, .85), (190, 90, 255), [(0, .5), (.25, 1.2), (.75, 2)], veil=.3)
    pale = lambda r, g_, b: (r > 225) & (g_ > 215) & (b > 150)
    face = seal.copy()                                       # without the nose, as pale as the eyes
    face.paste((0, 0, 0, 0), (round(.455 * seal.width), 0, round(.545 * seal.width), seal.height))
    eye = eyes(g, face, CX, FOOT, 'bottom', pale, (.365, .178, .635, .226), (200, 110, 255), [(1, 2)], spread=1.1)[0]

    LEAN = 50
    s = fit(sword, height=134, scale=S)
    ux, uy = math.sin(math.radians(LEAN)), -math.cos(math.radians(LEAN))
    blades = [g.put(s.rotate(-LEAN * sg, Image.BICUBIC, expand=True), CX + 34 * sg, 72) for sg in (1, -1)]
    hilt = (CX + 34 + ux * 44, 72 + uy * 44)
    silk = fit(silk, height=84, scale=S)
    ribbons = []
    for sg in (1, -1):
        row = []
        for i in range(8):
            w = wave(silk, 4.2, i / 8, foot='top', n=.9)
            row.append(g.put(w if sg > 0 else ImageOps.mirror(w), CX + sg * (hilt[0] - CX + 12), hilt[1] - 2, 'top'))
        ribbons.append(row)

    puff = cells(art('mc_stamp1'), 2, 2)
    waves = {}
    for k, (i, w, sq, al) in {34: (0, 168, 1.1, 1), 35: (0, 216, 1.2, 1), 36: (1, 236, 1.0, 1), 37: (1, 268, 1.02, 1), 38: (1, 286, 1.0, 1), 39: (1, 292, .96, 1),
                              40: (1, 296, .9, 1), 41: (2, 290, 1.25, 1), 42: (2, 294, 1.2, 1), 43: (2, 298, 1.15, 1), 44: (3, 294, 1.1, 1), 45: (3, 298, 1.1, 1), 46: (3, 300, 1.05, .6)}.items():
        waves[k] = g.put(fit(puff[i][0], width=w, scale=S), CX, 133, 'bottom', al, (1, sq))
    tw = [g.put(twinkle(q), CX, 100) for q in (9, 16, 24, 16, 8)]

    big = Hopping(g.word('MINH CHỦ', 34, 'tim', CX, 157))
    low = Hopping(g.word('VÕ LÂM', 21, 'ngoc', CX, 192))
    LEVELS = (.2, .4, .6, .8, 1)
    gold = [lv for _, lv in big.word.letters('nong', LEVELS)]
    gold2 = [lv for _, lv in low.word.letters('nong', LEVELS)]
    HEAT = [5, 5, 5, 5, 4, 4, 4, 3, 3, 3, 2, 2, 2, 1, 1, 1]
    shine, shine2 = big.word.sweep(11), low.word.sweep(8, 20)

    for k in range(N):
        back, mid, front = [], [], []
        jolt = {34: 2, 35: -5, 36: -7, 37: -6, 38: -3, 39: 0, 40: 2, 41: 1}.get(k, 0)
        spread = {35: 3, 36: 5, 37: 5, 38: 3, 39: 1}.get(k, 0)
        back += [(b, sg * spread, jolt) for b, sg in zip(blades, (1, -1))]
        f = k / 3 + (at(k, (34, 0), (58, 8)) if k >= 34 else 0)
        back += [(r[int(f + 3 * i) % 8], sg * spread, jolt) for i, (r, sg) in enumerate(zip(ribbons, (1, -1)))]
        back.append(waves.get(k))
        if k < 20 or k >= 46:
            pose, y, lv = 'in' if 7 <= k < 16 or 54 <= k < 62 else 'rest', 0, 1 if 5 <= k < 18 or 46 <= k < 56 else 0
        elif k < 34:
            y = {20: 1, 21: 2, 22: 1, 23: -5, 24: -14, 25: -22, 26: -27, 27: -30, 28: -32, 29: -32, 30: -33, 31: -34, 32: -30, 33: -12}[k]
            pose, lv = ('in' if k < 23 else 'long' if k in (24, 25, 33) else 'rest'), 1 if k < 25 else 2 if k < 28 else 3
        else:
            y = {34: 7, 35: 6, 36: -3, 37: -6, 38: -4, 39: 0, 40: 2}.get(k, 0)
            pose, lv = {34: 'flat', 35: 'flat', 36: 'up', 37: 'up'}.get(k, 'rest'), 3 if k < 40 else 2
        dx = (1, -1)[k % 2] if 28 <= k < 32 else 0
        if k == 33:
            mid += [(ghosts[1], 0, -30), (ghosts[0], 0, -21)]
        mid.append((white if k == 34 else body[pose], dx, y))
        if lv and k != 34 and pose in ('rest', 'in'):
            mid.append((gem[lv], dx, y))
            if lv >= 2:
                mid.append((eye, dx, y))
        push = lambda late: lambda i, x: hop(k, 34 + late + round(abs(x - CX) / 40), (5, 4, -3, -4, -1, 1, 0))
        glow = lambda set_, late: lambda i, x: [set_[i][HEAT[a] - 1]] if 0 <= (a := k - 34 - late - round(abs(x - CX) / 16)) < len(HEAT) else []
        front += big.draw(stir(k, 1, push(0)), glow(gold, 0))
        front += low.draw(stir(k, 7, push(1)), glow(gold2, 2))
        if 56 <= k < 67:
            front.append(shine[k - 56])
        if 61 <= k < 69:
            front.append(shine2[k - 61])
        for x0, y0, s0 in ((hilt[0] + 10, hilt[1] - 12, 4), (2 * CX - hilt[0] - 10, hilt[1] - 12, 12), (CX - 30, 74, 50), (CX + 32, 112, 64)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(24)
    return t


if __name__ == '__main__':
    run(build(), 'Minh Chủ Võ Lâm', 9409)
