"""diet_quy.py: DIỆT QUỶ SƯ, 76 ticks of 40 ms. Talismans light up around the ghost, the sword rises and stabs down through it; the ghost
howls and breaks up into violet wisps, the talismans burn, then the wisps gather again."""
from pack import Title
from parts import *

N, CX, CHIN = 76, 150, 128


def build():
    t = Title((300, 192))
    g = Stage(t)
    sword = objects(art('diet_quy_a'))[0]
    ghost = cells(art('dq_ghost1'), 2, 2)
    z = 92 / ghost[0][0].width                               # sheet pixels per pixel of the Codex picture
    base = ghost[0][2] * z
    cy = CHIN - ghost[0][0].height * z / 2

    def face(i, q=(1, 1), alpha=1.0):
        p, ox, oy = ghost[i]
        foot = cy + oy * z - base + p.height * z / 2         # every face is drawn symmetric: its middle stays on the axis
        return g.put(fit(p, width=p.width * z, scale=S), CX, foot, 'bottom', alpha, q)
    calm = {n: face(0, q) for n, q in {'rest': (1, 1), 'in': (1.015, .98), 'low': (1.04, .95)}.items()}
    howl = {n: face(1, q) for n, q in {'hit': (1.12, .86), 'up': (.94, 1.07), 'rest': (1, 1)}.items()}
    gone = [face(2), face(2, alpha=.7)]
    back_ = [face(0, alpha=a) for a in (.35, .7)]
    yellow = lambda r, g_, b: (r > 190) & (g_ > 210) & (b < 120)
    p0 = fit(ghost[0][0], width=92, scale=S)
    eye = [None] + eyes(g, p0, CX, CHIN, 'bottom', yellow, (.15, .5, .85, .75), (190, 255, 40), [(.4, .9), (.8, 1.8)])
    wisps = [(x, y, p) for x, y, p in objects(art('dq_ghost1'), 600, places=True) if x + p.width / 2 > 768 and y + p.height / 2 > 512]
    wisps = [((x + p.width / 2 - 1152 - ghost[3][1]) * z, cy + (y + p.height / 2 - 768) * z - base,
              [g.put(fit(p, width=p.width * z * q, scale=S), CX, 100) for q in (1.1, 1, .88, .72, .52, .32)]) for x, y, p in wisps]

    SW = 122
    s = fit(sword, height=SW, scale=S)
    blade = g.put(s, CX, 100)
    hot = [g.put(tint(s, (255, 250, 255), v), CX, 100) for v in (.75, .45, .2)]
    ghostly = g.put(s, CX, 100, alpha=.4)

    violet = [(0, '2a0a52'), (.3, '7a1fd6'), (.55, 'c07bff'), (.8, 'f1ddff'), (1, 'ffffff')]
    burst = grid(art('cb_burst1'), 2, 2)
    flash = {k: g.put(recolour(fit(burst[i], width=w, scale=S), violet), CX, 96, squash=(1, q)) for k, i, w, q in
             ((33, 0, 150, 1), (34, 1, 222, .86), (35, 1, 250, .8), (36, 1, 236, .76))}
    paper = cells(art('dq_burn2'), 3, 2)
    zp = 25 / paper[0][0].width
    PLACE = [(30, 98, 12), (62, 84, 6), (238, 84, -6), (270, 98, -12)]
    cards = []
    for x, y, a in PLACE:                                    # the middle of cell one is the place; the flames grow from the same foot
        row = []
        for p, ox, oy in paper:
            ox, oy = (ox - paper[0][1]) * zp, (oy - paper[0][2]) * zp
            q = fit(p, width=p.width * zp, scale=S)
            row.append(g.put(q.rotate(a, Image.BICUBIC, expand=True), x + ox, y + oy))
        q = fit(paper[0][0], width=25, scale=S).rotate(a, Image.BICUBIC, expand=True)
        row += [g.put(q, x, y, alpha=v) for v in (.3, .65)]
        cards.append(row)
    tw = [g.put(twinkle(q), CX, 100) for q in (10, 18, 25, 17, 9)]

    LINE = 169
    big = Hopping(g.word('DIỆT QUỶ', 33, 'tim', 112, LINE))
    su = Hopping(g.word('SƯ', 33, 'vang', 249, LINE))
    LEVELS = (.2, .4, .6, .8, 1)
    cold = [lv for _, lv in big.word.letters('trang', LEVELS)]
    warm = [lv for _, lv in su.word.letters('nong', LEVELS)]
    HEAT = [5, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1]
    shine, shine2 = big.word.sweep(10), su.word.sweep(5, 24)

    for k in range(N):
        back, mid, front = [], [], []
        # sword: behind the ghost, up, down through it, then back to its place
        rest = 69
        if k < 24 or k >= 66:
            y = rest
        elif k < 33:
            y = at(k, (24, rest), (27, rest + 3), (31, rest - 22), (32, rest - 24))
        elif k < 56:
            y = {33: 78, 34: 84, 35: 82}.get(k, 83)
        else:
            y = at(k, (55, 83), (61, rest - 10), (65, rest))
        here = (blade, 0, y - 100)
        if k == 33:
            mid_sword = [(ghostly, 0, 62 - 100), (hot[0], 0, y - 100)]
        elif 34 <= k < 37:
            mid_sword = [(hot[k - 34], 0, y - 100)]
        else:
            mid_sword = [here]
        in_front = 33 <= k < 60
        if not in_front:
            back += mid_sword
        back.append(flash.get(k))
        # ghost
        if k < 24:
            bob = round(1.6 * math.sin(2 * math.pi * k / 24))
            lv = 1 if 6 <= k < 16 else 0
            mid += [(calm['in' if 5 <= k < 12 else 'rest'], 0, bob), eye[lv] and (eye[lv], 0, bob)]
        elif k < 33:
            dx = (1, -1)[k % 2] if k > 25 else 0             # it feels what is coming
            mid += [(calm['low' if k > 27 else 'rest'], dx, 0), (eye[2], dx, 0) if k <= 27 else None]
        elif k < 39:
            mid.append((howl[{33: 'hit', 34: 'hit', 35: 'up', 36: 'up'}.get(k, 'rest')], (3, -3, 2, -2, 1, -1)[k - 33], {33: 3, 34: 4, 35: -2}.get(k, 0)))
        elif k < 43:
            mid.append((gone[0 if k < 41 else 1], (2, -2)[k % 2], -(k - 39)))
        elif k < 51:
            i = k - 43
            mid += [(q[min(5, i * 6 // 8)], x * (1 + .1 * i), y - 100 - 1.5 * i - .25 * i * i) for x, y, q in wisps]
        elif 57 <= k < 63:
            i = 62 - k
            mid += [(q[min(5, i)], x * (1 + .12 * i), y - 100 + 1.5 * i) for x, y, q in wisps]
            if k >= 61:
                mid.append(back_[k - 61])
        elif k >= 63:
            bob = {63: 1, 64: -2}.get(k, round(1.6 * math.sin(2 * math.pi * (k - N) / 24) * at(k, (66, 0), (72, 1))))
            mid += [(calm[{63: 'low', 64: 'rest', 65: 'in'}.get(k, 'rest')], 0, bob), (eye[1], 0, bob) if 64 <= k < 70 else None]
        if in_front:
            mid += mid_sword
        # talismans
        for j, (row, sg) in enumerate(zip(cards, (-1, -1, 1, 1))):
            sway = round(2 * math.sin(2 * math.pi * ((k if k < 24 else k - N) / 24 + j * .25)) * (1 if k < 24 else at(k, (65, 0), (72, 1))))
            lit = 22 + 2 * (j if j < 2 else 3 - j)
            burn = 37 + 2 * (j if j < 2 else 3 - j)
            if k < lit:
                mid.append((row[0], 0, sway))
            elif k < 33:
                pull = at(k, (lit, 0), (31, 1))
                mid.append((row[1], -sg * 7 * pull, -3 * pull))
            elif k < burn:
                mid.append((row[1], sg * {33: 4, 34: 3}.get(k, 0) - sg * 4, -3))
            elif k < burn + 15:
                i = min(5, 2 + (k - burn) // 4)
                mid.append((row[i], -sg * 4, -3 - (3 if i == 5 else 0)))
            elif k >= burn + 24:
                a = k - burn - 24
                mid.append((row[6 + a // 2] if a < 4 else row[0], 0, {0: -6, 1: -4, 2: -2}.get(a, sway)))
        # words
        hit = lambda i, x: hop(k, 34 + round(abs(x - CX) / 40), (4, 3, -2, -3, -1, 1, 0))
        glow = lambda set_: lambda i, x: [set_[i][HEAT[a] - 1]] if 0 <= (a := k - 34 - round(abs(x - CX) / 18)) < len(HEAT) else []
        front += big.draw(stir(k, 1, hit), glow(cold)) + su.draw(stir(k, 1, hit), glow(warm))
        if 56 <= k < 66:
            front.append(shine[k - 56])
        if 65 <= k < 70:
            front.append(shine2[k - 65])
        if 46 <= k < 51:                                     # light runs down the blade once the ghost is gone
            front.append((tw[k - 46], 0, at(k, (46, 60), (50, 112)) - 100))
        t.tick(*back, *mid, *front)
    t.headroom(20)
    return t


if __name__ == '__main__':
    run(build(), 'Diệt Quỷ Sư', 9402)
