"""tho_san.py: THỢ SĂN MA THÚ, 74 ticks of 40 ms. The bow over the beast skull is drawn and shot straight up in a burst of green wind; four arrows
come down again beside the words and make the letters hop, then a new arrow slides onto the string."""
from pack import Title
from parts import *

N, CX, CHIN = 74, 150, 121


def build():
    t = Title((300, 208))
    g = Stage(t)
    things = objects(art('tho_san_a'))
    arrow = max(things, key=lambda p: p.height)
    bow, skull = sorted((p for p in things if p is not arrow), key=lambda p: p.height)
    skull = fit(skull, width=104, scale=S)
    bow = fit(ImageOps.flip(bow), width=212, scale=S)        # tips down: it shoots upwards
    GRIP = 30                                                # top of the bow
    green = lambda r, g_, b: (g_ > 130) & (r < 120) & (b < 120)
    SQ = {'rest': (1, 1), 'in': (1.01, .985), 'low': (1.04, .94), 'up': (.96, 1.05)}
    bone = {n: g.put(skull, CX, CHIN, 'bottom', squash=q) for n, q in SQ.items()}
    eye = {n: [None] + eyes(g, skull, CX, CHIN, 'bottom', green, (.3, .38, .7, .65), (70, 255, 90), [(.4, 1), (.8, 2.1), (1, 3.4)], q) for n, q in SQ.items()}

    # bow and string: nine stages of drawing it; -1 is the string swinging past its place
    stages = {}
    for d in range(-1, 9):
        sq = (1 - .011 * max(d, 0), 1 + .05 * max(d, 0))
        wood = g.put(bow, CX, GRIP, 'top', squash=sq)
        tip = (106 * sq[0] - 5, GRIP + bow.height / S * sq[1] - 5)
        nock = tip[1] + 1 + 3.0 * d
        o = Image.new('RGBA', (300 * S, 206 * S))
        pen = ImageDraw.Draw(o)
        pts = [((CX - tip[0]) * S, tip[1] * S), (CX * S, nock * S), ((CX + tip[0]) * S, tip[1] * S)]
        pen.line(pts, fill=(20, 40, 14, 255), width=round(3.4 * S), joint='curve')
        pen.line(pts, fill=(226, 255, 190, 255), width=round(1.5 * S), joint='curve')
        o.paste((0, 0, 0, 0), (0, 118 * S, o.width, o.height))   # behind the small line of words, not below it
        stages[d] = wood, g.small(o), nock
    LONG = 82
    a0 = fit(arrow, height=LONG, scale=S)

    def shaft(y):
        """The arrow with its middle at y; what would hang below the small line of words is cut off."""
        keep = min(LONG, 118 - (y - LONG / 2))
        return g.put(a0.crop((0, 0, a0.width, round(keep * S))), CX, 100 - LONG / 2, 'top')
    blur = [g.put(a0, CX, 100, alpha=v) for v in (.5, .25)]
    down = fit(arrow, height=66, scale=S)
    FALL = [(62, 112, 176, 43), (240, 110, 184, 45), (33, 120, 171, 47), (268, 119, 189, 49)]
    fallen = []
    for x, y, a, _ in FALL:
        p = down.rotate(a, Image.BICUBIC, expand=True)
        fallen.append([g.put(p, CX, 100, alpha=v) for v in (1, .7, .4, .18)])

    wind = cells(art('ts_leaf1'), 2, 2)
    z = 124 / wind[1][0].height
    gust = {}
    for k, (i, q, al) in {36: (0, 1.1, 1), 37: (0, 1.45, 1), 38: (1, .95, 1), 39: (1, 1.08, 1), 40: (1, 1.12, 1), 41: (2, 1.12, 1), 42: (2, 1.2, 1),
                          43: (2, 1.26, .9)}.items():
        p = wind[i][0]
        gust[k] = g.put(fit(p, width=p.width * z * q * 1.35, scale=S), CX, 124 - (k - 36), 'bottom', al, (1.05, .68))
    leaves = [p for p in objects(art('ts_leaf1'), 600) if 1.05 < p.width / p.height < 2.2 and p.width < 130]
    leaf = [[g.put(fit(leaves[j % len(leaves)], width=17, scale=S).rotate(j * 50 + r * 45, Image.BICUBIC, expand=True), CX, 100) for r in range(4)] for j in range(4)]
    LEAVES = [(40, -66, -4.2, -1.8, 0), (40, 64, 4.3, -2.0, 1), (41, -50, -2.6, -3.4, 2), (41, 48, 2.8, -3.3, 3), (42, -74, -3.4, -.6, 1), (42, 76, 3.2, -.8, 0)]
    tw = [g.put(twinkle(q), CX, 100) for q in (9, 16, 23, 15, 8)]

    big = Hopping(g.word('MA THÚ', 35, 'la', CX, 191))
    low = Hopping(g.word('THỢ SĂN', 21, 'xuong', CX, 135))
    LEVELS = (.3, .6, .9)
    hot = [lv for _, lv in big.word.letters('trang', LEVELS)]
    HEAT = [3, 3, 2, 2, 1, 1]
    shine, shine2 = big.word.sweep(11), low.word.sweep(8, 20)

    for k in range(N):
        back, mid, front = [], [], []
        if k < 20 or k >= 62:
            d = 0
        elif k < 36:
            d = round(8 * math.sin(math.pi / 2 * min(1, (k - 19) / 12)))
        else:
            d = (-1, 0, -1, 0)[k - 36] if k < 40 else 0
        tremble = (0, 1, 0, -1)[k % 4] if 31 <= k < 36 else 0
        wood, string, nock = stages[d]
        kick = {36: -6, 37: -8, 38: -5, 39: -2, 40: 1}.get(k, 0)
        home = nock + 6 - LONG / 2                           # the feathers sit on the string
        back.append(gust.get(k))
        back += [(string, 0, kick), (wood, 0, kick)]
        if k < 36 or k >= 60:
            up = {60: 30, 61: 21, 62: 13, 63: 6, 64: 2, 65: -2, 66: -1}.get(k, 0)
            back.append((shaft(home + up), tremble, home + up - 100))
        elif k == 36:
            back += [(blur[1], 0, home + 8 - 100), (blur[0], 0, home - 14 - 100), (shaft(home - 34), 0, home - 34 - 100)]
        elif k == 37:
            back += [(blur[1], 0, home - 34 - 100), (blur[0], 0, home - 50 - 100)]
        # skull
        if k < 20 or k >= 50:
            pose, dy, lv = 'in' if 7 <= k < 16 else 'rest', 0, 1 if 5 <= k < 17 or 50 <= k < 60 else 0
        elif k < 36:
            pose, dy, lv = 'low' if k > 23 else 'rest', 1 if k > 23 else 0, 1 if k < 26 else 2 if k < 32 else 3
        else:
            pose, dy, lv = ('up' if k < 40 else 'low' if k < 42 else 'rest'), (-6, -8, -6, -3, 0, 2, 1)[k - 36] if k < 43 else 0, 3 if k < 44 else 2
        mid += [(bone[pose], tremble, dy), eye[pose][lv] and (eye[pose][lv], tremble, dy)]
        for s, x, vx, vy, j in LEAVES:
            age = k - s
            if 0 <= age < 17:
                mid.append((leaf[j][age // 2 % 4], x + vx * age * (1 - age / 60), 84 + vy * age + .17 * age * age + 3 * math.sin(age * .7) - 100))
        for s, y, j in ((64, 64, 0), (71, 90, 2), (7, 50, 1)):  # calm: leaves drift past, one in front of the bow, two behind the skull
            age = (k - s) % N
            if age < 26:
                (mid if j == 1 else back).append((leaf[j][age // 4 % 4], -128 + 10 * age, y + 9 * math.sin(age * .32 + j) + .5 * age - 100))
        # arrows coming down
        for (x, y, _, s), p in zip(FALL, fallen):
            age = k - s
            if -2 <= age < 0:
                mid.append((p[1 if age == -1 else 2], x - CX, y - 100 - 46 * -age))
            elif 0 <= age and k < 62:
                mid.append((p[0], x - CX + (2, -2, 1, -1, 0)[min(age, 4)], y - 100 + (3 if age == 0 else 0)))
            elif 62 <= k < 65:
                mid.append((p[k - 61], x - CX, y - 100))
        hits = lambda i, x: min([hop(k, s + round(abs(x - ax) / 45), (2, 4, -2, -3, -1, 1, 0)) for ax, _, _, s in FALL if (ax < CX) == (x < CX)], key=lambda v: -abs(v))
        flash = lambda i, x: [hot[i][HEAT[a] - 1]] if 0 <= (a := k - 37 - round(abs(x - CX) / 20)) < len(HEAT) else []
        front += big.draw(stir(k, 1, lambda i, x: hits(i, x) or hop(k, 36, (3, 2, -1, 0))), flash)
        front += low.draw(stir(k, 7, lambda i, x: hop(k, 36 + round(abs(x - CX) / 30), (2, 3, -2, -1, 0))))
        if 56 <= k < 67:
            front.append(shine[k - 56])
        if 62 <= k < 70:
            front.append(shine2[k - 62])
        for x0, y0, s0 in ((CX, home + 10 - LONG / 2, 30), (CX, stages[0][2] + 14 - LONG, 66), (57, 58, 10)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(24)
    return t


if __name__ == '__main__':
    run(build(), 'Thợ Săn Ma Thú', 9407)
