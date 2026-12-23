"""doc_co.py: ĐỘC CÔ CẦU BẠI, 72 ticks of 40 ms. Clouds drift around the sword master; the eyes flash, the sword leaves the back, one huge slash
cuts both lines of words in two, the halves slip apart and close again while the sword drops back into place."""
from pack import Title
from parts import *

N, CX, FOOT = 72, 150, 120


def build():
    t = Title((300, 208))
    g = Stage(t)
    sword, master, cloud = objects(art('doc_co_b'))
    m = fit(master, width=118, scale=S)
    SQ = {'rest': (1, 1), 'in': (1.01, .988), 'low': (1.03, .955), 'up': (.98, 1.03)}
    body = {n: g.put(m, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    cyan = lambda r, g_, b: (b > 225) & (g_ > 150) & (r < 170)
    eye = {n: [None] + eyes(g, m, CX, FOOT, 'bottom', cyan, (.3, .36, .7, .5), (50, 190, 255), [(.4, 1), (.8, 2), (1, 3.4)], q) for n, q in SQ.items()}
    LEAN = 50
    SX, SY = CX + 13, 58
    s = fit(sword, height=138, scale=S)
    ux, uy = math.sin(math.radians(LEAN)), -math.cos(math.radians(LEAN))
    tilted = s.rotate(-LEAN, Image.BICUBIC, expand=True)     # hilt to the upper right, point to the lower left
    back_ = g.put(tilted, SX, SY)
    ghosts = [g.put(tilted, SX, SY, alpha=a) for a in (.45, .2)]
    white = g.put(tint(tilted, (255, 255, 255), .7), SX, SY)
    clouds = [g.put(fit(p, width=w, scale=S), CX, y) for p, w, y in ((cloud, 70, 112), (ImageOps.mirror(cloud), 64, 108), (cloud, 46, 78), (ImageOps.mirror(cloud), 42, 72))]
    SPOT = [(-92, 1), (93, -1), (102, 1), (-103, -1)]

    slash = cells(art('dc_slash2'), 2, 2)
    z = 288 / slash[1][0].width
    cut = []
    for (p, ox, oy), al in zip(slash, (1, 1, 1, 1)):
        cut.append(g.put(fit(p, width=p.width * z, scale=S), CX + (ox - slash[1][1]) * z, 102 + (oy - slash[1][2]) * z, alpha=al))
    thin = g.put(fit(slash[1][0], width=288, scale=S), CX, 102, alpha=.5)

    big = g.word('CẦU BẠI', 34, 'xanh', CX, 191)
    small = g.word('ĐỘC CÔ', 21, 'bacxanh', CX, 127)
    two = [Hopping(small), Hopping(big)]
    side = lambda x, y: y < 158 + (x - CX) * .34             # the line of the cut, through both words
    parts = [w.halves(side) for w in (small, big)]
    LEVELS = (.3, .6, 1)
    flash = [[lv for _, lv in w.letters('trang', LEVELS)] for w in (small, big)]
    shine, shine2 = big.sweep(11), small.sweep(8, 20)
    tw = [g.put(twinkle(q), CX, 100) for q in (9, 16, 24, 16, 8)]

    for k in range(N):
        back, mid, front = [], [], []
        # clouds: slow drift, blown away by the slash, coming back
        blow = at(k, (36, 0), (40, 1), (46, .9), (62, 0))
        for i, (c, (x, d)) in enumerate(zip(clouds, SPOT)):
            drift = 5 * math.sin(2 * math.pi * (k / N + i * .27)) * d
            (back if i > 1 else mid).append((c, x + drift + (13 if x > 0 else -13) * blow, -5 * blow))
        # the sword on the back
        if k < 28 or k >= 60:
            back.append((back_, 0, 0))
        elif k < 34:
            out = {28: -3, 29: -4, 30: 6, 31: 22, 32: 44, 33: 66}[k]
            if k >= 31:
                back.append((ghosts[0], ux * (out - 18), uy * (out - 18)))
            if k < 33:
                back.append((back_, ux * out, uy * out))
        elif 55 <= k:
            out = {55: 62, 56: 46, 57: 27, 58: 4, 59: -3}[k]
            if out > 20:
                back.append((ghosts[0], ux * (out + 18), uy * (out + 18)))
            back.append((white if k == 58 else back_, ux * out, uy * out))
        # the master
        if k < 26:
            pose, dy, lv = ('in' if 8 <= k < 18 else 'rest'), 0, 1 if 6 <= k < 20 else 0
        elif k < 34:
            pose, dy, lv = ('low' if k > 27 else 'rest'), 1 if k > 27 else 0, 2 if k < 30 else 3
        elif k < 44:
            pose, dy, lv = 'up', (-5, -6, -5, -4, -3, -2, -2, -1, -1, 0)[k - 34], 3
        elif k < 58:
            pose, dy, lv = 'rest', 0, 2 if k < 50 else 1
        else:
            pose, dy, lv = ('low' if k in (58, 59) else 'rest'), {58: 3, 59: 2, 60: -1}.get(k, 0), 1 if k < 66 else 0
        mid.insert(0, (body[pose], 0, dy))
        if eye[pose][lv]:
            mid.insert(1, (eye[pose][lv], 0, dy))
        # words: cut in two, apart, and shut
        gap = at(k, (36, 0), (37, 1), (39, 5.5), (43, 6), (50, 5.5), (54, 0))
        for w, (a, b) in zip((small, big), parts):
            if round(gap) == 0:
                front += two[w is big].draw(stir(k, 1 if w is big else 7))
            else:
                front += [(b, -gap * .9, gap * .55), (a, gap * .9, -gap * .55)]
        if k in (54, 55, 56):
            front += [lv[(2, 1, 0)[k - 54]] for w in flash for lv in w]
        if 34 <= k < 42:
            front.append({34: cut[0], 35: cut[1], 36: cut[1], 37: cut[1], 38: cut[2], 39: cut[2], 40: cut[3], 41: cut[3]}[k])
        if 59 <= k < 70:
            front.append(shine[k - 59])
        if 62 <= k < 70:
            front.append(shine2[k - 62])
        for x0, y0, s0 in ((SX + ux * 60, SY + uy * 60, 27), (SX + ux * 60, SY + uy * 60, 58), (112, 34, 12)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(10)
    return t


if __name__ == '__main__':
    run(build(), 'Độc Cô Cầu Bại', 9403)
