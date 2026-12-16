"""nhat_thong.py: NHẤT THỐNG GIANG SƠN, 72 ticks of 40 ms. Two drumsticks beat the bronze drum, left, right, left, right, then both at once:
every beat sends out a golden ring and a wave through the letters; the banners never stop waving and fly harder after the last beat."""
from pack import Title
from parts import *

N, CX, FOOT = 72, 150, 122


def build():
    t = Title((300, 208))
    g = Stage(t)
    things = objects(art('nhat_thong_b'))
    drum = max(things, key=lambda p: p.width)
    flag, stick = [p for p in things if p is not drum]
    drum = fit(drum, width=116, scale=S)
    SQ = {'rest': (1, 1), 'hit': (1.035, .95), 'big': (1.07, .9), 'up': (.975, 1.035)}
    body = {n: g.put(drum, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    top = FOOT - drum.height / S + 17                        # middle of the drum head

    # banner: pole and cloth apart, the cloth waves in eight pictures
    a = np.asarray(flag).copy()
    red = (a[..., 0] > 90) & (a[..., 1] < 90)               # the pole mirrors the pink ground of the Codex picture
    a[..., 2] = np.where(red, np.minimum(a[..., 2], a[..., 0] // 6), a[..., 2])
    rows = a[round(a.shape[0] * .8), :, 3] > 128             # below the cloth there is only the pole
    x0 = int(np.nonzero(rows)[0][0]) - 1
    cloth, pole = a.copy(), a.copy()
    cloth[:, x0 + 6:] = 0
    pole[:, :x0] = 0
    cloth, pole = (Image.fromarray(v, 'RGBA') for v in (cloth, pole))
    HIGH = 126
    z = HIGH * S / flag.height
    size = round(flag.width * z), HIGH * S
    cloth, pole = cloth.resize(size, Image.LANCZOS), pole.resize(size, Image.LANCZOS)
    edge = x0 * z
    flags = []
    for sg, x in ((-1, 56), (1, 244)):
        waves = []
        for i in range(8):
            c = ImageOps.mirror(cloth)                       # the pole side to the left
            off = cloth.width - round(edge) - 6
            c = c.crop((off, 0, c.width, c.height))
            w = wave(c, 5.2, i / 8)
            pad = (w.height - c.height) // 2
            o = Image.new('RGBA', (pole.width + 40 * S, pole.height + 2 * pad))
            m = ImageOps.mirror(w)
            o.paste(m, (round(edge) + 6 - m.width + 20 * S, 0))
            o.alpha_composite(pole, (20 * S, pad))
            # the pole is the axis
            shift = (edge + (pole.width - edge) / 2) + 20 * S
            r = round(max(shift, o.width - shift))
            q = Image.new('RGBA', (2 * r, o.height))
            q.paste(o, (round(r - shift), 0))
            waves.append(g.put(q if sg < 0 else ImageOps.mirror(q), x, 84))
        flags.append(waves)

    # drumsticks turn around the hand; angle 0 = pointing right, positive = head up
    L = 62
    st = fit(stick, height=L, scale=S)
    HAND = (-66, -20)                                        # from the middle of the drum head
    HITS = math.degrees(math.atan2(-14, 44))
    cache = {}

    def beat(angle, side):
        angle = round(angle)
        if (angle, side) not in cache:
            p = turn(st, angle - 90, (.5, .97), flip=side > 0)
            cache[angle, side] = g.put(p, CX + side * 66, top - 20)
        return cache[angle, side]

    ring = cells(art('nt_ring1'), 2, 2)
    zr = 1 / ring[1][0].width
    ripple = {n: g.put(fit(ring[i][0], width=w, scale=S), CX, top + 4, alpha=al, squash=(1, sq)) for n, (i, w, al, sq) in
              {'a': (0, 124, 1, .9), 'b': (0, 156, 1, .9), 'c': (0, 190, .75, .9), 'd': (0, 222, .4, .9),
               'A': (0, 150, 1, 1), 'B': (1, 200, 1, 1), 'C': (1, 244, 1, .95), 'D': (2, 268, 1, .92), 'E': (2, 284, 1, .9), 'F': (3, 290, 1, .9), 'G': (3, 298, .7, .9)}.items()}
    tw = [g.put(twinkle(q), CX, 100) for q in (9, 16, 23, 15, 8)]

    big = Hopping(g.word('GIANG SƠN', 33, 'do', CX, 188))
    low = Hopping(g.word('NHẤT THỐNG', 21, 'dat', CX, 135))
    LEVELS = (.3, .6, 1)
    gold = [lv for _, lv in big.word.letters('nong', LEVELS)]
    HEAT = [3, 3, 3, 2, 2, 2, 1, 1, 1]
    shine, shine2 = big.word.sweep(12), low.word.sweep(9, 20)

    BEATS = [(22, -1), (28, 1), (34, -1), (39, 1), (46, 0)]  # 0 = both

    def angle(k, side):
        mine = [b for b, s in BEATS if s in (side, 0)]
        rest, high = 8, 40
        pts = [(0, rest), (mine[0] - 5, rest)]
        for i, b in enumerate(mine):
            up = 50 if b == 46 else high
            pts += [(b - 3 if b != 46 else b - 4, up), (b - 2, up), (b, HITS), (b + 1, HITS + 4)]
        pts += [(mine[-1] + 5, 34), (mine[-1] + 12, rest)]
        return at(k, *pts) + (2.5 * math.sin(2 * math.pi * k / 24) if k < 17 or k > 60 else 0)

    for k in range(N):
        back, mid, front = [], [], []
        f = k / 3 + (at(k, (46, 0), (70, 8)) if k >= 46 else 0)
        for i, w in enumerate(flags):
            back.append((w[int(f + 4 * i) % 8], 0, {47: -2, 48: -3, 49: -2}.get(k, 0)))
        shape, dy = 'rest', 0
        for b, s in BEATS:
            age = k - b
            if 0 <= age < 5 and b != 46:
                shape, dy = ('hit', 'hit', 'up', 'rest', 'rest')[age], (2, 1, -1, 0, 0)[age]
                if age < 4:
                    back.append((ripple['abcd'[age]], 0, 0))
            if b == 46 and 0 <= age < 14:
                shape, dy = ('big', 'big', 'up', 'up', 'hit', 'rest')[min(age, 5)], (4, 3, -5, -5, 2, 0)[min(age, 5)]
                n = 'ABBCCDDDEEFFG'[age] if age < 13 else None
                if n:
                    back.append((ripple[n], 0, 0))
        mid.append((body[shape], 0, dy))
        mid += [(beat(angle(k, s), s), 0, 0) for s in (-1, 1)]

        def jump(power, late):
            def f_(i, x):
                d, best = abs(x - CX) / 22, 0
                for b, s in BEATS:
                    p = 1 if b != 46 else 2.2
                    v = hop(k, b + late + round(d), (1, -2, -2, 0, 1, 0)) * p * power
                    best = v if abs(v) > abs(best) else best
                return best
            return f_
        heat = lambda i, x: [gold[i][HEAT[a_] - 1]] if 0 <= (a_ := k - 48 - round(abs(x - CX) / 14)) < len(HEAT) else []
        front += big.draw(stir(k, 0, jump(1, 1), 22), heat)
        front += low.draw(stir(k, 3, jump(.8, 0), 22))
        if 57 <= k < 69:
            front.append(shine[k - 57])
        if 60 <= k < 69:
            front.append(shine2[k - 60])
        for x_, y_, s0 in ((56, 26, 6), (244, 26, 14), (CX, top, 64)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x_ - CX, y_ - 100))
        t.tick(*back, *mid, *front)
    t.headroom(16)
    return t


if __name__ == '__main__':
    run(build(), 'Nhất Thống Giang Sơn', 9408)
