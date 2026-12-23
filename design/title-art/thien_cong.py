"""thien_cong.py: THIÊN CÔNG BẢO KHÍ, 84 ticks of 40 ms. Five element orbs circle the magic furnace and dive into it; the yin-yang disc spins, the lid
rattles and is blown off by a fountain of the five colours, the orbs come back out and the words run through the five colours."""
from pack import Title
from parts import *

N, CX, FOOT = 84, 150, 124


def build():
    t = Title((300, 210))
    g = Stage(t)
    things = sorted(objects(art('thien_cong_a')), key=lambda p: -p.width)
    pot, lid = things[:2]
    orbs = [p for p in objects(art('thien_cong_a')) if p is not None and abs(p.width - p.height) < 12 and p.width < 300]
    z = 112 * S / pot.width
    pot, lid = (p.resize((round(p.width * z), round(p.height * z)), Image.LANCZOS) for p in (pot, lid))
    SQ = {'rest': (1, 1), 'in': (1.012, .985), 'low': (1.05, .93), 'up': (.96, 1.05)}
    body = {n: g.put(pot, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    tall = pot.height / S
    mouth = FOOT - tall + 7
    cover = g.put(lid, CX, mouth + 5, 'bottom')
    tipped = {a: g.put(lid.rotate(a, Image.BICUBIC, expand=True), CX, mouth + 5, 'bottom') for a in (-7, 7, -18, 14)}

    # the yin-yang disc, cut out and turned
    a = np.asarray(pot).astype(int)
    grey = (np.ptp(a[..., :3], axis=-1) < 26) & (a[..., 3] > 250) & ((a[..., :3].sum(-1) > 690) | (a[..., :3].sum(-1) < 110))
    from scipy import ndimage as nd
    lab, n = nd.label(nd.binary_closing(grey, iterations=3))
    part = lab == 1 + int(np.argmax(nd.sum(grey, lab, range(1, n + 1))))
    ys, xs = np.nonzero(part)
    cy, cx = (ys.min() + ys.max()) / 2, (xs.min() + xs.max()) / 2
    r = min(ys.max() - ys.min(), xs.max() - xs.min()) / 2
    R = math.ceil(r)
    disc = pot.crop((round(cx) - R, round(cy) - R, round(cx) + R, round(cy) + R))
    yy, xx = np.mgrid[:2 * R, :2 * R]
    keep = Image.fromarray(np.uint8(np.clip(r - 1 - np.hypot(xx - R + .5, yy - R + .5), 0, 1) * 255))
    spot = (CX + (cx - pot.width / 2) / S, FOOT - (pot.height - cy) / S)
    discs = []
    for i in range(16):
        q = disc.rotate(-22.5 * i, Image.BICUBIC)
        q.putalpha(keep)
        discs.append(g.put(q, *spot))

    sizes = (21, 24, 27, 30, 32)
    balls = [[g.put(fit(p, height=h, scale=S), CX, 100) for h in (*sizes, 15, 9)] for p in orbs]
    assert len(balls) == 5

    beam = cells(art('tc_beam1'), 2, 2)
    zb = 90 / beam[1][0].height
    jet = {}
    for k, (i, kx, ky, al) in {45: (0, .9, .8, 1), 46: (0, 1.2, 1.15, 1), 47: (1, .95, .9, 1), 48: (1, 1.1, 1, 1), 49: (1, 1.15, 1.02, 1), 50: (1, 1.12, 1, 1), 51: (2, 1.2, 1, 1),
                               52: (2, 1.4, 1, 1), 53: (2, 1.5, 1, 1), 54: (2, 1.55, .97, 1), 55: (2, 1.58, .92, 1), 56: (2, 1.6, .86, .8)}.items():
        p = beam[i][0]
        jet[k] = g.put(p.resize((round(p.width * zb * kx * S), round(p.height * zb * ky * S)), Image.LANCZOS), CX, mouth + 5, 'bottom', al)
    bits = [(x + p.width / 2 - 1152, y + p.height / 2 - 1010, p) for x, y, p in objects(art('tc_beam1'), 600, places=True)
            if x + p.width / 2 > 768 and y + p.height / 2 > 512]
    bits = [(ox * zb * 1.1, oy * zb * .9, [g.put(fit(p, width=p.width * zb * q, scale=S), CX, 100) for q in (1.1, 1, .88, .72, .52, .32)]) for ox, oy, p in bits]
    tw = [g.put(twinkle(q), CX, 100) for q in (9, 16, 23, 15, 8)]

    big = Hopping(g.word('BẢO KHÍ', 35, 'dat', CX, 190))
    low = Hopping(g.word('THIÊN CÔNG', 21, 'bang', CX, 134))
    COLOURS = ('do', 'trang', 'xanh', 'la')
    LEVELS = (.5, 1)
    dye = {c: [lv for _, lv in big.word.letters(c, LEVELS)] for c in COLOURS}
    shine, shine2 = big.word.sweep(11), low.word.sweep(9, 20)
    IN, OUT = 34, 50                                         # the orbs dive in and come back out

    for k in range(N):
        back, mid, front = [], [], []
        back.append(jet.get(k))
        if 56 <= k < 66:
            i = k - 56
            back += [(q[min(5, i * 6 // 10)], ox * (1 + .06 * i), mouth + oy * (1 + .02 * i) + .55 * i * i - 100) for ox, oy, q in bits]
        # orbs: one round in a loop
        behind, before = [], []
        for j, b in enumerate(balls):
            th = 2 * math.pi * (k / N + j / 5) + .3
            x, y, near = CX + 118 * math.cos(th), 82 + 25 * math.sin(th), math.sin(th)
            size = min(4, int((near + 1) * 2.5))
            dive = at(k, (IN + 1.2 * j, 0), (IN + 1.2 * j + 6, 1))
            rise = at(k, (OUT + .8 * j, 1), (OUT + .8 * j + 7, 0))
            e = min(dive, rise)
            if e >= 1:
                continue
            if e > 0:
                e2 = e * e
                x, y = x + (CX - x) * e2, y + (mouth - 16 * math.sin(math.pi * min(1, e2 * 1.1)) - y) * e2
                size = min(size, 4 if e < .4 else 2 if e < .7 else 0 if e < .88 else 5)
                (before if near > 0 and e < .5 else behind).append((b[size], x - CX, y - 100))
                continue
            (before if near > 0 else behind).append((b[size], x - CX, y - 100))
        # furnace
        shape, dx, dy = ('in' if 8 <= k < 18 or 70 <= k < 78 else 'rest'), 0, 0
        if 36 <= k < 45:
            dx = (1, -1)[k % 2]
            shape = 'rest' if k < 42 else 'low'
        elif 45 <= k < 50:
            shape, dy = ('up', 'up', 'low', 'rest', 'rest')[k - 45], (-4, -5, 0, 0, 0)[k - 45]
        elif 62 <= k < 65:
            shape, dy = ('low', 'low', 'up')[k - 62], (1, 1, -2)[k - 62]
        top = {'low': tall * .07, 'up': -tall * .05, 'in': tall * .015, 'rest': 0}[shape]
        off = {45: -16, 46: -33, 47: -46, 48: -54, 49: -59, 50: -62, 51: -64, 52: -65, 53: -65, 54: -64, 55: -62, 56: -58, 57: -52, 58: -44, 59: -34, 60: -22, 61: -9,
               62: 2, 63: 0, 64: -4, 65: -1}.get(k, 0)
        tilt = {38: -7, 40: 7, 41: -7, 43: 7, 44: -7, 47: 14, 48: 14, 49: 14, 57: -7, 58: -7}.get(k)
        piece = tipped[tilt] if tilt else cover
        hop_ = -3 if tilt and k < 45 else 0
        hat = (piece, dx, dy + top + hop_ if 45 > k or k > 61 else off)
        mid += behind
        if 45 <= k < 62:
            back.append(hat) if k < 48 else back.insert(0, hat)
            mid.append((body[shape], dx, dy))
        else:
            mid += [(body[shape], dx, dy), hat]
        # the disc turns slowly, then fast: five whole turns in a loop
        turns_ = at(k, (0, 0), (30, 1), (45, 2.5), (58, 4.4), (72, 4.9), (N, 5))
        if shape in ('rest', 'in'):
            mid.append((discs[round(turns_ * 16) % 16], dx, dy + (1 if shape == 'in' else 0)))
        mid += before
        # words: a wave of colours from the middle to both ends
        hit = lambda i, x: hop(k, 46 + round(abs(x - CX) / 30), (-2, -5, -4, 0, 2, 1, 0))

        def colours(i, x):
            a_ = k - 47 - abs(x - CX) / 13
            if not 0 <= a_ < 20:
                return []
            c, f = int(a_ // 5), a_ % 5
            out = [dye[COLOURS[c]][i][1]]
            if f >= 4 and c < 3:
                out.append(dye[COLOURS[c + 1]][i][0])
            if c == 3 and f >= 3 or a_ < 1:
                out = [dye[COLOURS[c]][i][0]]
            return out
        front += big.draw(stir(k, 1, hit), colours)
        front += low.draw(stir(k, 7, lambda i, x: hop(k, 45 + round(abs(x - CX) / 34), (-1, -3, -2, 1, 0))))
        if 70 <= k < 81:
            front.append(shine[k - 70])
        if 62 <= k < 71:
            front.append(shine2[k - 62])
        for x0, y0, s0 in ((CX, mouth - 26, 5), (CX - 44, 92, 18), (CX, mouth - 24, 67)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(22)
    return t


if __name__ == '__main__':
    run(build(), 'Thiên Công Bảo Khí', 9411)
